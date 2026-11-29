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
/// Serviço em segundo plano para sincronização periódica unificada (catálogo + marcadores)
/// governada por um único intervalo (sync_interval_minutes) lido do banco a cada ciclo.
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
        _logger.LogInformation("SynchronizationBackgroundService iniciado");

        // Reseta jobs travados no banco de dados (running/queued anteriores ao restart)
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var updatedCount = await scanJobs.MarkInterruptedJobsAsync();
            if (updatedCount > 0)
            {
                _logger.LogInformation("Marcados {Count} jobs órfãos/travados como interrupted na carga do serviço", updatedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao marcar jobs travados no startup");
        }

        // Small initial delay to let services stabilize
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
            // 1. Tenta processar job da fila (inclui manuais) antes de esperar intervalo
            var queuedJob = await TryProcessQueuedJobAsync(stoppingToken);
            if (queuedJob)
            {
                continue; // Job processado, volta pro loop pra checar se há mais
            }

            // 2. Nenhum job na fila → espera intervalo configurado, mas checa fila a cada 10s
            int intervalMinutes = 5;
            using (var scope = _serviceProvider.CreateScope())
            {
                var settingsStore = scope.ServiceProvider.GetRequiredService<IAppSettingsStore>();
                var settings = await settingsStore.GetAsync();
                intervalMinutes = settings.SyncIntervalMinutes;
            }

            _logger.LogInformation("Aguardando {IntervalMinutes} min até próximo ciclo de sincronização", intervalMinutes);
            var intervalEnd = DateTime.UtcNow.AddMinutes(intervalMinutes);
            while (DateTime.UtcNow < intervalEnd && !stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                // Checa fila durante o intervalo para processar jobs manuais imediatamente
                var queuedDuringInterval = await TryProcessQueuedJobAsync(stoppingToken);
                if (queuedDuringInterval)
                {
                    // Job processado, reseta o timer do intervalo
                    intervalEnd = DateTime.UtcNow.AddMinutes(intervalMinutes);
                }
            }

            if (stoppingToken.IsCancellationRequested)
                break;

            // 3. Intervalo acabou → cria job agendado e processa
            var syncStart = DateTime.UtcNow;
            var jobId = Guid.NewGuid().ToString("N");
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();

                // Cria job agendado
                var job = new ScanJob
                {
                    JobId = jobId,
                    Status = "queued",
                    Trigger = "scheduled",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                await scanJobs.AddAsync(job);

                var syncUseCase = scope.ServiceProvider.GetRequiredService<UnifiedSyncUseCase>();
                await syncUseCase.RunAsync(stoppingToken, jobId);

                SyncCounter.Add(1, new KeyValuePair<string, object?>("status", "success"));
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ciclo de sincronização falhou");
                SyncCounter.Add(1, new KeyValuePair<string, object?>("status", "error"));
            }
            finally
            {
                var syncDurationMs = (DateTime.UtcNow - syncStart).TotalMilliseconds;
                SyncDurationHistogram.Record(syncDurationMs);
            }
        }

        _logger.LogInformation("SynchronizationBackgroundService parando");
    }

    /// <summary>
    /// Tenta buscar e processar um job da fila (status=queued).
    /// Retorna true se processou um job, false se fila vazia.
    /// </summary>
    private async Task<bool> TryProcessQueuedJobAsync(CancellationToken stoppingToken)
    {
        string? jobId = null;
        using (var scope = _serviceProvider.CreateScope())
        {
            var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();
            var queuedJob = await scanJobs.GetQueuedAsync();
            if (queuedJob == null)
                return false;

            jobId = queuedJob.JobId;
        }

        if (jobId == null)
            return false;

        var syncStart = DateTime.UtcNow;
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var syncUseCase = scope.ServiceProvider.GetRequiredService<UnifiedSyncUseCase>();
            await syncUseCase.RunAsync(stoppingToken, jobId);

            SyncCounter.Add(1, new KeyValuePair<string, object?>("status", "success"));
        }
        catch (OperationCanceledException)
        {
            throw; // propaga cancelamento do host
        }
        catch (Exception ex)
        {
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