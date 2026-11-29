using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using SeriesEntity = PlexAutoplay.Domain.Entities.Series;
using MovieEntity = PlexAutoplay.Domain.Entities.Movie;
using LibraryEntity = PlexAutoplay.Domain.Entities.Library;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Etapa 1: sincronização do catálogo (bibliotecas, séries e filmes do Plex → banco).
/// </summary>
public sealed class CatalogSyncUseCase
{
    private readonly IPlexApiClient _plexClient;
    private readonly ILibraryRepository _libraryRepository;
    private readonly ISeriesRepository _seriesRepository;
    private readonly IMovieRepository _movieRepository;
    private readonly ILogger<CatalogSyncUseCase> _logger;

    public CatalogSyncUseCase(
        IPlexApiClient plexClient,
        ILibraryRepository libraryRepository,
        ISeriesRepository seriesRepository,
        IMovieRepository movieRepository,
        ILogger<CatalogSyncUseCase> logger)
    {
        _plexClient = plexClient;
        _libraryRepository = libraryRepository;
        _seriesRepository = seriesRepository;
        _movieRepository = movieRepository;
        _logger = logger;
    }

    /// <summary>
    /// Executa upsert de bibliotecas e séries; hard delete do que sumiu no Plex.
    /// </summary>
    /// <returns>Contagens: inserted/updated/removed bibliotecas e séries.</returns>
    public async Task<CatalogSyncResult> RunAsync(CancellationToken ct)
    {
        var overallStopwatch = Stopwatch.StartNew();
        _logger.LogInformation("═══ INÍCIO CATÁLOGO ═══");

        var librariesResult = await _plexClient.GetLibrariesAsync();
        if (librariesResult.Failed)
        {
            _logger.LogWarning("Falha ao buscar bibliotecas do Plex: {ErrorMessage}", librariesResult.ErrorMessage);
            overallStopwatch.Stop();
            _logger.LogInformation("═══ FIM CATÁLOGO (FALHA) - {Duration} ═══", FormatDuration(overallStopwatch.Elapsed));
            return CatalogSyncResult.Fail(librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex");
        }

        var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        var movieLibraries = librariesResult.Libraries.Where(l => l.Type == "movie").ToList();
        _logger.LogInformation("Encontradas {SeriesCount} bibliotecas de séries e {MovieCount} de filmes no Plex", seriesLibraries.Count, movieLibraries.Count);

        var allLibs = seriesLibraries.Concat(movieLibraries).ToList();

        // Bibliotecas
        var plexLibraryKeys = new HashSet<string>(allLibs.Select(l => l.Key));
        var localLibraries = await _libraryRepository.GetAllAsync();
        var localLibraryKeys = new HashSet<string>(localLibraries.Select(l => l.RatingKey));

        int librariesInserted = 0;
        int librariesUpdated = 0;
        int librariesRemoved = 0;

        foreach (var plexLib in allLibs)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();
            var existing = await _libraryRepository.GetByRatingKeyAsync(plexLib.Key);
            if (existing == null)
            {
                await _libraryRepository.UpsertAsync(new LibraryEntity
                {
                    RatingKey = plexLib.Key,
                    Title = plexLib.Title,
                    Type = plexLib.Type,
                    Agent = plexLib.Agent
                });
                librariesInserted++;
                _logger.LogInformation("  [BIBLIOTECA] ✓ INSERIDA: \"{Title}\" (Key: {Key}, Tipo: {Type}, Agent: {Agent}) - {Duration}", 
                    plexLib.Title, plexLib.Key, plexLib.Type, plexLib.Agent, FormatDuration(libStopwatch.Elapsed));
            }
            else
            {
                await _libraryRepository.UpsertAsync(new LibraryEntity
                {
                    RatingKey = plexLib.Key,
                    Title = plexLib.Title,
                    Type = plexLib.Type,
                    Agent = plexLib.Agent
                });
                librariesUpdated++;
                _logger.LogInformation("  [BIBLIOTECA] ↻ ATUALIZADA: \"{Title}\" (Key: {Key}, Tipo: {Type}, Agent: {Agent}) - {Duration}", 
                    plexLib.Title, plexLib.Key, plexLib.Type, plexLib.Agent, FormatDuration(libStopwatch.Elapsed));
            }
        }

        var orphanLibraryKeys = localLibraryKeys.Except(plexLibraryKeys).ToList();
        foreach (var orphanKey in orphanLibraryKeys)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();
            var orphanLib = localLibraries.FirstOrDefault(l => l.RatingKey == orphanKey);
            await _libraryRepository.DeleteAsync(orphanKey);
            librariesRemoved++;
            _logger.LogWarning("  [BIBLIOTECA] ✗ REMOVIDA (órfã): \"{Title}\" (Key: {Key}) - {Duration}", 
                orphanLib?.Title ?? "desconhecido", orphanKey, FormatDuration(libStopwatch.Elapsed));
        }

        // Séries
        int seriesInserted = 0;
        int seriesUpdated = 0;
        int seriesRemoved = 0;

        foreach (var lib in seriesLibraries)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();

