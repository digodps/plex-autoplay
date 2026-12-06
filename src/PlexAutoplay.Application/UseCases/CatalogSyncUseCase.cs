using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;
using SeriesEntity = PlexAutoplay.Domain.Entities.Series;
using MovieEntity = PlexAutoplay.Domain.Entities.Movie;
using LibraryEntity = PlexAutoplay.Domain.Entities.Library;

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
    private readonly IBulkInsertService _bulkInsert;
    private readonly ILogger<CatalogSyncUseCase> _logger;

    public CatalogSyncUseCase(
        IPlexApiClient plexClient,
        ILibraryRepository libraryRepository,
        ISeriesRepository seriesRepository,
        IMovieRepository movieRepository,
        IBulkInsertService bulkInsert,
        ILogger<CatalogSyncUseCase> logger)
    {
        _plexClient = plexClient;
        _libraryRepository = libraryRepository;
        _seriesRepository = seriesRepository;
        _movieRepository = movieRepository;
        _bulkInsert = bulkInsert;
        _logger = logger;
    }

    /// <summary>
    /// Executa upsert em batch de bibliotecas e séries; hard delete do que sumiu no Plex.
    /// </summary>
    /// <returns>Contagens: inserted/updated/removed bibliotecas e séries.</returns>
    public async Task<CatalogSyncResult> RunAsync(CancellationToken ct, string? jobId = null, IScanJobLogStore? scanJobLogs = null)
    {
        var overallStopwatch = Stopwatch.StartNew();
        Log("info", "═══ INÍCIO CATÁLOGO ═══", jobId, scanJobLogs);

        var librariesResult = await _plexClient.GetLibrariesAsync();
        if (librariesResult.Failed)
        {
            Log("warning", $"Falha ao buscar bibliotecas do Plex: {librariesResult.ErrorMessage}", jobId, scanJobLogs);
            overallStopwatch.Stop();
            Log("info", $"═══ FIM CATÁLOGO (FALHA) - {FormatDuration(overallStopwatch.Elapsed)} ═══", jobId, scanJobLogs);
            return CatalogSyncResult.Fail(librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex");
        }

        var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        var movieLibraries = librariesResult.Libraries.Where(l => l.Type == "movie").ToList();
        Log("info", $"Encontradas {seriesLibraries.Count} bibliotecas de séries e {movieLibraries.Count} de filmes no Plex", jobId, scanJobLogs);

        var allLibs = seriesLibraries.Concat(movieLibraries).ToList();

        // ── Bibliotecas ──────────────────────────────────────────────────
        var plexLibraryKeys = new HashSet<string>(allLibs.Select(l => l.Key));
        var localLibraries = await _libraryRepository.GetAllAsync();
        var localLibraryKeys = new HashSet<string>(localLibraries.Select(l => l.RatingKey));

        // Coleta em memória (sem DB write individual)
        var librariesToUpsert = new List<LibraryEntity>();

        foreach (var plexLib in allLibs)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();
            librariesToUpsert.Add(new LibraryEntity
            {
                RatingKey = plexLib.Key,
                Title = plexLib.Title,
                Type = plexLib.Type,
                Agent = plexLib.Agent
            });
            Log("info", $"[BIBLIOTECA] Coletada: \"{plexLib.Title}\" (Key: {plexLib.Key}, Tipo: {plexLib.Type}, Agent: {plexLib.Agent}) - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
        }

        // Persiste em uma única transação
        if (librariesToUpsert.Count > 0)
            await _bulkInsert.BulkUpsertLibrariesAsync(librariesToUpsert);

        // Deleta órfãos
        var orphanLibraryKeys = localLibraryKeys.Except(plexLibraryKeys).ToList();
        int librariesRemoved = 0;
        foreach (var orphanKey in orphanLibraryKeys)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();
            var orphanLib = localLibraries.FirstOrDefault(l => l.RatingKey == orphanKey);
            await _libraryRepository.DeleteAsync(orphanKey);
            librariesRemoved++;
            Log("warning", $"[BIBLIOTECA] ✗ REMOVIDA (órfã): \"{orphanLib?.Title ?? "desconhecido"}\" (Key: {orphanKey}) - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
        }

        int librariesInserted = librariesToUpsert.Count - localLibraryKeys.Count;
        int librariesUpdated = Math.Max(0, localLibraryKeys.Count - librariesToUpsert.Count + librariesInserted);

        Log("info", $"[BIBLIOTECA] Bulk upsert: {librariesToUpsert.Count} coletadas, {librariesInserted} inseridas, {librariesUpdated} atualizadas, {librariesRemoved} removidas", jobId, scanJobLogs);

        // ── Séries ───────────────────────────────────────────────────────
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
                Log("warning", $"[BIBLIOTECA {lib.Key}] Falha ao buscar séries: {seriesResult.ErrorMessage}", jobId, scanJobLogs);
                continue;
            }

            Log("info", $"[BIBLIOTECA {lib.Key}] \"{lib.Title}\" - {seriesResult.Items.Count} séries encontradas no Plex - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);

            var plexSeriesKeys = new HashSet<string>(seriesResult.Items.Select(s => s.RatingKey));
            var (localSeries, _) = await _seriesRepository.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
            var localSeriesKeys = new HashSet<string>(localSeries.Select(s => s.RatingKey));

            // Coleta em memória
            var seriesToUpsert = new List<SeriesEntity>();
            foreach (var plexSeries in seriesResult.Items)
            {
                ct.ThrowIfCancellationRequested();
                var seriesStopwatch = Stopwatch.StartNew();
                seriesToUpsert.Add(new SeriesEntity
                {
                    RatingKey = plexSeries.RatingKey,
                    LibraryRatingKey = lib.Key,
                    Title = plexSeries.Title,
                    Summary = plexSeries.Summary,
                    Thumb = plexSeries.Thumb,
                    Genre = plexSeries.Genre
                });
                Log("info", $"[SÉRIE] Coletada: \"{plexSeries.Title}\" (Key: {plexSeries.RatingKey}, Biblioteca: {lib.Title}, Gênero: {plexSeries.Genre ?? "N/A"}) - {FormatDuration(seriesStopwatch.Elapsed)}", jobId, scanJobLogs);
            }

            // Persiste em uma única transação
            if (seriesToUpsert.Count > 0)
                await _bulkInsert.BulkUpsertSeriesAsync(seriesToUpsert);

            // Deleta órfãos
            var orphanSeriesKeys = localSeriesKeys.Except(plexSeriesKeys).ToList();
            foreach (var orphanKey in orphanSeriesKeys)
            {
                ct.ThrowIfCancellationRequested();
                var seriesStopwatch = Stopwatch.StartNew();
                var orphanSeriesEntity = localSeries.FirstOrDefault(s => s.RatingKey == orphanKey);
                await _seriesRepository.DeleteAsync(orphanKey);
                seriesRemoved++;
                Log("warning", $"[SÉRIE] ✗ REMOVIDA (órfã): \"{orphanSeriesEntity?.Title ?? "desconhecido"}\" (Key: {orphanKey}) - {FormatDuration(seriesStopwatch.Elapsed)}", jobId, scanJobLogs);
            }

            Log("info", $"[BIBLIOTECA {lib.Key}] Concluída - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
        }

        // ── Filmes ───────────────────────────────────────────────────────
        int moviesInserted = 0;
        int moviesUpdated = 0;
        int moviesRemoved = 0;

        foreach (var lib in movieLibraries)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();

            var moviesResult = await _plexClient.GetMoviesAsync(lib.Key, 0, int.MaxValue);
            Log("info", $"[BIBLIOTECA {lib.Key}] \"{lib.Title}\" - {moviesResult.Items.Count} filmes encontrados no Plex - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);

            var plexMovieKeys = new HashSet<string>(moviesResult.Items.Select(m => m.RatingKey));
            var (localMovies, _) = await _movieRepository.GetByLibraryAsync(lib.Key, 0, int.MaxValue, null);
            var localMovieKeys = new HashSet<string>(localMovies.Select(m => m.RatingKey));

            // Coleta em memória
            var moviesToUpsert = new List<MovieEntity>();
            foreach (var plexMovie in moviesResult.Items)
            {
                ct.ThrowIfCancellationRequested();
                var movieStopwatch = Stopwatch.StartNew();
                moviesToUpsert.Add(new MovieEntity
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
                Log("info", $"[FILME] Coletado: \"{plexMovie.Title}\" (Key: {plexMovie.RatingKey}, Duração: {plexMovie.DurationSeconds}s, Gênero: {plexMovie.Genre ?? "N/A"}) - {FormatDuration(movieStopwatch.Elapsed)}", jobId, scanJobLogs);
            }

            // Persiste em uma única transação
            if (moviesToUpsert.Count > 0)
                await _bulkInsert.BulkUpsertMoviesAsync(moviesToUpsert);

            // Deleta órfãos
            var orphanMovieKeys = localMovieKeys.Except(plexMovieKeys).ToList();
            foreach (var orphanKey in orphanMovieKeys)
            {
                ct.ThrowIfCancellationRequested();
                var movieStopwatch = Stopwatch.StartNew();
                var orphanMovie = localMovies.FirstOrDefault(m => m.RatingKey == orphanKey);
                await _movieRepository.DeleteAsync(orphanKey);
                moviesRemoved++;
                Log("warning", $"[FILME] ✗ REMOVIDO (órfão): \"{orphanMovie?.Title ?? "desconhecido"}\" (Key: {orphanKey}) - {FormatDuration(movieStopwatch.Elapsed)}", jobId, scanJobLogs);
            }

            Log("info", $"[BIBLIOTECA {lib.Key}] Concluída - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
        }

        overallStopwatch.Stop();
        Log("info", $"Sincronização de catálogo concluída: bibliotecas {librariesInserted} inseridas, {librariesUpdated} atualizadas, {librariesRemoved} removidas; séries {seriesInserted} inseridas, {seriesUpdated} atualizadas, {seriesRemoved} removidas; filmes {moviesInserted} inseridos, {moviesUpdated} atualizados, {moviesRemoved} removidos - Duração total: {FormatDuration(overallStopwatch.Elapsed)}", jobId, scanJobLogs);
        Log("info", $"═══ FIM CATÁLOGO - {FormatDuration(overallStopwatch.Elapsed)} ═══", jobId, scanJobLogs);

        return CatalogSyncResult.Ok(
            librariesInserted, librariesUpdated, librariesRemoved,
            seriesInserted, seriesUpdated, seriesRemoved,
            moviesInserted, moviesUpdated, moviesRemoved);
    }

    private void Log(string level, string message, string? jobId, IScanJobLogStore? scanJobLogs)
    {
        if (!string.IsNullOrEmpty(jobId) && scanJobLogs != null)
        {
            _ = Task.Run(async () => await scanJobLogs.AddLogAsync(jobId, level, message));
        }
        switch (level.ToLower())
        {
            case "debug":
                _logger.LogDebug(message);
                break;
            case "info":
                _logger.LogInformation(message);
                break;
            case "warning":
                _logger.LogWarning(message);
                break;
            case "error":
                _logger.LogError(message);
                break;
            default:
                _logger.LogInformation(message);
                break;
        }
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
