using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Sincronização síncrona simplificada com granularidade flexível:
/// - All: todas bibliotecas TV → séries → episódios → marcadores
/// - Library: uma biblioteca específica
/// - Series: uma série específica
/// - Episode: um episódio específico
/// 
/// Substitui todos os endpoints de sync espalhados (markers/sync, reprocess/series, reprocess/episode, reprocess-library).
/// Executa tudo em uma única request HTTP, sequencialmente, sem jobs em background.
/// Loga sucesso/falha de marcadores por episódio.
/// </summary>
public sealed class SimpleSyncUseCase
{
    private readonly IPlexApiClient _plexClient;
    private readonly ISeriesEpisodeRepository _episodeRepository;
    private readonly IMarkerRepository _markerRepository;
    private readonly IMarkerDetector _markerDetector;
    private readonly IPathResolver _pathResolver;
    private readonly IAppSettingsStore _settingsStore;
    private readonly ILogger<SimpleSyncUseCase> _logger;

    public SimpleSyncUseCase(
        IPlexApiClient plexClient,
        ISeriesEpisodeRepository episodeRepository,
        IMarkerRepository markerRepository,
        IMarkerDetector markerDetector,
        IPathResolver pathResolver,
        IAppSettingsStore settingsStore,
        ILogger<SimpleSyncUseCase> logger)
    {
        _plexClient = plexClient;
        _episodeRepository = episodeRepository;
        _markerRepository = markerRepository;
        _markerDetector = markerDetector;
        _pathResolver = pathResolver;
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public enum SyncMode
    {
        All,
        Library,
        Series,
        Episode
    }

    public record SyncRequest(
        SyncMode Mode,
        string? LibraryKey = null,
        string? SeriesKey = null,
        string? EpisodeRatingKey = null);

    public record EpisodeSyncResult(
        string RatingKey,
        string EpisodeTitle,
        bool Success,
        int MarkersFound,
        int MarkersAdded,
        int MarkersSkipped,
        string? ErrorMessage);

    public record SyncSummary(
        int LibrariesScanned,
        int TotalEpisodes,
        int EpisodesSucceeded,
        int EpisodesFailed,
        int TotalMarkersFound,
        int TotalMarkersAdded,
        int TotalMarkersSkipped,
        List<EpisodeSyncResult> EpisodeResults,
        TimeSpan Duration);

    public async Task<SyncSummary> RunAsync(SyncRequest request, CancellationToken ct = default)
    {
        var overallStopwatch = Stopwatch.StartNew();
        var episodeResults = new List<EpisodeSyncResult>();
        int librariesScanned = 0;
        int totalEpisodes = 0;
        int episodesSucceeded = 0;
        int episodesFailed = 0;
        int totalMarkersFound = 0;
        int totalMarkersAdded = 0;
        int totalMarkersSkipped = 0;

        var settings = await _settingsStore.GetAsync();

        IEnumerable<PlexLibraryDto> librariesToProcess;

        // Resolve quais bibliotecas processar baseado no modo
        switch (request.Mode)
        {
            case SyncMode.All:
            case SyncMode.Library:
                var librariesResult = await _plexClient.GetLibrariesAsync();
                if (librariesResult.Failed)
                    throw new InvalidOperationException($"Falha ao buscar bibliotecas: {librariesResult.ErrorMessage}");

                librariesToProcess = librariesResult.Libraries.Where(l => l.Type == "show");
                if (request.Mode == SyncMode.Library && !string.IsNullOrEmpty(request.LibraryKey))
                    librariesToProcess = librariesToProcess.Where(l => l.Key == request.LibraryKey);
                break;

            case SyncMode.Series:
            case SyncMode.Episode:
                if (string.IsNullOrEmpty(request.SeriesKey))
                    throw new ArgumentException("SeriesKey é obrigatório para modo Series/Episode");

                // Buscar a biblioteca que contém a série (via episodes endpoint)
                var episodesResult = await _plexClient.GetSeriesEpisodesAsync(request.SeriesKey);
                if (episodesResult.Failed)
                    throw new InvalidOperationException($"Falha ao buscar episódios da série: {episodesResult.ErrorMessage}");

                // Criar uma biblioteca "virtual" só para essa série
                librariesToProcess = new[] 
                { 
                    new PlexLibraryDto("series-only", "Série Única", "show", "manual") 
                };
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(request.Mode), request.Mode, "Modo de sincronização inválido");
        }

        librariesScanned = librariesToProcess.Count();
        _logger.LogInformation("Iniciando sync síncrono [{Mode}]: {Count} biblioteca(s)", request.Mode, librariesScanned);

        foreach (var lib in librariesToProcess)
        {
            ct.ThrowIfCancellationRequested();

            IEnumerable<PlexSeriesDto> seriesToProcess;

            if (request.Mode == SyncMode.Series || request.Mode == SyncMode.Episode)
            {
                // Buscar a série específica
                var allSeries = new List<PlexSeriesDto>();
                int containerStart = 0;
                const int containerSize = 100;

                while (true)
                {
                    var seriesPage = await _plexClient.GetSeriesAsync(lib.Key, containerStart, containerSize);
                    if (seriesPage.Failed || seriesPage.Items.Count == 0)
                        break;

                    allSeries.AddRange(seriesPage.Items);
                    if (seriesPage.Items.Count < containerSize)
                        break;
                    containerStart += containerSize;
                }

                seriesToProcess = allSeries.Where(s => s.RatingKey == request.SeriesKey);
                if (!seriesToProcess.Any())
                    throw new InvalidOperationException($"Série {request.SeriesKey} não encontrada na biblioteca {lib.Key}");
            }
            else
            {
                // Buscar todas as séries da biblioteca
                var allSeries = new List<PlexSeriesDto>();
                int containerStart = 0;
                const int containerSize = 100;

                while (true)
                {
                    var seriesPage = await _plexClient.GetSeriesAsync(lib.Key, containerStart, containerSize);
                    if (seriesPage.Failed || seriesPage.Items.Count == 0)
                        break;

                    allSeries.AddRange(seriesPage.Items);
                    if (seriesPage.Items.Count < containerSize)
                        break;
                    containerStart += containerSize;
                }

                seriesToProcess = allSeries;
            }

            _logger.LogInformation("Biblioteca {LibKey} ({LibTitle}): {Count} série(s) para processar", lib.Key, lib.Title, seriesToProcess.Count());

            foreach (var series in seriesToProcess)
            {
                ct.ThrowIfCancellationRequested();

                var episodes = await GetEpisodesForSeries(series.RatingKey, request);
                totalEpisodes += episodes.Count;

                _logger.LogInformation("Série {SeriesTitle} ({SeriesKey}): {Count} episódio(s)", series.Title, series.RatingKey, episodes.Count);

                // Persistir episódios localmente
                foreach (var ep in episodes)
                {
                    await _episodeRepository.UpsertAsync(new SeriesEpisode
                    {
                        RatingKey = ep.RatingKey,
                        SeriesRatingKey = series.RatingKey,
                        SeasonNumber = ep.ParentIndex,
                        EpisodeNumber = ep.Index,
                        Title = ep.Title,
                        Summary = "",
                        Thumb = ep.Thumb ?? "",
                        DurationSeconds = 0,
                        Watched = false,
                        WatchProgress = 0,
                        AddedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                // Processar marcadores por episódio
                foreach (var ep in episodes)
                {
                    ct.ThrowIfCancellationRequested();

                    var epStopwatch = Stopwatch.StartNew();
                    var epResult = await SyncEpisodeMarkersAsync(ep, series.RatingKey, settings.MediaRoots);
                    epStopwatch.Stop();

                    episodeResults.Add(epResult);

                    if (epResult.Success)
                    {
                        episodesSucceeded++;
                        totalMarkersFound += epResult.MarkersFound;
                        totalMarkersAdded += epResult.MarkersAdded;
                        totalMarkersSkipped += epResult.MarkersSkipped;
                        _logger.LogInformation("[OK] EP {RatingKey} {Title}: {Found} marcadores, {Added} novos, {Skipped} existentes ({Duration}ms)",
                            ep.RatingKey, ep.Title, epResult.MarkersFound, epResult.MarkersAdded, epResult.MarkersSkipped, epStopwatch.ElapsedMilliseconds);
                    }
                    else
                    {
                        episodesFailed++;
                        _logger.LogWarning("[FALHA] EP {RatingKey} {Title}: {Error} ({Duration}ms)",
                            ep.RatingKey, ep.Title, epResult.ErrorMessage, epStopwatch.ElapsedMilliseconds);
                    }
                }
            }
        }

        overallStopwatch.Stop();

        return new SyncSummary(
            LibrariesScanned: librariesScanned,
            TotalEpisodes: totalEpisodes,
            EpisodesSucceeded: episodesSucceeded,
            EpisodesFailed: episodesFailed,
            TotalMarkersFound: totalMarkersFound,
            TotalMarkersAdded: totalMarkersAdded,
            TotalMarkersSkipped: totalMarkersSkipped,
            EpisodeResults: episodeResults,
            Duration: overallStopwatch.Elapsed);
    }

    private async Task<List<PlexEpisodeDto>> GetEpisodesForSeries(string seriesKey, SyncRequest request)
    {
        if (request.Mode == SyncMode.Episode && !string.IsNullOrEmpty(request.EpisodeRatingKey))
        {
            var episodesResult = await _plexClient.GetSeriesEpisodesAsync(seriesKey);
            if (episodesResult.Failed)
                throw new InvalidOperationException($"Falha ao buscar episódios: {episodesResult.ErrorMessage}");

            var episode = episodesResult.Episodes.FirstOrDefault(e => e.RatingKey == request.EpisodeRatingKey);
            return episode != null ? new List<PlexEpisodeDto> { episode } : new List<PlexEpisodeDto>();
        }

        var allEpisodesResult = await _plexClient.GetSeriesEpisodesAsync(seriesKey);
        if (allEpisodesResult.Failed)
            throw new InvalidOperationException($"Falha ao buscar episódios da série: {allEpisodesResult.ErrorMessage}");

        return allEpisodesResult.Episodes.ToList();
    }

    private async Task<EpisodeSyncResult> SyncEpisodeMarkersAsync(
        PlexEpisodeDto episode,
        string seriesRatingKey,
        IReadOnlyList<string> mediaRoots)
    {
        // Limpar marcadores antigos do episódio
        await _markerRepository.DeleteAsync(episode.RatingKey, "intro");
        await _markerRepository.DeleteAsync(episode.RatingKey, "credits");

        // Resolver caminho local do arquivo
        var localPath = _pathResolver.Resolve(mediaRoots, episode.FilePath);
        if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
        {
            return new EpisodeSyncResult(
                episode.RatingKey,
                episode.Title,
                false,
                0, 0, 0,
                $"Arquivo não encontrado: {episode.FilePath} -> {localPath ?? "null"}");
        }

        // Detectar marcadores via ffprobe
        var markers = _markerDetector.Detect(localPath).ToList();
        int markersFound = markers.Count;
        int markersAdded = 0;
        int markersSkipped = 0;

        if (markersFound == 0)
        {
            return new EpisodeSyncResult(
                episode.RatingKey,
                episode.Title,
                true,
                0, 0, 0,
                null);
        }

        foreach (var marker in markers)
        {
            var exists = await _markerRepository.ExistsAsync(episode.RatingKey, marker.Kind);
            if (!exists)
            {
                await _markerRepository.AddAsync(marker with
                {
                    RatingKey = episode.RatingKey,
                    Origin = "detected"
                });
                markersAdded++;
            }
            else
            {
                markersSkipped++;
            }
        }

        return new EpisodeSyncResult(
            episode.RatingKey,
            episode.Title,
            true,
            markersFound,
            markersAdded,
            markersSkipped,
            null);
    }
}