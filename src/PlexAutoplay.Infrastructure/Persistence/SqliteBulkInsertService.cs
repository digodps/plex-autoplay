namespace PlexAutoplay.Infrastructure.Persistence;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Data;

/// <summary>
/// Implementação do <see cref="IBulkInsertService"/> usando SQLite + Dapper.
/// Cada método cria 1 SqliteConnection, abre, beginTransaction,
/// Dapper.Execute com IEnumerable (batch parameter expansion),
/// tx.Commit() em success, tx.Rollback() em catch.
/// </summary>
public class SqliteBulkInsertService : IBulkInsertService
{
    private readonly string _connectionString;

    public SqliteBulkInsertService(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplas bibliotecas em UMA transação.
    /// Dapper.Execute com IEnumerable executa UMA vez por item,
    /// mas dentro da MESMA transação — garantindo atomicidade.
    /// </summary>
    public async Task BulkUpsertLibrariesAsync(IEnumerable<Library> libraries)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO Library (RatingKey, Title, Type, Agent, SyncedAt)
                VALUES (@RatingKey, @Title, @Type, @Agent, datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    Title = excluded.Title,
                    Type = excluded.Type,
                    Agent = excluded.Agent,
                    SyncedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, libraries, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplas séries em UMA transação.
    /// </summary>
    public async Task BulkUpsertSeriesAsync(IEnumerable<Series> series)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre, SyncedAt)
                VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @Genre, datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    LibraryRatingKey = excluded.LibraryRatingKey,
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    Genre = excluded.Genre,
                    SyncedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, series, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplos filmes em UMA transação.
    /// </summary>
    public async Task BulkUpsertMoviesAsync(IEnumerable<Movie> movies)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO Movie (RatingKey, LibraryRatingKey, Title, Summary, Thumb,
                                   DurationSeconds, Genre, AddedAt, UpdatedAt)
                VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb,
                        @DurationSeconds, @Genre, datetime('now'), datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    DurationSeconds = excluded.DurationSeconds,
                    Genre = excluded.Genre,
                    UpdatedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, movies, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR IGNORE para múltiplos marcadores em UMA transação.
    /// </summary>
    public async Task BulkInsertMarkersAsync(IEnumerable<Marker> markers)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT OR IGNORE INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin)
                VALUES (@RatingKey, @Kind, @StartMs, @EndMs, @Origin)
                """;

            await conn.ExecuteAsync(sql, markers, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Remove séries, episódios e marcadores de bibliotecas órfãs em UMA transação.
    /// </summary>
    public async Task BulkDeleteByLibraryKeysAsync(IEnumerable<string> libraryKeys)
    {
        var keys = libraryKeys.ToList();
        if (keys.Count == 0) return;

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            // 1) Obtém os RatingKeys dos episódios das bibliotecas sendo removidas
            var episodeKeys = (await conn.QueryAsync<string>(
                """
                SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey IN (
                    SELECT RatingKey FROM Series WHERE LibraryRatingKey IN @Keys
                )
                """, new { Keys = keys })).ToList();

            // 2) Deleta marcadores dos episódios
            if (episodeKeys.Any())
            {
                const string deleteMarkersSql = "DELETE FROM Markers WHERE RatingKey IN @EpisodeKeys;";
                await conn.ExecuteAsync(deleteMarkersSql, new { EpisodeKeys = episodeKeys }, tx);
            }

            // 3) Deleta episódios das séries da biblioteca
            const string deleteEpisodes = """
                DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (
                    SELECT RatingKey FROM Series WHERE LibraryRatingKey IN @Keys
                )
                """;
            await conn.ExecuteAsync(deleteEpisodes, new { Keys = keys }, tx);

            // 4) Deleta séries da biblioteca
            const string deleteSeries = """
                DELETE FROM Series WHERE LibraryRatingKey IN @Keys
                """;
            await conn.ExecuteAsync(deleteSeries, new { Keys = keys }, tx);

            // 5) Deleta bibliotecas
            const string deleteLibraries = """
                DELETE FROM Library WHERE RatingKey IN @Keys
                """;
            await conn.ExecuteAsync(deleteLibraries, new { Keys = keys }, tx);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Remove marcadores de episódios específicos em UMA transação.
    /// </summary>
    public async Task BulkDeleteMarkersByEpisodeKeysAsync(IEnumerable<string> episodeKeys)
    {
        var keys = episodeKeys.ToList();
        if (keys.Count == 0) return;

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                DELETE FROM Markers WHERE RatingKey IN @Keys
                """;
            await conn.ExecuteAsync(sql, new { Keys = keys }, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplos episódios em UMA transação.
    /// </summary>
    public async Task BulkUpsertSeriesEpisodesAsync(IEnumerable<SeriesEpisode> episodes)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber,
                                           Title, Summary, Thumb, DurationSeconds, Watched,
                                           WatchProgress, AddedAt, UpdatedAt)
                VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber,
                        @Title, @Summary, @Thumb, @DurationSeconds, @Watched,
                        @WatchProgress, datetime('now'), datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    SeriesRatingKey = excluded.SeriesRatingKey,
                    SeasonNumber = excluded.SeasonNumber,
                    EpisodeNumber = excluded.EpisodeNumber,
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    DurationSeconds = excluded.DurationSeconds,
                    Watched = excluded.Watched,
                    WatchProgress = excluded.WatchProgress,
                    UpdatedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, episodes, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
