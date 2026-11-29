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
        var librariesResult = await _plexClient.GetLibrariesAsync();
        if (librariesResult.Failed)
        {
            _logger.LogWarning("Falha ao buscar bibliotecas do Plex: {ErrorMessage}", librariesResult.ErrorMessage);
            return CatalogSyncResult.Fail(librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex");
        }

                var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        var movieLibraries = librariesResult.Libraries.Where(l => l.Type == "movie").ToList();
        _logger.LogInformation("Encontradas {Count} bibliotecas de séries e {MovieCount} de filmes no Plex", seriesLibraries.Count, movieLibraries.Count);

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
            }
        }

        var orphanLibraries = localLibraryKeys.Except(plexLibraryKeys).ToList();
        foreach (var orphanKey in orphanLibraries)
        {
            ct.ThrowIfCancellationRequested();
            await _libraryRepository.DeleteAsync(orphanKey);
            librariesRemoved++;
        }

        // Séries
        int seriesInserted = 0;
        int seriesUpdated = 0;
        int seriesRemoved = 0;

        foreach (var lib in seriesLibraries)
        {
            ct.ThrowIfCancellationRequested();

            var seriesResult = await _plexClient.GetSeriesAsync(lib.Key, 0, int.MaxValue);
            if (seriesResult.Failed)
            {
                _logger.LogWarning("Falha ao buscar séries para a biblioteca {LibKey}", lib.Key);
                continue;
            }

            var plexSeriesKeys = new HashSet<string>(seriesResult.Items.Select(s => s.RatingKey));
            var (localSeries, _) = await _seriesRepository.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
            var localSeriesKeys = new HashSet<string>(localSeries.Select(s => s.RatingKey));

            foreach (var plexSeries in seriesResult.Items)
            {
                ct.ThrowIfCancellationRequested();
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
                }
            }

            var orphanSeries = localSeriesKeys.Except(plexSeriesKeys).ToList();
            foreach (var orphanKey in orphanSeries)
            {
                ct.ThrowIfCancellationRequested();
                await _seriesRepository.DeleteAsync(orphanKey);
                seriesRemoved++;
            }
        }

        // Filmes
        int moviesInserted = 0;
        int moviesUpdated = 0;
        int moviesRemoved = 0;

        foreach (var lib in movieLibraries)
        {
            ct.ThrowIfCancellationRequested();

            var moviesResult = await _plexClient.GetMoviesAsync(lib.Key, 0, int.MaxValue);
            var plexMovieKeys = new HashSet<string>(moviesResult.Items.Select(m => m.RatingKey));
            var (localMovies, _) = await _movieRepository.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
            var localMovieKeys = new HashSet<string>(localMovies.Select(m => m.RatingKey));

            foreach (var plexMovie in moviesResult.Items)
            {
                ct.ThrowIfCancellationRequested();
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
                }
            }

            var orphanMovies = localMovieKeys.Except(plexMovieKeys).ToList();
            foreach (var orphanKey in orphanMovies)
            {
                ct.ThrowIfCancellationRequested();
                await _movieRepository.DeleteAsync(orphanKey);
                moviesRemoved++;
            }
        }

        _logger.LogInformation(
            "Sincronização de catálogo concluída: bibliotecas {Ins} inseridas, {Upd} atualizadas, {Rem} removidas; séries {SIns} inseridas, {SUpd} atualizadas, {SRem} removidas; filmes {MIns} inseridos, {MUpd} atualizados, {MRem} removidos",
            librariesInserted, librariesUpdated, librariesRemoved,
            seriesInserted, seriesUpdated, seriesRemoved,
            moviesInserted, moviesUpdated, moviesRemoved);

        return CatalogSyncResult.Ok(
            librariesInserted, librariesUpdated, librariesRemoved,
            seriesInserted, seriesUpdated, seriesRemoved);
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
    string? ErrorMessage)
{
    public static CatalogSyncResult Ok(int li, int lu, int lr, int si, int su, int sr) =>
        new(true, li, lu, lr, si, su, sr, null);

    public static CatalogSyncResult Fail(string error) =>
        new(false, 0, 0, 0, 0, 0, 0, error);
}