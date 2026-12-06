using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using SeriesEntity = PlexAutoplay.Domain.Entities.Series;
using LibraryEntity = PlexAutoplay.Domain.Entities.Library;
using MovieEntity = PlexAutoplay.Domain.Entities.Movie;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Sincronização unificada em uma única passada:
/// Para cada biblioteca SHOW → séries → episódios → marcadores (mesmo passo).
/// Cascade delete em remoções (biblioteca → séries → episódios → marcadores).
/// Trace detalhado em cada etapa.
/// </summary>
public sealed class UnifiedSyncUseCase
{
    private readonly IPlexApiClient _plexClient;
    private readonly ILibraryRepository _libraryRepo;
    private readonly ISeriesRepository _seriesRepo;
    private readonly ISeriesEpisodeRepository _episodeRepo;
    private readonly IMarkerRepository _markerRepo;
    private readonly IMarkerDetectionService _markerDetection;
    private readonly IAppSettingsStore _settings;
    private readonly IScanJobRepository _scanJobs;
    private readonly IScanJobLogStore _scanJobLogs;
    private readonly ISyncTraceEntryStore _traceEntries;
    private readonly ILogger<UnifiedSyncUseCase> _logger;

    public UnifiedSyncUseCase(
        IPlexApiClient plexClient,
        ILibraryRepository libraryRepo,
        ISeriesRepository seriesRepo,
        ISeriesEpisodeRepository episodeRepo,
        IMarkerRepository markerRepo,
        IMarkerDetectionService markerDetection,
        IAppSettingsStore settings,
        IScanJobRepository scanJobs,
        IScanJobLogStore scanJobLogs,
        ISyncTraceEntryStore traceEntries,
        ILogger<UnifiedSyncUseCase> logger)
    {
        _plexClient = plexClient;
        _libraryRepo = libraryRepo;
        _seriesRepo = seriesRepo;
        _episodeRepo = episodeRepo;
        _markerRepo = markerRepo;
        _markerDetection = markerDetection;
        _settings = settings;
        _scanJobs = scanJobs;
        _scanJobLogs = scanJobLogs;
        _traceEntries = traceEntries;
        _logger = logger;
    }

