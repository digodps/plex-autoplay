using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Domain.ValueObjects;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using System.Threading;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Sincronização filesystem-first: escaneia arquivos no disco, busca apenas o necessário do Plex,
/// e detecta marcadores apenas para episódios com arquivos locais.
/// </summary>
public sealed class FileSystemAwareSyncUseCase : ISyncRunner
{
    private readonly IPlexApiClient _plexClient;
    private readonly ILibraryRepository _libraryRepo;
    private readonly ISeriesRepository _seriesRepo;
    private readonly ISeriesEpisodeRepository _episodeRepo;
    private readonly IMarkerRepository _markerRepo;
    private readonly IMarkerDetector _markerDetector;
    private readonly IPathResolver _pathResolver;
    private readonly IScanJobRepository _scanJobs;
    private readonly IScanJobLogStore _scanJobLogs;
    private readonly ISyncTraceEntryStore _traceEntries;
    private readonly ILogger<FileSystemAwareSyncUseCase> _logger;
    private readonly LibraryLocationResolver _libraryResolver;

    public FileSystemAwareSyncUseCase(
        IPlexApiClient plexClient,
        ILibraryRepository libraryRepo,
        ISeriesRepository seriesRepo,
        ISeriesEpisodeRepository episodeRepo,
        IMarkerRepository markerRepo,
        IMarkerDetector markerDetector,
        IPathResolver pathResolver,
        IScanJobRepository scanJobs,
        IScanJobLogStore scanJobLogs,
        ISyncTraceEntryStore traceEntries,
        ILogger<FileSystemAwareSyncUseCase> logger,
        LibraryLocationResolver libraryResolver)
    {
        _plexClient = plexClient;
        _libraryRepo = libraryRepo;
        _seriesRepo = seriesRepo;
        _episodeRepo = episodeRepo;
        _markerRepo = markerRepo;
        _markerDetector = markerDetector;
        _pathResolver = pathResolver;
        _scanJobs = scanJobs;
        _scanJobLogs = scanJobLogs;
        _traceEntries = traceEntries;
        _logger = logger;
        _libraryResolver = libraryResolver;
    }

    public enum SyncMode
    {
        All,
        Library,
        Series,
        /// <summary>Processa apenas um episódio específico (delta sync).</summary>
        DeltaEpisode,
        /// <summary>@deprecated Use DeltaEpisode. Mantido para compatibilidade.</summary>
        [Obsolete("Use DeltaEpisode. Será removido na v2.0.")]
        Episode = DeltaEpisode
    }

    /// <summary>
    /// Controla o comportamento de skip de marcadores durante a sincronização.
    /// Separação de responsabilidades: SyncMode controla o escopo; ScanForceMode controla o comportamento de skip.
    /// </summary>
    public enum ScanForceMode
    {
        /// <summary>Pula se tiver intro E créditos (comportamento atual).</summary>
        Default,
        /// <summary>Nunca pula — rescan completo em todos os episódios.</summary>
        ForceAll,
        /// <summary>Só processa episódios sem nenhum marcador.</summary>
        DeltaOnly,
        /// <summary>Só processa episódios com marcadores parciais (intro sem créditos OU créditos sem intro).</summary>
        PartialOnly
    }

    public record SyncRequest(SyncMode Mode, string? LibraryKey = null, string? SeriesKey = null, string? EpisodeRatingKey = null);

    /// <summary>
    /// Episódio presente no disco mas ainda não indexado pelo Plex — candidato a
    /// revalidação incremental (o scanner incremental do PMS leva alguns minutos
    /// para reconhecer arquivos novos; ver SynchronizationBackgroundService).
    /// </summary>
    public record UnresolvedEpisode(
        string SeriesTitle,
        string? LibraryKey,
        int SeasonNumber,
        int EpisodeNumber,
        string FilePath);

    public record ScanSummary(
        int SeriesScanned,
        int EpisodesScanned,
        int EpisodesProcessed,
        int EpisodesSkipped,
        int EpisodesErrors,
        int MarkersDetected,
        TimeSpan Duration,
        IReadOnlyList<UnresolvedEpisode>? UnresolvedEpisodes = null);

    /// <summary>
    /// Uma série indexada do Plex, associada à biblioteca de origem.
    /// </summary>
    private sealed record IndexedSeries(PlexSeriesDto Series, PlexLibraryDto Library)
    {
        public string NormalizedTitle => NormalizeTitle(Series.Title);
    }