            var seriesResult = await _plexClient.GetSeriesAsync(lib.Key, 0, int.MaxValue);
            if (seriesResult.Failed)
            {
                _logger.LogWarning("  [BIBLIOTECA {LibKey}] Falha ao buscar séries: {ErrorMessage}", lib.Key, seriesResult.ErrorMessage);
                continue;
            }

            _logger.LogInformation("  [BIBLIOTECA {LibKey}] \"{LibTitle}\" - {SeriesCount} séries encontradas no Plex - {Duration}", 
                lib.Key, lib.Title, seriesResult.Items.Count, FormatDuration(libStopwatch.Elapsed));

            var plexSeriesKeys = new HashSet<string>(seriesResult.Items.Select(s => s.RatingKey));
            var (localSeries, _) = await _seriesRepository.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
            var localSeriesKeys = new HashSet<string>(localSeries.Select(s => s.RatingKey));

            foreach (var plexSeries in seriesResult.Items)
            {
                ct.ThrowIfCancellationRequested();
                var seriesStopwatch = Stopwatch.StartNew();
                var existing = await _seriesRepository.GetByRatingKeyAsync(plexSeries.RatingKey);
                if (existing == null)
                {
                    await _seriesRepository.UpsertAsync(new SeriesEntity
                    {
                        RatingKey = plexSeries.RatingKey,
                        LibraryRatingKey = lib.Key,
                        Title = plexSeries.Title,
                        Summary = plexSeries.Summary,
                        Thumb = plexSeries.Thumb,
                        Genre = plexSeries.Genre
                    });
                    seriesInserted++;
                    _logger.LogInformation("    [SÉRIE] ✓ INSERIDA: \"{Title}\" (Key: {Key}, Biblioteca: {LibTitle}, Gênero: {Genre}) - {Duration}", 
                        plexSeries.Title, plexSeries.RatingKey, lib.Title, plexSeries.Genre ?? "N/A", FormatDuration(seriesStopwatch.Elapsed));
                }
                else if (existing.Title != plexSeries.Title || existing.Summary != plexSeries.Summary || existing.Thumb != plexSeries.Thumb || existing.Genre != plexSeries.Genre)
                {
                    await _seriesRepository.UpsertAsync(new SeriesEntity
                    {
                        RatingKey = plexSeries.RatingKey,
                        LibraryRatingKey = lib.Key,
                        Title = plexSeries.Title,
                        Summary = plexSeries.Summary,
                        Thumb = plexSeries.Thumb,
                        Genre = plexSeries.Genre
                    });
                    seriesUpdated++;
                    _logger.LogInformation("    [SÉRIE] ↻ ATUALIZADA: \"{Title}\" (Key: {Key}, Biblioteca: {LibTitle}, Gênero: {Genre}) - {Duration}", 
                        plexSeries.Title, plexSeries.RatingKey, lib.Title, plexSeries.Genre ?? "N/A", FormatDuration(seriesStopwatch.Elapsed));
                }
                else
                {
                    _logger.LogDebug("    [SÉRIE] = INALTERADA: \"{Title}\" (Key: {Key}) - {Duration}", 
                        plexSeries.Title, plexSeries.RatingKey, FormatDuration(seriesStopwatch.Elapsed));
                }
            }

            var orphanSeriesKeys = localSeriesKeys.Except(plexSeriesKeys).ToList();
            foreach (var orphanKey in orphanSeriesKeys)
            {
                ct.ThrowIfCancellationRequested();
                var seriesStopwatch = Stopwatch.StartNew();
                var orphanSeriesEntity = localSeries.FirstOrDefault(s => s.RatingKey == orphanKey);
                await _seriesRepository.DeleteAsync(orphanKey);
                seriesRemoved++;
                _logger.LogWarning("    [SÉRIE] ✗ REMOVIDA (órfã): \"{Title}\" (Key: {Key}) - {Duration}", 
                    orphanSeriesEntity?.Title ?? "desconhecido", orphanKey, FormatDuration(seriesStopwatch.Elapsed));
            }

