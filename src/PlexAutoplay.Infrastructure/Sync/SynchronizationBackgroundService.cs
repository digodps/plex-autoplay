using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Ports;
using System.Collections.Concurrent;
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

    // Revalidação incremental de episódios ainda não indexados pelo Plex.
    // Chave: caminho do arquivo normalizado. Valor: estado da pendência
    // (tentativa atual e quando re-validar). Ciclo de vida em memória: ao
    // reiniciar o serviço o estado se perde, mas os jobs já enfileirados no
    // banco continuam valendo (MarkInterruptedJobsAsync cuida dos órfãos).
    private const int MaxCatalogRetries = 5;
    private readonly ConcurrentDictionary<string, CatalogRetry> _catalogRetries = new();

    /// <summary>Pendência de revalidação de um episódio ausente do catálogo do Plex.</summary>
    private sealed record CatalogRetry(
        string FilePath,
        string SeriesTitle,
        string? LibraryKey,
        int SeasonNumber,
        int EpisodeNumber,
        int Attempt,
        DateTime NextRetryAt);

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
            // Revalidações incrementais de episódios ausentes do Plex vencidas
            // viram jobs (trigger=retry) antes de processar a fila normal.
            await EnqueueDueCatalogRetriesAsync(stoppingToken);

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
                // Revalidação incremental de episódios ainda não indexados pelo Plex:
                // com biblioteca conhecida varre só ela; sem biblioteca varre tudo.
                "retry" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
                "retry" => FileSystemAwareSyncUseCase.SyncMode.All,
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

            // Episódios ainda ausentes do Plex viram revalidações agendadas:
            // 1ª tentativa em 1min, a cada falha soma +1min à espera (1, 2, 3, 4, 5min),
            // até MaxCatalogRetries tentativas. Episódios resolvidos são cancelados.
            ScheduleCatalogRetries(result.UnresolvedEpisodes, mode, libraryKey);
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

    /// <summary>
    /// Registra/cancela pendências de revalidação a partir dos episódios que o Plex
    /// ainda não indexou (<see cref="FileSystemAwareSyncUseCase.UnresolvedEpisode"/>).
    /// Política: 1ª revalidação em 1 minuto; se o episódio continuar ausente, cada
    /// nova tentativa soma +1 minuto à espera (1, 2, 3, 4, 5min), até 5 tentativas.
    /// Em varreduras Library/All, episódios que saíram da lista foram resolvidos
    /// (ou o arquivo saiu do disco) e sua pendência é cancelada.
    /// </summary>
    private void ScheduleCatalogRetries(
        IReadOnlyList<FileSystemAwareSyncUseCase.UnresolvedEpisode>? unresolved,
        FileSystemAwareSyncUseCase.SyncMode mode,
        string? jobLibraryKey)
    {
        var now = DateTime.UtcNow;
        var current = unresolved ?? [];

        if (mode is FileSystemAwareSyncUseCase.SyncMode.Library or FileSystemAwareSyncUseCase.SyncMode.All)
        {
            var keep = new HashSet<string>(current.Select(e => NormalizeRetryKey(e.FilePath)));
            foreach (var pair in _catalogRetries)
            {
                var entry = pair.Value;
                var inScope = mode == FileSystemAwareSyncUseCase.SyncMode.All
                    || (jobLibraryKey != null && entry.LibraryKey == jobLibraryKey);
                if (inScope && !keep.Contains(pair.Key) && _catalogRetries.TryRemove(pair.Key, out var removed))
                {
                    _logger.LogInformation(
                        "[RETRY] Episódio resolvido no Plex — revalidação cancelada: {Series} S{Season:D2}E{Episode:D2} ({Path})",
                        removed.SeriesTitle, removed.SeasonNumber, removed.EpisodeNumber, removed.FilePath);
                }
            }
        }

        foreach (var ep in current)
        {
            var key = NormalizeRetryKey(ep.FilePath);
            if (_catalogRetries.TryGetValue(key, out var existing))
            {
                var attempt = existing.Attempt + 1;
                if (attempt > MaxCatalogRetries)
                {
                    _catalogRetries.TryRemove(key, out _);
                    _logger.LogWarning(
                        "[RETRY] Desistindo após {Max} tentativas — {Series} S{Season:D2}E{Episode:D2} continua ausente do Plex: {Path}",
                        MaxCatalogRetries, ep.SeriesTitle, ep.SeasonNumber, ep.EpisodeNumber, ep.FilePath);
                    continue;
                }

                _catalogRetries[key] = existing with
                {
                    SeriesTitle = ep.SeriesTitle,
                    LibraryKey = ep.LibraryKey,
                    SeasonNumber = ep.SeasonNumber,
                    EpisodeNumber = ep.EpisodeNumber,
                    Attempt = attempt,
                    NextRetryAt = now.AddMinutes(attempt),
                };
                _logger.LogInformation(
                    "[RETRY] Revalidação {Attempt}/{Max} agendada para daqui a {Delay}min — {Series} S{Season:D2}E{Episode:D2}",
                    attempt, MaxCatalogRetries, attempt, ep.SeriesTitle, ep.SeasonNumber, ep.EpisodeNumber);
            }
            else
            {
                _catalogRetries[key] = new CatalogRetry(
                    ep.FilePath, ep.SeriesTitle, ep.LibraryKey, ep.SeasonNumber, ep.EpisodeNumber,
                    Attempt: 1, NextRetryAt: now.AddMinutes(1));
                _logger.LogInformation(
                    "[RETRY] Revalidação 1/{Max} agendada para daqui a 1min — {Series} S{Season:D2}E{Episode:D2} ({Path})",
                    MaxCatalogRetries, ep.SeriesTitle, ep.SeasonNumber, ep.EpisodeNumber, ep.FilePath);
            }
        }
    }

    /// <summary>
    /// Converte pendências vencidas em jobs de revalidação (trigger=retry),
    /// agrupados por biblioteca para evitar explosão de jobs. Se já existe um job
    /// retry pendente (queued/running) para a mesma biblioteca, adia 30s e tenta
    /// de novo no próximo ciclo do loop.
    /// </summary>
    private async Task EnqueueDueCatalogRetriesAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var due = _catalogRetries.Where(kv => kv.Value.NextRetryAt <= now).ToList();
        if (due.Count == 0)
        {
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();

        foreach (var group in due.GroupBy(kv => kv.Value.LibraryKey ?? ""))
        {
            var libraryKey = group.Key.Length > 0 ? group.Key : null;
            // Sentinel para o caso "sem biblioteca conhecida": HasPendingJobAsync
            // casa CurrentEpisodeKey ou CurrentLibraryKey com o identificador.
            var dedupId = libraryKey ?? "retry:all";

            if (await scanJobs.HasPendingJobAsync("retry", dedupId))
            {
                foreach (var kv in group)
                {
                    _catalogRetries[kv.Key] = kv.Value with { NextRetryAt = now.AddSeconds(30) };
                }
                _logger.LogDebug("[RETRY] Job de revalidação já pendente para {Library} — adiando 30s",
                    libraryKey ?? "(todas as bibliotecas)");
                continue;
            }

            var jobId = Guid.NewGuid().ToString("N");
            var job = new ScanJob
            {
                JobId = jobId,
                Status = "queued",
                Trigger = "retry",
                CreatedAt = now,
                UpdatedAt = now,
                CurrentLibraryKey = libraryKey,
                CurrentEpisodeKey = libraryKey == null ? "retry:all" : null,
                CurrentStep = "retry:catalog",
            };
            await scanJobs.AddAsync(job);

            foreach (var kv in group)
            {
                var r = kv.Value;
                _logger.LogInformation(
                    "[RETRY] Job {JobId} enfileirado (trigger=retry, tentativa {Attempt}/{Max}) — {Series} S{Season:D2}E{Episode:D2} ({Path})",
                    jobId, r.Attempt, MaxCatalogRetries, r.SeriesTitle, r.SeasonNumber, r.EpisodeNumber, r.FilePath);
            }
        }
    }

    private static string NormalizeRetryKey(string filePath) =>
        filePath.Replace('\\', '/').TrimEnd('/');
}