    /// <summary>
    /// Executa sincronização completa com trace detalhado.
    /// </summary>
    public async Task<UnifiedSyncResult> RunAsync(CancellationToken ct, string jobId)
    {
        var overallStopwatch = Stopwatch.StartNew();
        Log(jobId, "info", "═══ INÍCIO SINCRONIZAÇÃO UNIFICADA ═══");

        // Contadores de episódio (visíveis no try/catch para salvar no job)
        int episodesProcessed = 0, episodesSkipped = 0, episodesErrors = 0;

        try
        {
            // Atualiza job para running
            var job = await _scanJobs.GetByIdAsync(jobId);
            if (job != null)
            {
                job.Status = "running";
                job.UpdatedAt = DateTime.UtcNow;
                await _scanJobs.UpdateAsync(job);
            }

            // Otimização: busca todos os RatingKeys com marcadores de uma vez (single query)
            var markersWithExistingMarkers = await _markerRepo.GetRatingKeysWithMarkersAsync();
            Log(jobId, "info", $"[CACHE] {markersWithExistingMarkers.Count} episódios já possuem marcadores na base");

            if (markersWithExistingMarkers.Count == 0)
            {
                Log(jobId, "warning", "[CACHE] AVISO: nenhum episódio com marcadores encontrado na base de dados. Todos os episódios serão processados.");
            }

            var librariesResult = await _plexClient.GetLibrariesAsync();
            if (librariesResult.Failed)
            {
                var error = librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex";
                await FinishJobAsync(jobId, "failed", error, overallStopwatch);
                return UnifiedSyncResult.Fail(error);
            }

            var showLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
            var movieLibraries = librariesResult.Libraries.Where(l => l.Type == "movie").ToList();
            var settings = await _settings.GetAsync();

            int librariesInserted = 0, librariesUpdated = 0, librariesRemoved = 0;
            int seriesInserted = 0, seriesUpdated = 0, seriesRemoved = 0;
            int markersDetected = 0;

            // Processa cada biblioteca SHOW
            foreach (var lib in showLibraries)
            {
                ct.ThrowIfCancellationRequested();
                var libStopwatch = Stopwatch.StartNew();

                // Trace: biblioteca
                _scanJobs.UpdateTrace(jobId, "catalog:library", lib.Key, lib.Title);
                Log(jobId, "info", $"[BIBLIOTECA] Iniciando: \"{lib.Title}\" (Key: {lib.Key})");

                // Upsert biblioteca
                var localLibs = await _libraryRepo.GetAllAsync();
                var existingLib = localLibs.FirstOrDefault(l => l.RatingKey == lib.Key);
                if (existingLib == null)
                {
                    await _libraryRepo.UpsertAsync(new LibraryEntity
                    {
                        RatingKey = lib.Key,
                        Title = lib.Title,
                        Type = lib.Type,
                        Agent = lib.Agent
                    });
                    librariesInserted++;
                    Log(jobId, "info", $"[BIBLIOTECA] ✓ INSERIDA: \"{lib.Title}\" (Key: {lib.Key})");
                }
                else
                {
                    await _libraryRepo.UpsertAsync(new LibraryEntity
                    {
                        RatingKey = lib.Key,
                        Title = lib.Title,
                        Type = lib.Type,
                        Agent = lib.Agent
                    });
                    librariesUpdated++;
                    Log(jobId, "info", $"[BIBLIOTECA] ↻ ATUALIZADA: \"{lib.Title}\" (Key: {lib.Key})");
                }

                // Obtém séries do Plex para esta biblioteca
                var seriesResult = await _plexClient.GetSeriesAsync(lib.Key, 0, int.MaxValue);
                if (seriesResult.Failed)
                {
                    Log(jobId, "warning", $"[BIBLIOTECA {lib.Key}] Falha ao buscar séries: {seriesResult.ErrorMessage}");
                    continue;
                }

                var plexSeries = seriesResult.Items.ToList();
                var localSeries = await _seriesRepo.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
                var localSeriesList = localSeries.Items.ToList();
                var plexSeriesKeys = plexSeries.Select(s => s.RatingKey).ToHashSet();
                var localSeriesKeys = localSeriesList.Select(s => s.RatingKey).ToHashSet();

                // Bulk fetch all episodes for this library (single API call instead of N per-series).
                var plexLibraryEpisodes = await FetchLibraryEpisodesAsync(jobId, lib.Key, plexSeries);

                // Processa cada série
                foreach (var plexSerie in plexSeries)
                {
                    ct.ThrowIfCancellationRequested();
                    var seriesStopwatch = Stopwatch.StartNew();

                    // Trace: série
                    _scanJobs.UpdateTrace(jobId, "catalog:series", lib.Key, lib.Title, plexSerie.RatingKey, plexSerie.Title);
                    Log(jobId, "info", $"[SÉRIE] Iniciando: \"{plexSerie.Title}\" (Key: {plexSerie.RatingKey})");

                    // Upsert série
                    var existingSeries = localSeriesList.FirstOrDefault(s => s.RatingKey == plexSerie.RatingKey);
                    if (existingSeries == null)
                    {
                        await _seriesRepo.UpsertAsync(new SeriesEntity
                        {
                            RatingKey = plexSerie.RatingKey,
                            LibraryRatingKey = lib.Key,
                            Title = plexSerie.Title,
                            Summary = plexSerie.Summary,
                            Thumb = plexSerie.Thumb,
                            Genre = plexSerie.Genre
                        });
                        seriesInserted++;
                        Log(jobId, "info", $"[SÉRIE] ✓ INSERIDA: \"{plexSerie.Title}\" (Key: {plexSerie.RatingKey})");
                    }
                    else
                    {
                        await _seriesRepo.UpsertAsync(new SeriesEntity
                        {
                            RatingKey = plexSerie.RatingKey,
                            LibraryRatingKey = lib.Key,
                            Title = plexSerie.Title,
                            Summary = plexSerie.Summary,
                            Thumb = plexSerie.Thumb,
                            Genre = plexSerie.Genre
                        });
                        seriesUpdated++;
                        Log(jobId, "info", $"[SÉRIE] ↻ ATUALIZADA: \"{plexSerie.Title}\" (Key: {plexSerie.RatingKey})");
                    }

                    // Obtain episodes for this series — bulk API per library, filtered locally.
                    var seriesEpisodes = plexLibraryEpisodes
                        .Where(e => !string.IsNullOrEmpty(e.ParentRatingKey) && e.ParentRatingKey == plexSerie.RatingKey)
                        .ToList();

                    var plexEpisodes = seriesEpisodes;
                    var plexEpisodeKeys = plexEpisodes.Select(e => e.RatingKey).ToHashSet();

                    // Fallback per-series API only if bulk returned nothing (shouldn't happen, but safety net)
                    if (plexEpisodeKeys.Count == 0)
                    {
                        _logger.LogWarning("[BIBLIOTECA {LibKey}] Série {SeriesKey} não retornou episódios no bulk fetch", lib.Key, plexSerie.RatingKey);
                        var episodesResult = await _plexClient.GetSeriesEpisodesAsync(plexSerie.RatingKey);
                        if (episodesResult.Failed)
                        {
                            episodesErrors++;
                            Log(jobId, "warning", $"[SÉRIE {plexSerie.RatingKey}] Falha ao buscar episódios: {episodesResult.ErrorMessage}");
                            continue;
                        }
                        plexEpisodes = episodesResult.Episodes.ToList();
                        plexEpisodeKeys = plexEpisodes.Select(e => e.RatingKey).ToHashSet();
                    }

                    var localEpisodes = (await _episodeRepo.GetBySeriesRatingKeyAsync(plexSerie.RatingKey)).ToList();
                    var localEpisodeKeys = localEpisodes.Select(e => e.RatingKey).ToHashSet();

                    // Processa cada episódio (inclui detecção de marcadores)
                    foreach (var plexEp in plexEpisodes)
                    {
                        ct.ThrowIfCancellationRequested();
                        var epStopwatch = Stopwatch.StartNew();

                        // Trace: episódio em processamento
                        LogEpisodeTrace(jobId,
                            lib.Key, lib.Title,
                            plexSerie.RatingKey, plexSerie.Title,
                            plexEp.RatingKey, plexEp.Title,
                            plexEp.ParentIndex, plexEp.Index,
                            "processing", null);

                        Log(jobId, "info", $"[EP] Processando: S{plexEp.ParentIndex:D2}E{plexEp.Index:D2} \"{plexEp.Title}\" (Key: {plexEp.RatingKey})");

                        var seed = new EpisodeSeed(
                            plexEp.RatingKey,
                            plexSerie.RatingKey,
                            plexEp.ParentIndex,
                            plexEp.Index,
                            plexEp.Title,
                            plexEp.FilePath);

                        // Passa o conjunto pré-computado para evitar N queries individuais ao DB
                        var detectionResult = await _markerDetection.DetectAsync(seed, settings.MediaRoots, markersWithExistingMarkers, "detected", ct);

                        if (detectionResult.Success)
                        {
                            if (detectionResult.MarkerType == "skipped")
                            {
                                episodesSkipped++;
                                LogEpisodeTrace(jobId,
                                    lib.Key, lib.Title,
                                    plexSerie.RatingKey, plexSerie.Title,
                                    plexEp.RatingKey, plexEp.Title,
                                    plexEp.ParentIndex, plexEp.Index,
                                    "skipped", "already has markers");
                                Log(jobId, "info", $"[EP {plexEp.RatingKey}] ⏭ PULADO (já tem marcadores): S{plexEp.ParentIndex:D2}E{plexEp.Index:D2} \"{plexEp.Title}\"");
                            }
                            else
                            {
                                episodesProcessed++;
                                if (detectionResult.MarkerType != "none")
                                {
                                    markersDetected++;
                                }

                                // Trace individual markers (intro/credits)
                                if (detectionResult.IntroStartMs.HasValue && detectionResult.IntroEndMs.HasValue)
                                {
                                    _scanJobs.UpdateTrace(jobId, "markers:intro",
                                        lib.Key, lib.Title,
                                        plexSerie.RatingKey, plexSerie.Title,
                                        plexEp.RatingKey, plexEp.Title,
                                        plexEp.ParentIndex, plexEp.Index,
                                        "detected",
                                        $"intro: {detectionResult.IntroStartMs}ms - {detectionResult.IntroEndMs}ms",
                                        null);
                                    Log(jobId, "info", $"[EP {plexEp.RatingKey}] 🎬 INTRO: {detectionResult.IntroStartMs}ms - {detectionResult.IntroEndMs}ms");
                                }
                                if (detectionResult.CreditsStartMs.HasValue && detectionResult.CreditsEndMs.HasValue)
                                {
                                    _scanJobs.UpdateTrace(jobId, "markers:credits",
                                        lib.Key, lib.Title,
                                        plexSerie.RatingKey, plexSerie.Title,
                                        plexEp.RatingKey, plexEp.Title,
                                        plexEp.ParentIndex, plexEp.Index,
                                        "detected",
                                        $"credits: {detectionResult.CreditsStartMs}ms - {detectionResult.CreditsEndMs}ms",
                                        null);
                                    Log(jobId, "info", $"[EP {plexEp.RatingKey}] 🎬 CREDITS: {detectionResult.CreditsStartMs}ms - {detectionResult.CreditsEndMs}ms");
                                }

                                LogEpisodeTrace(jobId,
                                    lib.Key, lib.Title,
                                    plexSerie.RatingKey, plexSerie.Title,
                                    plexEp.RatingKey, plexEp.Title,
                                    plexEp.ParentIndex, plexEp.Index,
                                    "detected", detectionResult.ToMarkerDetailsJson());
                                Log(jobId, "info", $"[EP {plexEp.RatingKey}] ✅ {detectionResult.MarkerType.ToUpper()}: S{plexEp.ParentIndex:D2}E{plexEp.Index:D2} \"{plexEp.Title}\"");
                            }
                        }
                        else
                        {
                            episodesErrors++;
                            LogEpisodeTrace(jobId,
                                lib.Key, lib.Title,
                                plexSerie.RatingKey, plexSerie.Title,
                                plexEp.RatingKey, plexEp.Title,
                                plexEp.ParentIndex, plexEp.Index,
                                "error", detectionResult.ErrorMessage);
                            Log(jobId, "error", $"[EP {plexEp.RatingKey}] ✗ ERRO: {detectionResult.ErrorMessage}");
                        }
                    }

                    // Remove episódios órfãos (não estão mais no Plex) → CASCADE markers
                    var orphanEpisodeKeys = localEpisodeKeys.Except(plexEpisodeKeys).ToList();
                    foreach (var orphanKey in orphanEpisodeKeys)
                    {
                        ct.ThrowIfCancellationRequested();
                        var orphanEp = localEpisodes.FirstOrDefault(e => e.RatingKey == orphanKey);
                        await _episodeRepo.DeleteByRatingKeyAsync(orphanKey);
                        // Markers deletados via FK CASCADE
                        Log(jobId, "warning", $"[EP] ✗ REMOVIDO (órfão): \"{orphanEp?.Title ?? "desconhecido"}\" (Key: {orphanKey})");
                    }

                    Log(jobId, "info", $"[SÉRIE {plexSerie.RatingKey}] Concluída - {FormatDuration(seriesStopwatch.Elapsed)}");
                }

                // Remove séries órfãs → CASCADE episódios + marcadores
                var orphanSeriesKeys = localSeriesKeys.Except(plexSeriesKeys).ToList();
                foreach (var orphanKey in orphanSeriesKeys)
                {
                    ct.ThrowIfCancellationRequested();
                    var orphanSeries = localSeriesList.FirstOrDefault(s => s.RatingKey == orphanKey);
                    await _seriesRepo.DeleteByRatingKeyAsync(orphanKey);
                    seriesRemoved++;
                    Log(jobId, "warning", $"[SÉRIE] ✗ REMOVIDA (órfã): \"{orphanSeries?.Title ?? "desconhecido"}\" (Key: {orphanKey})");
                }

                Log(jobId, "info", $"[BIBLIOTECA {lib.Key}] Concluída - {FormatDuration(libStopwatch.Elapsed)}");
            }

            // Remove bibliotecas órfãs → CASCADE séries + episódios + marcadores
            var allLocalLibs = (await _libraryRepo.GetAllAsync()).Where(l => l.Type == "show").ToList();
            var allPlexLibKeys = showLibraries.Select(l => l.Key).ToHashSet();
            var orphanLibKeys = allLocalLibs.Where(l => !allPlexLibKeys.Contains(l.RatingKey)).Select(l => l.RatingKey).ToList();

            foreach (var orphanKey in orphanLibKeys)
            {
                ct.ThrowIfCancellationRequested();
                var orphanLib = allLocalLibs.FirstOrDefault(l => l.RatingKey == orphanKey);
                await _libraryRepo.DeleteAsync(orphanKey);
                librariesRemoved++;
                Log(jobId, "warning", $"[BIBLIOTECA] ✗ REMOVIDA (órfã): \"{orphanLib?.Title ?? "desconhecido"}\" (Key: {orphanKey})");
            }

            // Processa filmes (apenas catálogo, sem marcadores)
            foreach (var lib in movieLibraries)
            {
                ct.ThrowIfCancellationRequested();
                _scanJobs.UpdateTrace(jobId, "catalog:library", lib.Key, lib.Title);

                var localLibs = await _libraryRepo.GetAllAsync();
                var existingLib = localLibs.FirstOrDefault(l => l.RatingKey == lib.Key);
                if (existingLib == null)
                {
                    await _libraryRepo.UpsertAsync(new LibraryEntity
                    {
                        RatingKey = lib.Key,
                        Title = lib.Title,
                        Type = lib.Type,
                        Agent = lib.Agent
                    });
                    librariesInserted++;
                }
                else
                {
                    await _libraryRepo.UpsertAsync(new LibraryEntity
                    {
                        RatingKey = lib.Key,
                        Title = lib.Title,
                        Type = lib.Type,
                        Agent = lib.Agent
                    });
                    librariesUpdated++;
                }
            }

            // Remove bibliotecas de filmes órfãs
            var allLocalMovieLibs = (await _libraryRepo.GetAllAsync()).Where(l => l.Type == "movie").ToList();
            var allPlexMovieLibKeys = movieLibraries.Select(l => l.Key).ToHashSet();
            var orphanMovieLibKeys = allLocalMovieLibs.Where(l => !allPlexMovieLibKeys.Contains(l.RatingKey)).Select(l => l.RatingKey).ToList();

            foreach (var orphanKey in orphanMovieLibKeys)
            {
                ct.ThrowIfCancellationRequested();
                var orphanLib = allLocalMovieLibs.FirstOrDefault(l => l.RatingKey == orphanKey);
                await _libraryRepo.DeleteAsync(orphanKey);
                librariesRemoved++;
            }

            overallStopwatch.Stop();

            // Salva os contadores no job (TraceEndpoints/UX usam estes campos)
            var jobFinal = await _scanJobs.GetByIdAsync(jobId);
            if (jobFinal != null)
            {
                jobFinal.Status = "completed";
                jobFinal.Processed = episodesProcessed;
                jobFinal.Skipped = episodesSkipped;
                jobFinal.Errors = episodesErrors;
                jobFinal.UpdatedAt = DateTime.UtcNow;
                jobFinal.DurationSeconds = (long)overallStopwatch.Elapsed.TotalSeconds;
                await _scanJobs.UpdateAsync(jobFinal);
            }

            _scanJobs.UpdateTrace(jobId, "completed");
            Log(jobId, "info", $"═══ FIM SINCRONIZAÇÃO UNIFICADA - {FormatDuration(overallStopwatch.Elapsed)} ═══");
            Log(jobId, "info", $"Resumo: libs +{librariesInserted} ~{librariesUpdated} -{librariesRemoved} | séries +{seriesInserted} ~{seriesUpdated} -{seriesRemoved} | eps +{episodesProcessed} ⏭{episodesSkipped} ✗{episodesErrors} | markers +{markersDetected}");

            return UnifiedSyncResult.Ok(
                librariesInserted, librariesUpdated, librariesRemoved,
                seriesInserted, seriesUpdated, seriesRemoved,
                0, 0, 0, // movies counts (not tracked in detail)
                episodesProcessed, episodesSkipped, episodesErrors,
                markersDetected);
        }
        catch (OperationCanceledException)
        {
            overallStopwatch.Stop();

            var jobCancel = await _scanJobs.GetByIdAsync(jobId);
            if (jobCancel != null)
            {
                jobCancel.Status = "cancelled";
                jobCancel.ErrorMessage = "Cancelado pelo usuário";
                jobCancel.Processed = episodesProcessed;
                jobCancel.Skipped = episodesSkipped;
                jobCancel.Errors = episodesErrors;
                jobCancel.UpdatedAt = DateTime.UtcNow;
                jobCancel.DurationSeconds = (long)overallStopwatch.Elapsed.TotalSeconds;
                await _scanJobs.UpdateAsync(jobCancel);
            }

            _scanJobs.UpdateTrace(jobId, "cancelled");
            Log(jobId, "warning", "═══ SINCRONIZAÇÃO CANCELADA ═══");
            return UnifiedSyncResult.Fail("Cancelado pelo usuário");
        }
        catch (Exception ex)
        {
            overallStopwatch.Stop();

            var jobError = await _scanJobs.GetByIdAsync(jobId);
            if (jobError != null)
            {
                jobError.Status = "failed";
                jobError.ErrorMessage = ex.Message;
                jobError.Processed = episodesProcessed;
                jobError.Skipped = episodesSkipped;
                jobError.Errors = episodesErrors;
                jobError.UpdatedAt = DateTime.UtcNow;
                jobError.DurationSeconds = (long)overallStopwatch.Elapsed.TotalSeconds;
                await _scanJobs.UpdateAsync(jobError);
            }

            _scanJobs.UpdateTrace(jobId, "failed", markerError: ex.Message);
            Log(jobId, "error", $"═══ FIM SINCRONIZAÇÃO (FALHA) - {ex.Message} ═══");
            return UnifiedSyncResult.Fail(ex.Message);
        }
    }

