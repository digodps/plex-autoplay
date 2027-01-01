using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Ports;
using System.Diagnostics.Metrics;
using System.Threading;
using PlexAutoplay.Infrastructure.Sync;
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

    private readonly SyncCancellationManager _cancellationManager;

    public SynchronizationBackgroundService(
        ILogger<SynchronizationBackgroundService> logger,
        IServiceProvider serviceProvider,
        SyncCancellationManager cancellationManager)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _cancellationManager = cancellationManager;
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

            _logger.LogDebug("SynchronizationBackgroundService: nenhum job na fila, aguardando 10s...");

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
            _logger.LogDebug("SynchronizationBackgroundService: buscando job na fila...");
            var queuedJob = await scanJobs.GetQueuedAsync();
            if (queuedJob == null)
            {
                _logger.LogDebug("SynchronizationBackgroundService: nenhum job encontrado");
                return false;
            }

            jobId = queuedJob.JobId;
            trigger = queuedJob.Trigger;
            libraryKey = queuedJob.CurrentLibraryKey;
            seriesKey = queuedJob.CurrentSeriesKey;
            episodeRatingKey = queuedJob.CurrentEpisodeKey;

            _logger.LogInformation("SynchronizationBackgroundService: job encontrado {JobId} (trigger={Trigger}) - marcando como running", jobId, trigger);

            // Atualizar para running
            var oldStatus = queuedJob.Status;
            queuedJob.Status = "running";
            queuedJob.CurrentStep = "starting";
            queuedJob.UpdatedAt = DateTime.UtcNow;
            _logger.LogInformation("SynchronizationBackgroundService: atualizando job {JobId} de {OldStatus} para running/starting", jobId, oldStatus);
            await scanJobs.UpdateAsync(queuedJob);
            _logger.LogInformation("SynchronizationBackgroundService: job {JobId} confirmado como running", jobId);
        }

        if (jobId == null)
            return false;

        var syncStart = DateTime.UtcNow;

        // Token do job: cancelamento sob demanda (POST /api/sync/cancel) + parada do host.
        var jobCtsSource = _cancellationManager.BeginJob(jobId);
        using var jobCts = CancellationTokenSource.CreateLinkedTokenSource(
            jobCtsSource?.Token ?? CancellationToken.None, stoppingToken);

        try
        {
            // Determinar modo de sincronização a partir do trigger e trace do job.
            // Watcher: se o catálogo resolveu o episódio, processa só ele (caminho rápido);
            // sem chave de episódio (catálogo ainda não indexou o arquivo, Plex fora do ar),
            // cai para modo biblioteca em vez de forçar DeltaEpisode — o use case
            // rejeita DeltaEpisode sem chave e o job morreria com erro sem processar nada.
            var mode = trigger switch
            {
                "watcher" when !string.IsNullOrEmpty(episodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
                "watcher" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
                "watcher" => FileSystemAwareSyncUseCase.SyncMode.All,
                "websocket" when !string.IsNullOrEmpty(episodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
                "websocket" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
                "websocket" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
                "websocket" => FileSystemAwareSyncUseCase.SyncMode.All,
                "manual" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
                "manual" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
                // Se não tem filtro mas veio do manual, respeita o que o API já mapeou (All)
                "manual" => FileSystemAwareSyncUseCase.SyncMode.All,
                _ => FileSystemAwareSyncUseCase.SyncMode.All
            };

            _logger.LogInformation("SynchronizationBackgroundService: job {JobId} trigger={Trigger} → mode={Mode}", jobId, trigger, mode);

            // A4: Remove jobs pendentes de outras origens antes de executar full sync
            // Evita race condition entre WebSocket e scheduled sync
            if (mode == FileSystemAwareSyncUseCase.SyncMode.All)
            {
                using var scopeDedup = _serviceProvider.CreateScope();
                var scanJobsDedup = scopeDedup.ServiceProvider.GetRequiredService<IScanJobRepository>();
                var removedCount = await scanJobsDedup.RemovePendingJobsBySourceAsync("websocket");
                if (removedCount > 0)
                {
                    _logger.LogInformation("SynchronizationBackgroundService: removed {Count} pending websocket jobs before full sync (job {JobId})", removedCount, jobId);
                }
                removedCount = await scanJobsDedup.RemovePendingJobsBySourceAsync("watcher");
                if (removedCount > 0)
                {
                    _logger.LogInformation("SynchronizationBackgroundService: removed {Count} pending watcher jobs before full sync (job {JobId})", removedCount, jobId);
                }
            }

            using var scope = _serviceProvider.CreateScope();
            var settings = scope.ServiceProvider.GetRequiredService<IAppSettingsStore>();
            var appSettings = await settings.GetAsync();
            var mediaRoots = appSettings.MediaRoots;

            _logger.LogInformation("SynchronizationBackgroundService: iniciando processamento do job {JobId} com {MediaRoots} media roots", jobId, mediaRoots.Count);

            // Buscar job para dedup
            var scanJobsForDedup = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var job = await scanJobsForDedup.GetByIdAsync(jobId);

            var syncUseCase = scope.ServiceProvider.GetRequiredService<FileSystemAwareSyncUseCase>();
            var request = new FileSystemAwareSyncUseCase.SyncRequest(
                mode,
                !string.IsNullOrEmpty(libraryKey) ? libraryKey : null,
                !string.IsNullOrEmpty(seriesKey) ? seriesKey : null,
                !string.IsNullOrEmpty(episodeRatingKey) ? episodeRatingKey : null);

            // Resolver scanForce a partir do job (vindo do API request)
            var scanForce = job?.ScanMode switch
            {
                "ForceAll" => FileSystemAwareSyncUseCase.ScanForceMode.ForceAll,
                "DeltaOnly" => FileSystemAwareSyncUseCase.ScanForceMode.DeltaOnly,
                "PartialOnly" => FileSystemAwareSyncUseCase.ScanForceMode.PartialOnly,
                _ => FileSystemAwareSyncUseCase.ScanForceMode.Default
            };

            _logger.LogInformation("SynchronizationBackgroundService: scanForce={ScanForce} para job {JobId}", scanForce, jobId);

            // Dedup: para DeltaEpisode, remover jobs pendentes da mesma série
            if (job != null && mode == FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode && !string.IsNullOrEmpty(job.CurrentSeriesKey))
            {
                var removedCount = await scanJobsForDedup.RemovePendingJobsBySeriesAsync(job.CurrentSeriesKey, jobId);
                if (removedCount > 0)
                {
                    _logger.LogInformation("Dedup: removidos {Count} jobs pendentes da série {SeriesKey} para job {JobId}",
                        removedCount, job.CurrentSeriesKey, jobId);
                }
            }

            _logger.LogInformation("SynchronizationBackgroundService: executando RunAsync para {JobId}", jobId);
            var result = await syncUseCase.RunAsync(request, mediaRoots, jobCts.Token, jobId, scanForce);
            _logger.LogInformation("SynchronizationBackgroundService: RunAsync concluído para {JobId}", jobId);

            // Atualizar job com resultados. O status precisa ser honesto: um job que
            // não processou nem pulou nada enquanto carrega erros (ex.: modo rejeitado
            // pelo guard clause do use case) não concluiu — deve aparecer como failed.
            var madeProgress = result.EpisodesProcessed > 0 || result.EpisodesSkipped > 0;
            var finalStatus = result.EpisodesErrors > 0 && !madeProgress ? "failed" : "completed";

            using var scope2 = _serviceProvider.CreateScope();
            var scanJobs = scope2.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var jobToUpdate = await scanJobs.GetByIdAsync(jobId);
            if (jobToUpdate != null)
            {
                jobToUpdate.Status = finalStatus;
                jobToUpdate.Processed = result.EpisodesProcessed;
                jobToUpdate.Skipped = result.EpisodesSkipped;
                jobToUpdate.Errors = result.EpisodesErrors;
                jobToUpdate.UpdatedAt = DateTime.UtcNow;
                jobToUpdate.DurationSeconds = (long)(DateTime.UtcNow - syncStart).TotalSeconds;
                await scanJobs.UpdateAsync(jobToUpdate);
            }

            SyncCounter.Add(1, new KeyValuePair<string, object?>("status", finalStatus));
            _logger.LogInformation("Job {JobId} concluído: {Processed} processados, {Skipped} pulados, {Errors} erros",
                jobId, result.EpisodesProcessed, result.EpisodesSkipped, result.EpisodesErrors);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Parada do host: marca cancelled (best effort) e re-lança para o
            // BackgroundService encerrar normalmente.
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
        catch (OperationCanceledException)
        {
            // Cancelamento solicitado pelo usuário (POST /api/sync/cancel):
            // marca o job e continua o loop da fila SEM derrubar o serviço.
            using var scopeU = _serviceProvider.CreateScope();
            var scanJobsU = scopeU.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var jobU = await scanJobsU.GetByIdAsync(jobId);
            if (jobU != null)
            {
                jobU.Status = "cancelled";
                jobU.UpdatedAt = DateTime.UtcNow;
                await scanJobsU.UpdateAsync(jobU);
            }
            _logger.LogInformation("Job {JobId} cancelado pelo usuário", jobId);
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
            if (jobCtsSource != null)
            {
                _cancellationManager.EndJob(jobId);
            }
        }

        return true;
    }
}