    public async Task<ScanSummary> RunAsync(SyncRequest request, IReadOnlyList<string> mediaRoots, CancellationToken ct = default, string? jobId = null, ScanForceMode scanForce = ScanForceMode.Default)
    {
        var overallStopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("[FSA] Iniciando filesystem-aware sync (mode={Mode})", request.Mode);

        // Guard clause: DeltaEpisode requer EpisodeRatingKey
        if (request.Mode == SyncMode.DeltaEpisode && string.IsNullOrEmpty(request.EpisodeRatingKey))
        {
            _logger.LogError("[FSA] DeltaEpisode mode requer EpisodeRatingKey");
            return new ScanSummary(0, 0, 0, 0, 1, 0, TimeSpan.Zero);
        }

        // Trace: início
        if (!string.IsNullOrEmpty(jobId))
        {
            _scanJobs.UpdateTrace(jobId, "starting");
        }

        int seriesScanned = 0, episodesScanned = 0, episodesProcessed = 0, episodesSkipped = 0, episodesErrors = 0, markersDetected = 0;
        var unresolvedEpisodes = new List<UnresolvedEpisode>();

        // Obter bibliotecas do Plex para resolver MediaRoot → Library
        var librariesResult = await _plexClient.GetLibrariesAsync();
        var showLibraries = librariesResult.Failed ? (IReadOnlyList<PlexLibraryDto>)[] : librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        _libraryResolver.Build(mediaRoots, showLibraries);

        // D5: Dictionary-based library lookup (O(1) vs O(n))
        var libraryDict = showLibraries.ToDictionary(l => l.Key, l => l);

        // Indexar todas as séries de todas as bibliotecas Plex (uma única passada paginada).
        // O filtro ?title.contains= do servidor é ignorado, então a correspondência é feita
        // localmente sobre este índice.
        var seriesIndex = await LoadSeriesIndexAsync(showLibraries, ct);

        // Trace: catálogo carregado
        if (!string.IsNullOrEmpty(jobId))
        {
            _scanJobs.UpdateTrace(jobId, "catalog:loaded");
        }

        // Resolver a série alvo (modo Series) — necessário para filtrar o disco.
        PlexSeriesDto? targetSeries = null;
        if (request.Mode == SyncMode.Series && !string.IsNullOrEmpty(request.SeriesKey))
        {
            targetSeries = seriesIndex.FirstOrDefault(i => i.Series.RatingKey == request.SeriesKey)?.Series;
            if (targetSeries == null)
            {
                _logger.LogWarning("[FSA] Série {SeriesKey} não encontrada no Plex", request.SeriesKey);
            }
        }

        // Escanear disco para encontrar séries e episódios
        var diskScans = ScanDisk(mediaRoots, request, showLibraries, targetSeries);
        seriesScanned = diskScans.Count;
        _logger.LogInformation("[FSA] Disco: {DiskSeries} séries indexadas de disco, {PlexSeries} séries no Plex",
            diskScans.Count, seriesIndex.Count);

        // Trace: disco escaneado
        if (!string.IsNullOrEmpty(jobId))
        {
            _scanJobs.UpdateTrace(jobId, "disk:scanned");
        }

        // D1: Bulk load existing markers (single query, HashSet for O(1) lookup)
        var existingMarkers = await _markerRepo.GetAllExistingMarkerPairsAsync();
        _logger.LogDebug("[FSA] Marcadores existentes carregados em bulk: {Count} pares (ref={Ref})", existingMarkers?.Count ?? -1, new IntPtr(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(existingMarkers)));

        foreach (var scan in diskScans)
        {
            ct.ThrowIfCancellationRequested();
            _logger.LogInformation("[FSA] Série do disco: {Series} ({Count} episódios)", scan.SeriesName, scan.EpisodePaths.Count);

            // Buscar no Plex (correspondência local — ver LoadSeriesIndexAsync/MatchSeries)
            var indexed = MatchSeries(scan, seriesIndex, request);
            if (indexed == null)
            {
                _logger.LogWarning("[FSA] Série não encontrada no Plex: {Series}", scan.SeriesName);

                // Série inteira ainda não indexada pelo Plex: registra todos os
                // episódios do disco para revalidação incremental posterior.
                foreach (var diskEp in scan.EpisodePaths)
                {
                    unresolvedEpisodes.Add(new UnresolvedEpisode(
                        scan.SeriesName,
                        _libraryResolver.Resolve(diskEp.FilePath)?.Key,
                        diskEp.SeasonNumber,
                        diskEp.EpisodeNumber,
                        diskEp.FilePath));
                }
                continue;
            }
            var plexSeries = indexed.Series;

            // Trace: processando série
            if (!string.IsNullOrEmpty(jobId))
            {
                var libKey = indexed.Library.Key;
                var libTitle = indexed.Library.Title;
                _scanJobs.UpdateTrace(jobId, "catalog:series", libKey, libTitle,
                    plexSeries.RatingKey, plexSeries.Title);
            }

            // Buscar episódios da série — tentar batch por biblioteca primeiro
            PlexEpisodesResult episodesResult;
            var sectionKey = indexed.Library.Key;
            try
            {
                var allEpisodesResult = await _plexClient.GetEpisodesAsync(sectionKey);
                if (!allEpisodesResult.Failed && allEpisodesResult.Episodes.Count > 0)
                {
                    // Filtrar localmente os episódios desta série (usando ParentRatingKey)
                    var seriesEpisodes = allEpisodesResult.Episodes
                        .Where(e => !string.IsNullOrEmpty(e.ParentRatingKey) && e.ParentRatingKey.Contains(plexSeries.RatingKey))
                        .ToList();
                    if (seriesEpisodes.Count > 0)
                    {
                        _logger.LogDebug("[FSA] Batch fetch: {Count} episódios obtidos por sectionKey {SectionKey}", seriesEpisodes.Count, sectionKey);
                        episodesResult = new PlexEpisodesResult(seriesEpisodes, false, null);
                    }
                    else
                    {
                        _logger.LogDebug("[FSA] Batch fetch retornou 0 para esta série, fallback para per-series");
                        episodesResult = await _plexClient.GetSeriesEpisodesAsync(plexSeries.RatingKey);
                    }
                }
                else
                {
                    _logger.LogDebug("[FSA] Batch fetch falhou ou vazio, fallback para per-series");
                    episodesResult = await _plexClient.GetSeriesEpisodesAsync(plexSeries.RatingKey);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug("[FSA] Batch fetch exception: {Error}, fallback para per-series", ex.Message);
                episodesResult = await _plexClient.GetSeriesEpisodesAsync(plexSeries.RatingKey);
            }

            if (episodesResult.Failed)
            {
                _logger.LogWarning("[FSA] Falha ao buscar episódios de {Series}: {Error}", plexSeries.Title, episodesResult.ErrorMessage);
                continue;
            }

            var plexEpisodes = episodesResult.Episodes.ToList();

            // D4: Prepare HashSet guards for library/series upsert (once per series)
            var knownLibraries = new HashSet<string>();
            var knownSeries = new HashSet<string>();

            // Resolver biblioteca uma vez por série (fora do loop de episódios)
            var library = _libraryResolver.Resolve(scan.EpisodePaths[0].FilePath);
            var libraryRatingKey = library?.Key ?? indexed.Library.Key;

            // Persistir biblioteca uma vez (evita FOREIGN KEY constraint na série)
            if (!string.IsNullOrEmpty(libraryRatingKey) && !knownLibraries.Contains(libraryRatingKey))
            {
                if (libraryDict.TryGetValue(libraryRatingKey, out var plexLib))
                {
                    await _libraryRepo.UpsertAsync(new Library
                    {
                        RatingKey = plexLib.Key,
                        Title = plexLib.Title
                    });
                    knownLibraries.Add(libraryRatingKey);
                    _logger.LogDebug("[FSA] Biblioteca persistida: {Title} ({Key})", plexLib.Title, plexLib.Key);
                }
            }

            // Persistir série uma vez (evita FOREIGN KEY constraint no episódio)
            if (!knownSeries.Contains(plexSeries.RatingKey))
            {
                await _seriesRepo.UpsertAsync(new PlexAutoplay.Domain.Entities.Series
                {
                    RatingKey = plexSeries.RatingKey,
                    LibraryRatingKey = libraryRatingKey,
                    Title = plexSeries.Title,
                    Summary = plexSeries.Summary,
                    Thumb = plexSeries.Thumb,
                    Genre = plexSeries.Genre
                });
                knownSeries.Add(plexSeries.RatingKey);
            }

            // Para cada episódio do disco, encontrar correspondência no Plex
            // e coletar os que precisam de detecção (para processamento paralelo depois)
            var episodesToDetect = new List<(DiskEpisode DiskEp, PlexEpisodeDto PlexEp, string EpId, string? LocalPath)>();

            foreach (var diskEp in scan.EpisodePaths)
            {
                ct.ThrowIfCancellationRequested();

                var epId = $"S{diskEp.SeasonNumber:D2}E{diskEp.EpisodeNumber:D2} \"{diskEp.FileName}\"";

                // Encontrar no Plex por temporada/episódio
                var plexEp = plexEpisodes.FirstOrDefault(e =>
                    e.ParentIndex == diskEp.SeasonNumber && e.Index == diskEp.EpisodeNumber);

                if (plexEp == null)
                {
                    _logger.LogWarning("[FSA] Episódio não encontrado no Plex: {EpId} (S{Season}E{Episode})", epId, diskEp.SeasonNumber, diskEp.EpisodeNumber);

                    // Arquivo no disco ainda não indexado pelo Plex: agenda revalidação
                    // incremental (o background service re-tenta com espera crescente).
                    unresolvedEpisodes.Add(new UnresolvedEpisode(
                        scan.SeriesName,
                        indexed.Library.Key,
                        diskEp.SeasonNumber,
                        diskEp.EpisodeNumber,
                        diskEp.FilePath));
                    continue;
                }

                // Filtro DeltaEpisode: só processa o episódio alvo
                if (!ShouldProcessEpisode(request, plexEp.RatingKey))
                {
                    continue;
                }

                episodesScanned++;

                // Trace: episódio em processamento
                if (!string.IsNullOrEmpty(jobId))
                {
                    var libTitle = libraryDict.TryGetValue(libraryRatingKey, out var libDto) ? libDto.Title : null;
                    EnqueueEpisodeTrace(jobId, libraryRatingKey, libTitle,
                        plexSeries.RatingKey, plexSeries.Title,
                        plexEp.RatingKey, plexEp.Title,
                        plexEp.ParentIndex, plexEp.Index,
                        "processing", null);
                }

                // D1: Skip se já tem marcador (HashSet O(1) vs DB query)
                var hasIntro = existingMarkers.Contains((plexEp.RatingKey, "intro"));
                var hasCredits = existingMarkers.Contains((plexEp.RatingKey, "credits"));

                if (ShouldSkipEpisode(scanForce, hasIntro, hasCredits))
                {
                    episodesSkipped++;
                    if (!string.IsNullOrEmpty(jobId))
                    {
                        string skipReason = scanForce switch
                        {
                            ScanForceMode.ForceAll => "forced scan skip",
                            ScanForceMode.DeltaOnly => hasIntro && hasCredits ? "already has markers" : "intro or credits exists",
                            ScanForceMode.PartialOnly => "partial only mode: not partial",
                            _ => "already has markers"
                        };

                        if (skipReason != "forced scan skip" || !hasIntro && !hasCredits)
                        {
                            EnqueueEpisodeTrace(jobId, libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var libSkip) ? libSkip.Title : null,
                                plexSeries.RatingKey, plexSeries.Title,
                                plexEp.RatingKey, plexEp.Title,
                                plexEp.ParentIndex, plexEp.Index,
                                "skipped", skipReason);
                        }

                        // Update trace with skipped delta for real-time counter
                        _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var libSkip2) ? libSkip2.Title : null,
                            plexSeries.RatingKey, plexSeries.Title,
                            plexEp.RatingKey, plexEp.Title,
                            plexEp.ParentIndex, plexEp.Index,
                            "skipped", skipReason,
                            skippedDelta: 1);
                    }
                    _logger.LogDebug("[FSA] SKIP ({Mode}): {EpId}", scanForce, epId);
                    continue;
                }

                if (scanForce == ScanForceMode.Default && hasIntro)
                {
                    episodesSkipped++;
                    if (!string.IsNullOrEmpty(jobId))
                    {
                        // Update trace with skipped delta for real-time counter
                        _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var libIntro) ? libIntro.Title : null,
                            plexSeries.RatingKey, plexSeries.Title,
                            plexEp.RatingKey, plexEp.Title,
                            plexEp.ParentIndex, plexEp.Index,
                            "skipped", "intro exists, credits missing",
                            skippedDelta: 1);
                    }
                    _logger.LogDebug("[FSA] SKIP (intro existente): {EpId}", epId);
                }

                // Não persistimos o episódio aqui — será feito atomicamente com os marcadores
                // dentro do Parallel.ForEachAsync (mesma conexão, mesma transação).
                // Isso evita FOREIGN KEY constraint failures causados por WAL snapshot
                // visibility gaps quando UpsertAsync e AddAsync usam conexões diferentes.

                // Resolver caminho local
                var localPath = _pathResolver.Resolve(mediaRoots, plexEp.FilePath);
                if (string.IsNullOrEmpty(localPath) || !System.IO.File.Exists(localPath))
                {
                    _logger.LogWarning("[FSA] Arquivo não encontrado: {Path}", localPath ?? "null");
                    if (!string.IsNullOrEmpty(jobId))
                    {
                        EnqueueEpisodeTrace(jobId, libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var l) ? l.Title : null,
                            plexSeries.RatingKey, plexSeries.Title,
                            plexEp.RatingKey, plexEp.Title,
                            plexEp.ParentIndex, plexEp.Index,
                            "skipped", "file not found");

                        // Update trace with skipped delta for real-time counter
                        _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var l2) ? l2.Title : null,
                            plexSeries.RatingKey, plexSeries.Title,
                            plexEp.RatingKey, plexEp.Title,
                            plexEp.ParentIndex, plexEp.Index,
                            "skipped", "file not found",
                            skippedDelta: 1);
                    }
                    continue;
                }

                // Adicionar à lista de episódios para detecção paralela
                episodesToDetect.Add((diskEp, plexEp, epId, localPath));
            }

            // Semaforo para serializar escritas no SQLite (evita SQLITE_BUSY sem bloquear threads)
            var dbWriteSemaphore = new SemaphoreSlim(1, 1);

            // Processar detecção de marcadores em paralelo (4 instâncias FFmpeg simultâneas)
            _logger.LogInformation("[FSA] episodesToDetect.Count={Count}", episodesToDetect.Count);
            if (episodesToDetect.Count > 1)
            {
                _logger.LogDebug("[FSA] Processando {Count} episódios em paralelo (4 FFmpeg)", episodesToDetect.Count);
            }

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = 2, // Reduzido de 4 para evitar SQLite contention em volumes Docker
                CancellationToken = ct
            };

            await Parallel.ForEachAsync(episodesToDetect, parallelOptions, async (ep, token) =>
            {
                var (diskEp, plexEp, epId, localPath) = ep;
                var ratingKey = plexEp.RatingKey;

                // Trace: episodio atual (fire-and-forget, ignora exceptions)
                if (!string.IsNullOrEmpty(jobId))
                {
                    try
                    {
                        var libTitle = libraryDict.TryGetValue(libraryRatingKey, out var l) ? l.Title : null;
                        _scanJobs.UpdateTrace(jobId, "markers:episode", libraryRatingKey, libTitle,
                            plexSeries.RatingKey, plexSeries.Title,
                            plexEp.RatingKey, plexEp.Title,
                            plexEp.ParentIndex, plexEp.Index);
                    }
                    catch { }
                }

                try
                {
                    _logger.LogInformation("[FSA] Detectando marcadores: {EpId} ({Path})", epId, localPath);
                    // Detectar marcadores (I/O de leitura no disco — pode ser paralelo)
                    var markers = _markerDetector.Detect(localPath).ToList();
                    _logger.LogInformation("[FSA] Detectados {Count} marcadores para {EpId}", markers.Count, epId);

                    // Trace marker detected (fire-and-forget)
                    foreach (var marker in markers)
                    {
                        if (!string.IsNullOrEmpty(jobId))
                        {
                            try
                            {
                                var startMs = marker.StartMs;
                                var endMs = marker.EndMs;
                                var libTitle2 = libraryDict.TryGetValue(libraryRatingKey, out var l2) ? l2.Title : null;
                                _scanJobs.UpdateTrace(jobId, $"markers:{marker.Kind}", libraryRatingKey, libTitle2,
                                    plexSeries.RatingKey, plexSeries.Title,
                                    plexEp.RatingKey, plexEp.Title,
                                    plexEp.ParentIndex, plexEp.Index,
                                    markerStatus: "detected",
                                    markerDetails: System.Text.Json.JsonSerializer.Serialize(new
                                    {
                                        markerType = marker.Kind,
                                        introStartMs = marker.Kind == "intro" ? (long?)startMs : null,
                                        introEndMs = marker.Kind == "intro" ? (long?)endMs : null,
                                        creditsStartMs = marker.Kind == "credits" ? (long?)startMs : null,
                                        creditsEndMs = marker.Kind == "credits" ? (long?)endMs : null
                                    }));
                            }
                            catch { }
                        }
                    }

                    // Upsert episode + insert markers atomically (single connection, single transaction).
                    // This avoids FOREIGN KEY constraint failures caused by WAL snapshot visibility
                    // gaps when UpsertAsync and AddAsync were called from different connections.
                    int insertedCount = 0;
                    await dbWriteSemaphore.WaitAsync(token);
                    try
                    {
                        try
                        {
                            insertedCount = await _episodeRepo.UpsertEpisodeWithMarkersAsync(
                                new PlexAutoplay.Domain.Entities.SeriesEpisode
                                {
                                    RatingKey = plexEp.RatingKey,
                                    SeriesRatingKey = plexSeries.RatingKey,
                                    SeasonNumber = plexEp.ParentIndex,
                                    EpisodeNumber = plexEp.Index,
                                    Title = plexEp.Title,
                                    Thumb = plexEp.Thumb ?? "",
                                    UpdatedAt = DateTime.UtcNow
                                },
                                markers.Select(m => new Marker
                                {
                                    RatingKey = ratingKey,
                                    Kind = m.Kind,
                                    StartMs = m.StartMs,
                                    EndMs = m.EndMs,
                                    Origin = "detected"
                                }));

                            // Update the in-memory HashSet to reflect what was inserted
                            lock (existingMarkers)
                            {
                                foreach (var m in markers)
                                {
                                    existingMarkers.Add((ratingKey, m.Kind));
                                }
                            }

                            Interlocked.Add(ref markersDetected, insertedCount);
                            _logger.LogInformation("[FSA] Marcadores inseridos atomicamente: {EpId} | {Inserted}/{Total}",
                                epId, insertedCount, markers.Count);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "[FSA] Erro ao persistir episódio/marcadores {EpId}: {Error}",
                                epId, ex.Message);
                            // Se UNIQUE constraint (race com outro worker), ignora
                            if (ex.Message.Contains("UNIQUE") || ex.Message.Contains("constraint"))
                            {
                                lock (existingMarkers)
                                {
                                    foreach (var m in markers)
                                    {
                                        existingMarkers.Add((ratingKey, m.Kind));
                                    }
                                }
                                _logger.LogDebug("[FSA] Episódio/marcadores já existem (ignora): {EpId}", epId);
                                insertedCount = 0;
                            }
                            else
                            {
                                throw; // erro real — propaga para o catch externo
                            }
                        }
                    }
                    finally
                    {
                        dbWriteSemaphore.Release();
                    }

                    Interlocked.Increment(ref episodesProcessed);

                    // Trace completed (fire-and-forget)
                    if (!string.IsNullOrEmpty(jobId))
                    {
                        try
                        {
                            var libTitle3 = libraryDict.TryGetValue(libraryRatingKey, out var l3) ? l3.Title : null;
                            _scanJobs.UpdateTrace(jobId, "markers:episode", libraryRatingKey, libTitle3,
                                plexSeries.RatingKey, plexSeries.Title,
                                plexEp.RatingKey, plexEp.Title,
                                plexEp.ParentIndex, plexEp.Index,
                                markerStatus: "completed", processedDelta: 1);

                            // Estado final na timeline (append-only)
                            var details = System.Text.Json.JsonSerializer.Serialize(new
                            {
                                introStartMs = markers.FirstOrDefault(m => m.Kind == "intro")?.StartMs,
                                introEndMs = markers.FirstOrDefault(m => m.Kind == "intro")?.EndMs,
                                creditsStartMs = markers.FirstOrDefault(m => m.Kind == "credits")?.StartMs,
                                creditsEndMs = markers.FirstOrDefault(m => m.Kind == "credits")?.EndMs
                            });
                            EnqueueEpisodeTrace(jobId, libraryRatingKey, libTitle3,
                                plexSeries.RatingKey, plexSeries.Title,
                                plexEp.RatingKey, plexEp.Title,
                                plexEp.ParentIndex, plexEp.Index,
                                "detected", details);
                        }
                        catch { }
                    }
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref episodesErrors);
                    _logger.LogError(ex, "[FSA] Erro ao detectar marcadores: {EpId}", epId);

                    if (!string.IsNullOrEmpty(jobId))
                    {
                        try
                        {
                            var libTitle4 = libraryDict.TryGetValue(libraryRatingKey, out var l4) ? l4.Title : null;
                            _scanJobs.UpdateTrace(jobId, "markers:episode", libraryRatingKey, libTitle4,
                                plexSeries.RatingKey, plexSeries.Title,
                                plexEp.RatingKey, plexEp.Title,
                                plexEp.ParentIndex, plexEp.Index,
                                markerStatus: "error", markerError: ex.Message, errorsDelta: 1);

                            // Estado final na timeline (append-only)
                            EnqueueEpisodeTrace(jobId, libraryRatingKey, libTitle4,
                                plexSeries.RatingKey, plexSeries.Title,
                                plexEp.RatingKey, plexEp.Title,
                                plexEp.ParentIndex, plexEp.Index,
                                "error", ex.Message);
                        }
                        catch { }
                    }
                }
            });
        }

        // Trace: concluído
        if (!string.IsNullOrEmpty(jobId))
        {
            _scanJobs.UpdateTrace(jobId, "completed");
        }

        overallStopwatch.Stop();

        _logger.LogInformation("[FSA] Conclusão: {Series} séries, {Episodes} episódios, {Processed} processados, {Skipped} pulados, {Errors} erros, {Markers} marcadores ({Duration})",
            seriesScanned, episodesScanned, episodesProcessed, episodesSkipped, episodesErrors, markersDetected, overallStopwatch.Elapsed);

        return new ScanSummary(
            SeriesScanned: seriesScanned,
            EpisodesScanned: episodesScanned,
            EpisodesProcessed: episodesProcessed,
            EpisodesSkipped: episodesSkipped,
            EpisodesErrors: episodesErrors,
            MarkersDetected: markersDetected,
            Duration: overallStopwatch.Elapsed,
            UnresolvedEpisodes: unresolvedEpisodes);
    }

    /// <summary>
    /// Carrega todas as séries de todas as bibliotecas SHOW (paginado).
    /// O servidor Plex ignora o parâmetro de filtro ?title.contains=, então nenhuma
    /// correspondência é feita no servidor — tudo é feito localmente.
    /// </summary>
    private async Task<IReadOnlyList<IndexedSeries>> LoadSeriesIndexAsync(IReadOnlyList<PlexLibraryDto> showLibraries, CancellationToken ct)
    {
        var index = new ConcurrentBag<IndexedSeries>();

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = Math.Max(2, Math.Min(Environment.ProcessorCount, 8)),
            CancellationToken = ct
        };

        await Parallel.ForEachAsync(showLibraries, parallelOptions, async (lib, token) =>
        {
            var offset = 0;
            var pageSize = 100;

            while (true)
            {
                var page = await _plexClient.GetSeriesAsync(lib.Key, offset, pageSize);
                if (page.Failed)
                {
                    _logger.LogWarning("[FSA] Falha ao carregar séries da biblioteca {Library} ({Key})", lib.Title, lib.Key);
                    break;
                }

                if (page.Items.Count == 0)
                    break;

                foreach (var s in page.Items)
                {
                    index.Add(new IndexedSeries(s, lib));
                }

                if (page.Items.Count < pageSize)
                    break;

                offset += pageSize;

                if (offset > 5000) // proteção contra loop em servidores que ignoram paginação
                    break;
            }
        });

        return index.ToList();
    }

    /// <summary>
    /// Encontra a série do Plex correspondente a uma entrada de disco.
    /// Tenta primeiro a biblioteca de origem do disco (mais provável), depois o resto.
    /// Correspondência exata (normalizada) antes de correspondência por tokens.
    /// </summary>
    private IndexedSeries? MatchSeries(ScanEntry scan, IReadOnlyList<IndexedSeries> index, SyncRequest request)
    {
        if (index.Count == 0)
            return null;

        var diskName = scan.NormalizedName;
        if (string.IsNullOrEmpty(diskName))
            return null;

        // No modo Series, respeita a série alvo (já filtrado no disco, mas re-valida aqui).
        if (request.Mode == SyncMode.Series && !string.IsNullOrEmpty(request.SeriesKey))
        {
            var target = index.FirstOrDefault(i => i.Series.RatingKey == request.SeriesKey);
            if (target != null && NameMatches(diskName, target.NormalizedTitle))
                return target;
        }

        // Preferir a biblioteca de origem do disco (mapeada via MediaRoot).
        var preferred = index
            .Where(i => !string.IsNullOrEmpty(scan.LibraryKey) && i.Library.Key == scan.LibraryKey)
            .ToList();

        // Correspondência exata (normalizada), prefere a biblioteca de origem do disco.
        var exact = preferred.FirstOrDefault(i => i.NormalizedTitle == diskName)
                   ?? index.FirstOrDefault(i => i.NormalizedTitle == diskName);
        if (exact != null)
            return exact;

        // Correspondência por tokens sobre a biblioteca preferida (ou todas).
        var candidates = (preferred.Count > 0 ? preferred : index.ToList())
            .Where(i => NameMatches(diskName, i.NormalizedTitle))
            .OrderByDescending(i => ScoreTokens(diskName, i.NormalizedTitle))
            .ToList();

        if (candidates.Count == 0)
            return null;

        var best = candidates[0];
        _logger.LogDebug("[FSA] Lookup fuzzy: disco '{Disk}' ↔ Plex '{Plex}' ({Library})",
            scan.SeriesName, best.Series.Title, best.Library.Title);
        return best;
    }

    private static int ScoreTokens(string diskNormalized, string plexNormalized)
    {
        var plexTokens = new HashSet<string>(
            plexNormalized.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        var diskTokens = diskNormalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return diskTokens.Count(t => plexTokens.Contains(t));
    }

    private void EnqueueEpisodeTrace(
        string? jobId,
        string libraryKey, string libraryTitle,
        string seriesKey, string seriesTitle,
        string episodeKey, string episodeTitle,
        int? seasonNumber, int? episodeNumber,
        string status, string? markerDetails = null)
    {
        if (string.IsNullOrEmpty(jobId)) return;

        _logger.LogDebug("[FSA] EnqueueEpisodeTrace: {EpisodeTitle}", episodeTitle);

        // Write timeline entry (fire-and-forget)
        _ = Task.Run(async () =>
        {
            try
            {
                await _traceEntries.AddAsync(jobId, new SyncTraceEntry(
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
            }
            catch { /* non-critical */ }
        });
    }


    /// <summary>
    /// Correspondência por tokens compartilhados: exata, ou ≥2 tokens e ≥50% do menor título.
    /// Fallback: bigram overlap ou substring para lidar com títulos de idiomas diferentes
    /// (ex: diretório em romaji vs título em inglês no Plex).
    /// </summary>
    private static bool NameMatches(string diskNormalized, string plexNormalized)
    {
        if (string.IsNullOrEmpty(diskNormalized) || string.IsNullOrEmpty(plexNormalized))
            return false;

        if (diskNormalized == plexNormalized)
            return true;

        var diskTokens = diskNormalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var plexTokens = plexNormalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (diskTokens.Length == 0 || plexTokens.Length == 0)
            return false;

        var plexSet = new HashSet<string>(plexTokens, StringComparer.Ordinal);
        var shared = diskTokens.Count(t => plexSet.Contains(t));
        var minTokens = Math.Min(diskTokens.Length, plexTokens.Length);
        if (shared >= Math.Max(2, (int)Math.Ceiling(minTokens * 0.5)))
            return true;

        // Fallback: bigram overlap ≥ 15% — captura sobreposição parcial de caracteres
        // que o matching por tokens ignora (ex: "zombie sagashitemasu" vs "i m looking for a zombie").
        var diskBigrams = GetBigrams(diskNormalized);
        var plexBigrams = GetBigrams(plexNormalized);
        var commonBigrams = diskBigrams.Intersect(plexBigrams).Count();
        var maxBigrams = Math.Max(diskBigrams.Count, plexBigrams.Count);
        var bigramOverlap = maxBigrams > 0 ? (double)commonBigrams / maxBigrams : 0;
        if (bigramOverlap >= 0.15)
            return true;

        return false;
    }

    /// <summary>
    /// Extrai bigramas de caracteres (janelas de 2 chars, slide 1).
    /// </summary>
    private static HashSet<string> GetBigrams(string text)
    {
        var bigrams = new HashSet<string>();
        for (var i = 0; i + 1 < text.Length; i++)
            bigrams.Add(text.Substring(i, 2));
        return bigrams;
    }

    /// <summary>
    /// Normaliza títulos para comparação: trim, minúsculo, sem acentos,
    /// separadores colapsados em um espaço único.
    /// </summary>
    private static string NormalizeTitle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        var normalized = value.Trim().ToLowerInvariant();

        var chars = normalized.Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray();
        normalized = new string(chars);

        normalized = Regex.Replace(normalized, @"[^a-z0-9]+", " ").Trim();
        return normalized;
    }

    /// <summary>
    /// Determina se um episódio deve ser processado baseado no modo de sync e EpisodeRatingKey.
    /// Para DeltaEpisode: só processa se o Plex RatingKey bater com o EpisodeRatingKey do request.
    /// Para outros modos: sempre processa.
    /// </summary>
    private bool ShouldProcessEpisode(SyncRequest request, string plexEpisodeRatingKey)
    {
        if (request.Mode != SyncMode.DeltaEpisode || string.IsNullOrEmpty(request.EpisodeRatingKey))
            return true; // Outros modos: processa todos

        // Comparar apenas o ID numérico (ignora prefixos como "/library/metadata/")
        var targetKey = request.EpisodeRatingKey.Split('/').Last();
        var currentKey = plexEpisodeRatingKey.Split('/').Last();
        return string.Equals(targetKey, currentKey, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determina se um episódio deve ser pulado com base no modo de força de scan e marcadores existentes.
    /// Sem campo de instância — parâmetro direto, thread-safe sob concorrência.
    /// </summary>
    private bool ShouldSkipEpisode(ScanForceMode scanForce, bool hasIntro, bool hasCredits)
    {
        return scanForce switch
        {
            // Pula só quem tem AMBOS os marcadores (comportamento padrão / atual)
            ScanForceMode.Default => hasIntro && hasCredits,
            // Nunca pula — força detecção em todos
            ScanForceMode.ForceAll => false,
            // Pula quem tem pelo menos um marcador (só processa sem nenhum)
            ScanForceMode.DeltaOnly => hasIntro || hasCredits,
            // Pula quem tem NENHUM ou AMBOS (só processa parcial: intro XOR credits)
            ScanForceMode.PartialOnly => !(hasIntro ^ hasCredits),
            _ => hasIntro && hasCredits
        };
    }

    /// <summary>
    /// Escaneia o disco para encontrar séries e seus episódios.
    /// Retorna uma lista de ScanEntry para cada série encontrada.
    /// </summary>
    private List<ScanEntry> ScanDisk(
        IReadOnlyList<string> mediaRoots,
        SyncRequest request,
        IReadOnlyList<PlexLibraryDto> libraries,
        PlexSeriesDto? targetSeries)
    {
        var results = new Dictionary<string, ScanEntry>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in mediaRoots)
        {
            if (!System.IO.Directory.Exists(root))
                continue;

            // Buscar todas as pastas de séries (subdiretórios de nível 1)
            var seriesDirs = System.IO.Directory.GetDirectories(root, "*", SearchOption.TopDirectoryOnly)
                .Where(d => !System.IO.Path.GetFileName(d).StartsWith('.'))
                .ToList();

            foreach (var seriesDir in seriesDirs)
            {
                var seriesName = System.IO.Path.GetFileName(seriesDir);
                var normalizedName = NormalizeTitle(seriesName);

                // Buscar a biblioteca Plex do diretório de série (para dedupe por biblioteca)
                var library = _libraryResolver.Resolve(seriesDir);
                var libraryKey = library?.Key ?? "";

                // Filtrar por biblioteca/série se solicitado
                // Nota: se _libraryResolver não resolveu esta pasta para uma biblioteca,
                // ela ainda pode ser filtrada pelo filtro do disco (libraryKey == "").
                // O filtro de LibraryKey deve considerar que libraryKey pode estar vazio.
                if (request.Mode == SyncMode.Library && request.LibraryKey != null)
                {
                    var lib = libraries.FirstOrDefault(l => l.Key == request.LibraryKey);
                    // Se não resolveu biblioteca para esta pasta, filtra apenas se não há biblioteca mapeada
                    if (!string.IsNullOrEmpty(libraryKey))
                    {
                        if (lib != null && !string.Equals(libraryKey, lib.Key, StringComparison.OrdinalIgnoreCase))
                            continue;
                    }
                    else
                    {
                        // Pasta sem biblioteca resolvida → sempre filtra (assume que não é da biblioteca alvo)
                        continue;
                    }
                }

                if (request.Mode == SyncMode.Series && targetSeries != null)
                {
                    // Só a série alvo (modo Series) — título pode divergir levemente do disco
                    if (!NameMatches(normalizedName, NormalizeTitle(targetSeries.Title)))
                        continue;
                }

                // Encontrar arquivos de episódio nesta pasta
                var episodePaths = FindEpisodeFiles(seriesDir, seriesName);

                if (episodePaths.Count > 0)
                {
                    // Deduplicação por (título normalizado, biblioteca) — mesma série em
                    // diferentes bibliotecas permanece como entradas separadas.
                    var key = normalizedName + "|" + libraryKey;
                    if (!results.ContainsKey(key))
                    {
                        results[key] = new ScanEntry(seriesName, normalizedName, libraryKey);
                    }
                    results[key].EpisodePaths.AddRange(episodePaths);
                }
            }

            // Buscar arquivos diretamente no root (sem pasta de série)
            var rootFiles = System.IO.Directory.GetFiles(root, "*", SearchOption.TopDirectoryOnly)
                .Where(f => IsVideoFile(f))
                .ToList();

            foreach (var file in rootFiles)
            {
                var inference = InferFromFileName(System.IO.Path.GetFileName(file));
                if (inference.EpisodeNumber.HasValue)
                {
                    var seriesName = inference.SeriesName ?? System.IO.Path.GetFileNameWithoutExtension(file);
                    var normalizedName = NormalizeTitle(seriesName);
                    var library = _libraryResolver.Resolve(file);
                    var libraryKey = library?.Key ?? "";

                    // Filtro por biblioteca se solicitado (mesma regra das pastas de série)
                    if (request.Mode == SyncMode.Library && request.LibraryKey != null)
                    {
                        var lib = libraries.FirstOrDefault(l => l.Key == request.LibraryKey);
                        if (!string.IsNullOrEmpty(libraryKey))
                        {
                            if (lib != null && !string.Equals(libraryKey, lib.Key, StringComparison.OrdinalIgnoreCase))
                                continue;
                        }
                        else
                        {
                            continue;
                        }
                    }

                    // Filtro por série se solicitado (mesma regra das pastas de série)
                    if (request.Mode == SyncMode.Series && targetSeries != null)
                    {
                        if (!NameMatches(normalizedName, NormalizeTitle(targetSeries.Title)))
                            continue;
                    }

                    var key = normalizedName + "|" + libraryKey;

                    if (!results.ContainsKey(key))
                    {
                        results[key] = new ScanEntry(seriesName, normalizedName, libraryKey);
                    }
                    results[key].EpisodePaths.Add(new DiskEpisode(
                        inference.SeasonNumber ?? 1,
                        inference.EpisodeNumber.Value,
                        System.IO.Path.GetFileName(file),
                        file));
                }
            }
        }

        return results.Values.ToList();
    }

    private List<DiskEpisode> FindEpisodeFiles(string seriesDir, string seriesName)
    {
        var episodes = new List<DiskEpisode>();

        // Buscar arquivos diretamente na pasta da série
        var dirFiles = System.IO.Directory.GetFiles(seriesDir, "*", SearchOption.TopDirectoryOnly)
            .Where(IsVideoFile)
            .ToList();

        foreach (var file in dirFiles)
        {
            var inference = InferFromFileName(System.IO.Path.GetFileName(file));
            if (inference.EpisodeNumber.HasValue)
            {
                var season = inference.SeasonNumber ?? InferSeasonFromFolder(seriesDir, seriesName);
                episodes.Add(new DiskEpisode(
                    season,
                    inference.EpisodeNumber.Value,
                    System.IO.Path.GetFileName(file),
                    file));
            }
        }

        // Buscar arquivos em subpastas (por temporada)
        var subDirs = System.IO.Directory.GetDirectories(seriesDir, "*", SearchOption.TopDirectoryOnly)
            .Where(d => !System.IO.Path.GetFileName(d).StartsWith('.'))
            .ToList();

        foreach (var subDir in subDirs)
        {
            var subFolderFiles = System.IO.Directory.GetFiles(subDir, "*", SearchOption.TopDirectoryOnly)
                .Where(IsVideoFile)
                .ToList();

            var seasonFromSubDir = InferSeasonFromFolder(subDir, seriesName);

            foreach (var file in subFolderFiles)
            {
                var inference = InferFromFileName(System.IO.Path.GetFileName(file));
                if (inference.EpisodeNumber.HasValue)
                {
                    // Arquivo com temporada explícita vence a temporada da pasta
                    var season = inference.SeasonNumber ?? seasonFromSubDir;
                    episodes.Add(new DiskEpisode(
                        season,
                        inference.EpisodeNumber.Value,
                        System.IO.Path.GetFileName(file),
                        file));
                }
            }
        }

        return episodes;
    }

    private static int InferSeasonFromFolder(string dirPath, string seriesName)
    {
        var folderName = System.IO.Path.GetFileName(dirPath);

        // Tentar regex de temporada
        var seasonRegex = new Regex(
            @"(?:s|season|temporada|temp)\s*(\d{1,3})",
            RegexOptions.IgnoreCase);
        var match = seasonRegex.Match(folderName);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var season))
            return season;

        // Se a pasta é apenas um número
        if (int.TryParse(folderName, out var plainSeason))
            return plainSeason;

        return 1; // Fallback para temporada 1
    }

    private static bool IsVideoFile(string path)
    {
        var ext = System.IO.Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        return ext is "mkv" or "mp4" or "avi" or "webm" or "mov" or "ts" or "m2ts";
    }

    private record EpisodeInference(string? SeriesName, int? SeasonNumber, int? EpisodeNumber);

    private EpisodeInference InferFromFileName(string fileName)
    {
        var nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(fileName);

        // 1) Padrão clássico: S01E03 / s1e03 / Season 1 Episode 03 (temporada explícita).
        // Word boundary no token de temporada para não casar "s" dentro de palavras
        // (ex: "Revengers", "Inhumans").
        var episodeRegex = new Regex(
            @"\b(?:s|season|temporada|saison)\b[_\-\s]*(\d{1,3})\s*[_\-\s]*(?:ep|episode|e)?[_\-\s]*(\d{1,3})",
            RegexOptions.IgnoreCase);
        var match = episodeRegex.Match(nameWithoutExt);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var season) &&
            int.TryParse(match.Groups[2].Value, out var episode) &&
            season >= 1 && season <= 50 && episode >= 1 && episode <= 999)
        {
            return new EpisodeInference(null, season, episode);
        }

        // 2) Padrão "Título 2 -03" / "Título 2 -03" / "Título 2 -03.mp4" (temporada + episódio no final)
        var seasonEpRegex = new Regex(
            @"(\d{1,2})\s*[-_.\s]+(\d{1,3})\s*$",
            RegexOptions.IgnoreCase);
        var seasonMatch = seasonEpRegex.Match(nameWithoutExt);
        if (seasonMatch.Success && int.TryParse(seasonMatch.Groups[1].Value, out var season2) &&
            int.TryParse(seasonMatch.Groups[2].Value, out var episode2) &&
            season2 >= 1 && season2 <= 50 && episode2 >= 1 && episode2 <= 999)
        {
            return new EpisodeInference(null, season2, episode2);
        }

        // 3) Padrão "Título -03" / "Título - 03" / "Título -03" (apenas episódio no final)
        var epRegex = new Regex(
            @"[-_.\s]+(\d{1,3})\s*$",
            RegexOptions.IgnoreCase);
        var epMatch = epRegex.Match(nameWithoutExt);
        if (epMatch.Success && int.TryParse(epMatch.Groups[1].Value, out var episode3) &&
            episode3 >= 1 && episode3 <= 999)
        {
            return new EpisodeInference(null, null, episode3);
        }

        return new EpisodeInference(null, null, null);
    }

    private sealed class ScanEntry(string seriesName, string normalizedName, string libraryKey)
    {
        public string SeriesName { get; } = seriesName;
        public string NormalizedName { get; } = normalizedName;
        public string? LibraryKey { get; } = libraryKey;
        public List<DiskEpisode> EpisodePaths { get; } = new();
    }

    private record DiskEpisode(int SeasonNumber, int EpisodeNumber, string FileName, string FilePath);
}
