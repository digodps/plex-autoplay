namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Data.Common;
using System.Threading.Tasks;

/// <summary>Repositório SQLite para séries.</summary>
public class SqliteSeriesRepository : ISeriesRepository
{
    private readonly string _connectionString;

    public SqliteSeriesRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<(IEnumerable<Series> Items, int Total)> GetByLibraryAsync(string libraryRatingKey, int offset, int limit, string? query)
    {
        using var conn = CreateConnection();
        var parameters = new Dictionary<string, object>
        {
            ["LibraryRatingKey"] = libraryRatingKey,
            ["Query"] = string.IsNullOrEmpty(query) ? "%" : $"%{query}%",
            ["Offset"] = offset,
            ["Limit"] = limit,
        };

        var items = await conn.QueryAsync<Series>(
            @"SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre 
              FROM Series 
              WHERE LibraryRatingKey = @LibraryRatingKey 
              AND Title LIKE @Query 
              ORDER BY Title 
              LIMIT @Limit OFFSET @Offset",
            parameters);

        var total = await conn.ExecuteScalarAsync<int>(
            @"SELECT COUNT(*) FROM Series 
              WHERE LibraryRatingKey = @LibraryRatingKey 
              AND Title LIKE @Query",
            parameters);

        return (items, total);
    }

    public async Task<Series?> GetByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Series>(
            "SELECT RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre FROM Series WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task UpsertAsync(Series series)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre, SyncedAt)
              VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @Genre, datetime('now'))
              ON CONFLICT(RatingKey) DO UPDATE SET
                LibraryRatingKey = excluded.LibraryRatingKey,
                Title = excluded.Title,
                Summary = excluded.Summary,
                Thumb = excluded.Thumb,
                Genre = excluded.Genre,
                SyncedAt = datetime('now')",
            series);
    }

    public async Task DeleteAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM Series WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task DeleteByLibraryAsync(string libraryRatingKey)
    {
        using var conn = CreateConnection();
        var seriesRatingKeys = await conn.QueryAsync<string>(
            "SELECT RatingKey FROM Series WHERE LibraryRatingKey = @LibraryRatingKey",
            new { LibraryRatingKey = libraryRatingKey });

        foreach (var seriesKey in seriesRatingKeys)
        {
            var episodeRatingKeys = await conn.QueryAsync<string>(
                "SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",
                new { SeriesRatingKey = seriesKey });
            foreach (var episodeKey in episodeRatingKeys)
            {
                await conn.ExecuteAsync(
                    "DELETE FROM Markers WHERE RatingKey = @RatingKey",
                    new { RatingKey = episodeKey });
            }
        }

        await conn.ExecuteAsync(
            "DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (SELECT RatingKey FROM Series WHERE LibraryRatingKey = @LibraryRatingKey)",
            new { LibraryRatingKey = libraryRatingKey });
        await conn.ExecuteAsync(
            "DELETE FROM Series WHERE LibraryRatingKey = @LibraryRatingKey",
            new { LibraryRatingKey = libraryRatingKey });
    }

    public async Task DeleteByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        var episodeRatingKeys = await conn.QueryAsync<string>(
            "SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",
            new { SeriesRatingKey = ratingKey });
        foreach (var episodeKey in episodeRatingKeys)
        {
            await conn.ExecuteAsync(
                "DELETE FROM Markers WHERE RatingKey = @RatingKey",
                new { RatingKey = episodeKey });
        }

        await conn.ExecuteAsync(
            "DELETE FROM SeriesEpisode WHERE SeriesRatingKey = @SeriesRatingKey",
            new { SeriesRatingKey = ratingKey });
        await conn.ExecuteAsync(
            "DELETE FROM Series WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task<int> GetTotalCountAsync()
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Series");
    }
}