    private async Task FinishJobAsync(string jobId, string status, string? error, Stopwatch stopwatch)
    {
        var job = await _scanJobs.GetByIdAsync(jobId);
        if (job != null)
        {
            job.Status = status;
            job.ErrorMessage = error;
            job.UpdatedAt = DateTime.UtcNow;
            job.DurationSeconds = (long)stopwatch.Elapsed.TotalSeconds;
            await _scanJobs.UpdateAsync(job);
        }
    }

    private void Log(string jobId, string level, string message)
    {
        _ = Task.Run(async () => await _scanJobLogs.AddLogAsync(jobId, level, message));
        switch (level.ToLower())
        {
            case "debug": _logger.LogDebug(message); break;
            case "info": _logger.LogInformation(message); break;
            case "warning": _logger.LogWarning(message); break;
            case "error": _logger.LogError(message); break;
            default: _logger.LogInformation(message); break;
        }
    }

    private static string FormatDuration(TimeSpan ts)
    {
        if (ts.TotalSeconds < 1) return $"{ts.TotalMilliseconds:F0}ms";
        if (ts.TotalMinutes < 1) return $"{ts.TotalSeconds:F1}s";
        if (ts.TotalHours < 1) return $"{ts.TotalMinutes:F1}min";
        return $"{ts.TotalHours:F1}h";
    }

