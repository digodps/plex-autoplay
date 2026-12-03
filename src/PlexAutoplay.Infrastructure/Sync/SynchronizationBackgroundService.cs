using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Ports;
using System.Diagnostics.Metrics;
using System.Threading;
using System.Threading.Tasks;

namespace PlexAutoplay.Infrastructure.Sync;

/// <summary>
/// Serviço em segundo plano para processamento de jobs de sincronização da fila.
/// NÃO cria mais jobs agendados automaticamente — apenas processa jobs enfileirados
/// (por MediaFileWatcher, POST /api/sync/run, ou outros triggers).
/// </summary>
public class SynchronizationBackgroundService : BackgroundService
{
    private readonly ILogger<SynchronizationBackgroundService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private static readonly Meter SyncMeter = new("PlexAutoplay.Synchronization");
    private static readonly Counter<int> SyncCounter = SyncMeter.CreateCounter<int>("plex_sync_total");
    private static readonly Histogram<double> SyncDurationHistogram = SyncMeter.CreateHistogram<double>("plex_sync_duration_ms");

    public SynchronizationBackgroundService(
        ILogger<SynchronizationBackgroundService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SynchronizationBackgroundService iniciado (modo fila-only, sem polling)");

        // Reseta jobs travados no banco de dados
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var updatedCount = await scanJobs.MarkInterruptedJobsAsync();
            if (updatedCount > 0)
            {
                _logger.LogInformation("Marcados {Count} jobs órfãos/travados como interrupted", updatedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao marcar jobs travados no startup");
        }

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var processed = await TryProcessQueuedJobAsync(stoppingToken);
            if (processed)
            {
                continue;
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("SynchronizationBackgroundService parando");
    }

    private async Task<bool> TryProcessQueuedJobAsync(CancellationToken stoppingToken)
    {
        string? jobId = null;
        string? trigger = null;
        string? libraryKey = null;
        string? seriesKey = null;
        string? episodeRatingKey = null;

        using (var scope = _serviceProvider.CreateScope())
        {
            var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var queuedJob = await scanJobs.GetQueuedAsync();
            if (queuedJob == null)
                return false;

            jobId = queuedJob.JobId;
            trigger = queuedJob.Trigger;
            libraryKey = queuedJob.CurrentLibraryKey;
            seriesKey = queuedJob.CurrentSeriesKey;
            episodeRatingKey = queuedJob.CurrentEpisodeKey;

            // Atualizar para running
            queuedJob.Status = "running";
            queuedJob.CurrentStep = "starting";
            queuedJob.UpdatedAt = DateTime.UtcNow;
            await scanJobs.UpdateAsync(queuedJob);
        }

        if (jobId == null)
            return false;

        var syncStart = DateTime.UtcNow;
        try
        {
            // Determinar modo de sincronização a partir do trigger e trace do job
            var mode = trigger switch
            {
                "watcher" => FileSystemAwareSyncUseCase.SyncMode.Episode,
                "manual" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
                "manual" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
                _ => FileSystemAwareSyncUseCase.SyncMode.All
            };

            using var scope = _serviceProvider.CreateScope();
            var settings = scope.ServiceProvider.GetRequiredService<IAppSettingsStore>();
            var appSettings = await settings.GetAsync();
            var mediaRoots = appSettings.MediaRoots;

            var syncUseCase = scope.ServiceProvider.GetRequiredService<FileSystemAwareSyncUseCase>();
            var request = new FileSystemAwareSyncUseCase.SyncRequest(
                mode,
                !string.IsNullOrEmpty(libraryKey) ? libraryKey : null,
                !string.IsNullOrEmpty(seriesKey) ? seriesKey : null,
                !string.IsNullOrEmpty(episodeRatingKey) ? episodeRatingKey : null);

            var result = await syncUseCase.RunAsync(request, mediaRoots, stoppingToken);

            // Atualizar job com resultados
            using var scope2 = _serviceProvider.CreateScope();
            var scanJobs = scope2.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var job = await scanJobs.GetByIdAsync(jobId);
            if (job != null)
            {
                job.Status = "completed";
                job.Processed = result.EpisodesProcessed;
                job.Skipped = result.EpisodesSkipped;
                job.Errors = result.EpisodesErrors;
                job.UpdatedAt = DateTime.UtcNow;
                job.DurationSeconds = (long)(DateTime.UtcNow - syncStart).TotalSeconds;
                await scanJobs.UpdateAsync(job);
            }

            SyncCounter.Add(1, new KeyValuePair<string, object?>("status", "success"));
            _logger.LogInformation("Job {JobId} concluído: {Processed} processados, {Skipped} pulados, {Errors} erros",
                jobId, result.EpisodesProcessed, result.EpisodesSkipped, result.EpisodesErrors);
        }
        catch (OperationCanceledException)
        {
            // Atualizar job como cancelled
            using var scopeC = _serviceProvider.CreateScope();
            var scanJobsC = scopeC.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var jobC = await scanJobsC.GetByIdAsync(jobId);
            if (jobC != null)
            {
                jobC.Status = "cancelled";
                jobC.UpdatedAt = DateTime.UtcNow;
                await scanJobsC.UpdateAsync(jobC);
            }
            throw;
        }
        catch (Exception ex)
        {
            // Atualizar job como failed
            using var scopeE = _serviceProvider.CreateScope();
            var scanJobsE = scopeE.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var jobE = await scanJobsE.GetByIdAsync(jobId);
            if (jobE != null)
            {
                jobE.Status = "failed";
                jobE.ErrorMessage = ex.Message;
                jobE.UpdatedAt = DateTime.UtcNow;
                await scanJobsE.UpdateAsync(jobE);
            }
            _logger.LogError(ex, "Job {JobId} falhou", jobId);
            SyncCounter.Add(1, new KeyValuePair<string, object?>("status", "error"));
        }
        finally
        {
            var syncDurationMs = (DateTime.UtcNow - syncStart).TotalMilliseconds;
            SyncDurationHistogram.Record(syncDurationMs);
        }

        return true;
    }
}