            _logger.LogInformation("  [BIBLIOTECA {LibKey}] Concluída - {Duration}", lib.Key, FormatDuration(libStopwatch.Elapsed));
        }

        // Filmes
        int moviesInserted = 0;
        int moviesUpdated = 0;
        int moviesRemoved = 0;

        foreach (var lib in movieLibraries)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();

            var moviesResult = await _plexClient.GetMoviesAsync(lib.Key, 0, int.MaxValue);
            _logger.LogInformation("  [BIBLIOTECA {LibKey}] \"{LibTitle}\" - {MovieCount} filmes encontrados no Plex - {Duration}", 
                lib.Key, lib.Title, moviesResult.Items.Count, FormatDuration(libStopwatch.Elapsed));

            var plexMovieKeys = new HashSet<string>(moviesResult.Items.Select(m => m.RatingKey));
            var (localMovies, _) = await _movieRepository.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
            var localMovieKeys = new HashSet<string>(localMovies.Select(m => m.RatingKey));

            foreach (var plexMovie in moviesResult.Items)
            {
                ct.ThrowIfCancellationRequested();
                var movieStopwatch = Stopwatch.StartNew();
                var existing = await _movieRepository.GetByRatingKeyAsync(plexMovie.RatingKey);
                if (existing == null)
                {
                    await _movieRepository.UpsertAsync(new MovieEntity
                    {
                        RatingKey = plexMovie.RatingKey,
                        LibraryRatingKey = lib.Key,
                        Title = plexMovie.Title,
                        Summary = plexMovie.Summary,
                        Thumb = plexMovie.Thumb,
                        DurationSeconds = plexMovie.DurationSeconds,
                        Genre = plexMovie.Genre,
                        UpdatedAt = DateTime.UtcNow
                    });
                    moviesInserted++;
                    _logger.LogInformation("    [FILME] ✓ INSERIDO: \"{Title}\" (Key: {Key}, Duração: {Duration}s, Gênero: {Genre}) - {Duration}", 
                        plexMovie.Title, plexMovie.RatingKey, plexMovie.DurationSeconds, plexMovie.Genre ?? "N/A", FormatDuration(movieStopwatch.Elapsed));
                }
                else
                {
                    await _movieRepository.UpsertAsync(new MovieEntity
                    {
                        RatingKey = plexMovie.RatingKey,
                        LibraryRatingKey = lib.Key,
                        Title = plexMovie.Title,
                        Summary = plexMovie.Summary,
                        Thumb = plexMovie.Thumb,
                        DurationSeconds = plexMovie.DurationSeconds,
                        Genre = plexMovie.Genre,
                        UpdatedAt = DateTime.UtcNow
                    });
                    moviesUpdated++;
                    _logger.LogInformation("    [FILME] ↻ ATUALIZADO: \"{Title}\" (Key: {Key}, Duração: {Duration}s, Gênero: {Genre}) - {Duration}", 
                        plexMovie.Title, plexMovie.RatingKey, plexMovie.DurationSeconds, plexMovie.Genre ?? "N/A", FormatDuration(movieStopwatch.Elapsed));
                }
            }

            var orphanMovieKeys = localMovieKeys.Except(plexMovieKeys).ToList();
            foreach (var orphanKey in orphanMovieKeys)
            {
                ct.ThrowIfCancellationRequested();
                var movieStopwatch = Stopwatch.StartNew();
                var orphanMovie = localMovies.FirstOrDefault(m => m.RatingKey == orphanKey);
                await _movieRepository.DeleteAsync(orphanKey);
                moviesRemoved++;
                _logger.LogWarning("    [FILME] ✗ REMOVIDO (órfão): \"{Title}\" (Key: {Key}) - {Duration}", 
                    orphanMovie?.Title ?? "desconhecido", orphanKey, FormatDuration(movieStopwatch.Elapsed));
            }

            _logger.LogInformation("  [BIBLIOTECA {LibKey}] Concluída - {Duration}", lib.Key, FormatDuration(libStopwatch.Elapsed));
        }

        overallStopwatch.Stop();
        _logger.LogInformation(
            "Sincronização de catálogo concluída: bibliotecas {Ins} inseridas, {Upd} atualizadas, {Rem} removidas; séries {SIns} inseridas, {SUpd} atualizadas, {SRem} removidas; filmes {MIns} inseridos, {MUpd} atualizados, {MRem} removidos - Duração total: {TotalDuration}",
            librariesInserted, librariesUpdated, librariesRemoved,
            seriesInserted, seriesUpdated, seriesRemoved,
            moviesInserted, moviesUpdated, moviesRemoved, FormatDuration(overallStopwatch.Elapsed));
        _logger.LogInformation("═══ FIM CATÁLOGO - {Duration} ═══", FormatDuration(overallStopwatch.Elapsed));

        return CatalogSyncResult.Ok(
            librariesInserted, librariesUpdated, librariesRemoved,
            seriesInserted, seriesUpdated, seriesRemoved,
            moviesInserted, moviesUpdated, moviesRemoved);
    }

    private static string FormatDuration(TimeSpan ts)
    {
        if (ts.TotalSeconds < 1)
            return $"{ts.TotalMilliseconds:F0}ms";
        if (ts.TotalMinutes < 1)
            return $"{ts.TotalSeconds:F1}s";
        if (ts.TotalHours < 1)
            return $"{ts.TotalMinutes:F1}min";
        return $"{ts.TotalHours:F1}h";
    }
}

/// <summary>Resultado da etapa 1 (catálogo).</summary>
public sealed record CatalogSyncResult(
    bool Success,
    int LibrariesInserted,
    int LibrariesUpdated,
    int LibrariesRemoved,
    int SeriesInserted,
    int SeriesUpdated,
    int SeriesRemoved,
    int MoviesInserted,
    int MoviesUpdated,
    int MoviesRemoved,
    string? ErrorMessage)
{
    public static CatalogSyncResult Ok(int li, int lu, int lr, int si, int su, int sr, int mi, int mu, int mr) =>
        new(true, li, lu, lr, si, su, sr, mi, mu, mr, null);

    public static CatalogSyncResult Fail(string error) =>
        new(false, 0, 0, 0, 0, 0, 0, 0, 0, 0, error);
}