    /// <summary>
    /// Fetches all episodes for a library in a single bulk API call.
    /// Retries once on failure, then falls back per-series for each series.
    /// Returns an empty list on persistent failure (safety net).
    /// </summary>
    private async Task<IReadOnlyList<PlexEpisodeDto>> FetchLibraryEpisodesAsync(string jobId, string libraryKey, IReadOnlyList<PlexSeriesDto> seriesList)
    {
        // Try bulk fetch first
        var bulkResult = await _plexClient.GetEpisodesAsync(libraryKey);
        if (!bulkResult.Failed && bulkResult.Episodes.Count > 0)
        {
            Log(jobId, "debug", $"[BIBLIOTECA {libraryKey}] Bulk fetch: {bulkResult.Episodes.Count} episódios obtidos (1 requisição)");
            return bulkResult.Episodes;
        }

        // Fallback: per-series fetch if bulk failed or returned empty
        Log(jobId, "warning", $"[BIBLIOTECA {libraryKey}] Bulk fetch falhou/vazio, fallback para per-series ({seriesList.Count} séries)");
        var allEpisodes = new List<PlexEpisodeDto>();
        foreach (var series in seriesList)
        {
            try
            {
                var result = await _plexClient.GetSeriesEpisodesAsync(series.RatingKey);
                if (!result.Failed)
                    allEpisodes.AddRange(result.Episodes);
            }
            catch (Exception ex)
            {
                Log(jobId, "warning", $"[BIBLIOTECA {libraryKey}] Fallback per-series falhou para série {series.RatingKey}: {ex.Message}");
            }
        }
        return allEpisodes;
    }

