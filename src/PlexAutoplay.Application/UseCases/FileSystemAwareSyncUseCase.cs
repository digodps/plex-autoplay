using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Sincronização filesystem-first: escaneia arquivos no disco, busca apenas o necessário do Plex,
/// e detecta marcadores apenas para episódios com arquivos locais.
/// </summary>
public sealed class FileSystemAwareSyncUseCase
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
        _logger = logger;
        _libraryResolver = libraryResolver;
    }

    public enum SyncMode
    {
        All,
        Library,
        Series,
        Episode
    }

    public record SyncRequest(SyncMode Mode, string? LibraryKey = null, string? SeriesKey = null, string? EpisodeRatingKey = null);

    public record ScanSummary(
        int SeriesScanned,
        int EpisodesScanned,
        int EpisodesProcessed,
        int EpisodesSkipped,
        int EpisodesErrors,
        int MarkersDetected,
        TimeSpan Duration);

    public async Task<ScanSummary> RunAsync(SyncRequest request, IReadOnlyList<string> mediaRoots, CancellationToken ct = default)
    {
        var overallStopwatch = System.Diagnostics.Stopwatch.StartNew();
        _logger.LogInformation("[FSA] Iniciando filesystem-aware sync (mode={Mode})", request.Mode);

        int seriesScanned = 0, episodesScanned = 0, episodesProcessed = 0, episodesSkipped = 0, episodesErrors = 0, markersDetected = 0;

        // Obter bibliotecas do Plex para resolver MediaRoot → Library
        var librariesResult = await _plexClient.GetLibrariesAsync();
        var showLibraries = librariesResult.Failed ? (IReadOnlyList<PlexLibraryDto>)[] : librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        _libraryResolver.Build(mediaRoots, showLibraries);

        // Escanear disco para encontrar séries e episódios
        var diskScans = ScanDisk(mediaRoots, request, showLibraries);
        seriesScanned = diskScans.Count;

        foreach (var scan in diskScans)
        {
            ct.ThrowIfCancellationRequested();
            _logger.LogInformation("[FSA] Série do disco: {Series} ({Count} episódios)", scan.SeriesName, scan.EpisodePaths.Count);

            // Buscar no Plex
            PlexSeriesDto? plexSeries = null;

            if (request.SeriesKey != null && request.Mode != SyncMode.Episode)
            {
                // Buscar série específica por RatingKey
                var allSeries = new List<PlexSeriesDto>();
                foreach (var lib in showLibraries)
                {
                    var page = await _plexClient.GetSeriesAsync(lib.Key, 0, 100);
                    if (!page.Failed) allSeries.AddRange(page.Items);
                }
                plexSeries = allSeries.FirstOrDefault(s => s.RatingKey == request.SeriesKey);
            }
            else
            {
                // Buscar por título
                foreach (var lib in showLibraries)
                {
                    var page = await _plexClient.GetSeriesAsync(lib.Key, 0, 100, scan.SeriesName);
                    if (!page.Failed && page.Items.Count > 0)
                    {
                        plexSeries = page.Items.FirstOrDefault();
                        break;
                    }
                }
            }

            if (plexSeries == null)
            {
                _logger.LogWarning("[FSA] Série não encontrada no Plex: {Series}", scan.SeriesName);
                continue;
            }

            // Buscar episódios da série
            var episodesResult = await _plexClient.GetSeriesEpisodesAsync(plexSeries.RatingKey);
            if (episodesResult.Failed)
            {
                _logger.LogWarning("[FSA] Falha ao buscar episódios de {Series}: {Error}", plexSeries.Title, episodesResult.ErrorMessage);
                continue;
            }

            var plexEpisodes = episodesResult.Episodes.ToList();

            // Para cada episódio do disco, encontrar correspondência no Plex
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
                    continue;
                }

                episodesScanned++;

                // Resolver biblioteca Plex a partir do caminho do episódio
                var library = _libraryResolver.Resolve(scan.EpisodePaths[0].FilePath);
                var libraryRatingKey = library?.Key ?? "";

                // Persistir biblioteca primeiro (evita FOREIGN KEY constraint na série)
                if (!string.IsNullOrEmpty(libraryRatingKey))
                {
                    var existingLib = await _libraryRepo.GetByRatingKeyAsync(libraryRatingKey);
                    if (existingLib == null)
                    {
                        var plexLib = showLibraries.FirstOrDefault(l => l.Key == libraryRatingKey);
                        if (plexLib != null)
                        {
                            await _libraryRepo.UpsertAsync(new Library
                            {
                                RatingKey = plexLib.Key,
                                Title = plexLib.Title
                            });
                            _logger.LogDebug("[FSA] Biblioteca persistida: {Title} ({Key})", plexLib.Title, plexLib.Key);
                        }
                    }
                }

                // Persistir série primeiro (evita FOREIGN KEY constraint no episódio)
                await _seriesRepo.UpsertAsync(new PlexAutoplay.Domain.Entities.Series
                {
                    RatingKey = plexSeries.RatingKey,
                    LibraryRatingKey = libraryRatingKey,
                    Title = plexSeries.Title,
                    Summary = plexSeries.Summary,
                    Thumb = plexSeries.Thumb,
                    Genre = plexSeries.Genre
                });

                // Persistir metadados do episódio
                await _episodeRepo.UpsertAsync(new PlexAutoplay.Domain.Entities.SeriesEpisode
                {
                    RatingKey = plexEp.RatingKey,
                    SeriesRatingKey = plexSeries.RatingKey,
                    SeasonNumber = plexEp.ParentIndex,
                    EpisodeNumber = plexEp.Index,
                    Title = plexEp.Title,
                    Thumb = plexEp.Thumb ?? "",
                    UpdatedAt = DateTime.UtcNow
                });

                // Skip se já tem marcador
                var hasIntro = await _markerRepo.ExistsAsync(plexEp.RatingKey, "intro");
                var hasCredits = await _markerRepo.ExistsAsync(plexEp.RatingKey, "credits");

                if (hasIntro && hasCredits)
                {
                    episodesSkipped++;
                    _logger.LogDebug("[FSA] SKIP (marcadores existentes): {EpId}", epId);
                    continue;
                }

                if (hasIntro)
                {
                    episodesSkipped++;
                    _logger.LogDebug("[FSA] SKIP (intro existente): {EpId}", epId);
                }

                // Resolver caminho local
                var localPath = _pathResolver.Resolve(mediaRoots, plexEp.FilePath);
                if (string.IsNullOrEmpty(localPath) || !System.IO.File.Exists(localPath))
                {
                    _logger.LogWarning("[FSA] Arquivo não encontrado: {Path}", localPath ?? "null");
                    continue;
                }

                // Detectar marcadores
                try
                {
                    var markers = _markerDetector.Detect(localPath).ToList();

                    foreach (var marker in markers)
                    {
                        if (!await _markerRepo.ExistsAsync(plexEp.RatingKey, marker.Kind))
                        {
                            await _markerRepo.AddAsync(marker with
                            {
                                RatingKey = plexEp.RatingKey,
                                Origin = "detected"
                            });
                            markersDetected++;
                            _logger.LogInformation("[FSA] Marcador {Kind} adicionado: {EpId} | {Start}ms-{End}ms",
                                marker.Kind, epId, marker.StartMs, marker.EndMs);
                        }
                    }

                    episodesProcessed++;
                }
                catch (Exception ex)
                {
                    episodesErrors++;
                    _logger.LogError(ex, "[FSA] Erro ao detectar marcadores: {EpId}", epId);
                }
            }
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
            Duration: overallStopwatch.Elapsed);
    }

    /// <summary>
    /// Escaneia o disco para encontrar séries e seus episódios.
    /// Retorna uma lista de ScanEntry para cada série encontrada.
    /// </summary>
    private List<ScanEntry> ScanDisk(
        IReadOnlyList<string> mediaRoots,
        SyncRequest request,
        IReadOnlyList<PlexLibraryDto> libraries)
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

                // Filtrar por biblioteca/série se solicitado
                if (request.Mode == SyncMode.Library && request.LibraryKey != null)
                {
                    var lib = libraries.FirstOrDefault(l => l.Key == request.LibraryKey);
                    if (lib != null && _libraryResolver.Resolve(seriesDir) != lib)
                        continue;
                }

                if (request.Mode == SyncMode.Series && request.SeriesKey != null &&
                    request.SeriesKey != seriesName && !seriesName.Contains(request.SeriesKey, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Encontrar arquivos de episódio nesta pasta
                var episodePaths = FindEpisodeFiles(seriesDir, seriesName);

                if (episodePaths.Count > 0)
                {
                    if (!results.ContainsKey(seriesName))
                    {
                        results[seriesName] = new ScanEntry(seriesName);
                    }
                    results[seriesName].EpisodePaths.AddRange(episodePaths);
                }
            }

            // Buscar arquivos diretamente no root (sem pasta de série)
            var rootFiles = System.IO.Directory.GetFiles(root, "*", SearchOption.TopDirectoryOnly)
                .Where(f => IsVideoFile(f) && System.IO.Path.GetFileName(f).Contains("S", StringComparison.OrdinalIgnoreCase) ||
                           System.IO.Path.GetFileName(f).Contains("E", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var file in rootFiles)
            {
                var inference = InferFromFileName(System.IO.Path.GetFileName(file));
                if (inference.SeriesName != null)
                {
                    var seriesName = inference.SeriesName!;
                    if (!results.ContainsKey(seriesName))
                    {
                        results[seriesName] = new ScanEntry(seriesName);
                    }
                    results[seriesName].EpisodePaths.Add(new DiskEpisode(
                        inference.SeasonNumber ?? 0,
                        inference.EpisodeNumber ?? 0,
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
            if (inference.SeasonNumber.HasValue && inference.EpisodeNumber.HasValue)
            {
                episodes.Add(new DiskEpisode(
                    inference.SeasonNumber.Value,
                    inference.EpisodeNumber.Value,
                    System.IO.Path.GetFileName(file),
                    file));
            }
            else if (inference.EpisodeNumber.HasValue && !inference.SeasonNumber.HasValue)
            {
                // Tentar identificar temporada da pasta
                var seasonFromFolder = InferSeasonFromFolder(seriesDir, seriesName);
                episodes.Add(new DiskEpisode(
                    seasonFromFolder,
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
                    episodes.Add(new DiskEpisode(
                        seasonFromSubDir,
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
        var seasonRegex = new System.Text.RegularExpressions.Regex(
            @"(?:s|season|temporada|temp)\s*(\d{1,3})",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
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

        // Regex para S01E03
        var episodeRegex = new System.Text.RegularExpressions.Regex(
            @"(?:s|season)[_-]?\s*(\d{1,3})\s*[_.\-]?[e_\-]?\s*(\d{1,3})",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var match = episodeRegex.Match(nameWithoutExt);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var season) &&
            int.TryParse(match.Groups[2].Value, out var episode))
        {
            return new EpisodeInference(null, season, episode);
        }

        // Padrão numérico (01, 01-03)
        var numericRegex = new System.Text.RegularExpressions.Regex(
            @"^(\d{1,3})(?:[_.\- ]+(\d{1,3}))?",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        var numMatch = numericRegex.Match(nameWithoutExt);
        if (numMatch.Success && int.TryParse(numMatch.Groups[1].Value, out var numSeason))
        {
            int? episodeNum = null;
            if (numMatch.Groups.Count > 2 && numMatch.Groups[2].Success &&
                int.TryParse(numMatch.Groups[2].Value, out var numEpisode))
            {
                episodeNum = numEpisode;
            }
            return new EpisodeInference(null, numSeason, episodeNum);
        }

        return new EpisodeInference(null, null, null);
    }

    private sealed class ScanEntry(string seriesName)
    {
        public string SeriesName { get; } = seriesName;
        public List<DiskEpisode> EpisodePaths { get; } = new();
    }

    private record DiskEpisode(int SeasonNumber, int EpisodeNumber, string FileName, string FilePath);
}