    private void EnqueueTraceEntry(string jobId, SyncTraceEntry entry)
    {
        // Fire-and-forget: não bloqueia o sync se DB estiver ocupado
        _ = Task.Run(async () =>
        {
            try { await _traceEntries.AddAsync(jobId, entry); }
            catch { /* trace is non-critical */ }
        });
    }

    private void LogEpisodeTrace(
        string jobId,
        string libraryKey, string libraryTitle,
        string seriesKey, string seriesTitle,
        string episodeKey, string episodeTitle,
        int? seasonNumber, int? episodeNumber,
        string status, string? markerDetails = null)
    {
        EnqueueTraceEntry(jobId, new SyncTraceEntry(
            JobId: jobId,
            EventType: "episode",
            Title: episodeTitle,
            Subtitle: $"S{seasonNumber:D2}E{episodeNumber:D2}",
            Status: status,
            LibraryKey: libraryKey,
            LibraryTitle: libraryTitle,
            SeriesKey: seriesKey,
            SeriesTitle: seriesTitle,
            EpisodeKey: episodeKey,
            SeasonNumber: seasonNumber?.ToString(),
            EpisodeNumber: episodeNumber?.ToString(),
            MarkerDetails: markerDetails,
            Timestamp: DateTime.UtcNow
        ));

        // Atualiza o current do job também (para o trace endpoint atual)
        // Adiciona skippedDelta: 1 quando status é "skipped" para contador em tempo real
        var skippedDelta = status == "skipped" ? 1 : (int?)null;
        _scanJobs.UpdateTrace(jobId, "markers:episode",
            libraryKey, libraryTitle,
            seriesKey, seriesTitle,
            episodeKey, episodeTitle,
            seasonNumber, episodeNumber,
            status, markerDetails, null,
            skippedDelta: skippedDelta);
    }

    private void LogSeriesTrace(
        string jobId,
        string libraryKey, string libraryTitle,
        string seriesKey, string seriesTitle,
        string status)
    {
        EnqueueTraceEntry(jobId, new SyncTraceEntry(
            JobId: jobId,
            EventType: "series",
            Title: seriesTitle,
            Subtitle: null,
            Status: status,
            LibraryKey: libraryKey,
            LibraryTitle: libraryTitle,
            SeriesKey: seriesKey,
            SeriesTitle: seriesTitle,
            EpisodeKey: null,
            SeasonNumber: null,
            EpisodeNumber: null,
            MarkerDetails: null,
            Timestamp: DateTime.UtcNow
        ));
    }
}

/// <summary>Resultado da sincronização unificada.</summary>
public sealed record UnifiedSyncResult(
    bool Success,
    int LibrariesInserted, int LibrariesUpdated, int LibrariesRemoved,
    int SeriesInserted, int SeriesUpdated, int SeriesRemoved,
    int MoviesInserted, int MoviesUpdated, int MoviesRemoved,
    int EpisodesProcessed, int EpisodesSkipped, int EpisodesErrors,
    int MarkersDetected,
    string? ErrorMessage)
{
    public static UnifiedSyncResult Ok(
        int li, int lu, int lr,
        int si, int su, int sr,
        int mi, int mu, int mr,
        int ep, int esk, int ee,
        int md) =>
        new(true, li, lu, lr, si, su, sr, mi, mu, mr, ep, esk, ee, md, null);

    public static UnifiedSyncResult Fail(string error) =>
        new(false, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, error);
}