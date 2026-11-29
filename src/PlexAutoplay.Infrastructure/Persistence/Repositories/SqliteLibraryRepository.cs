namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Data.Common;
using System.Threading.Tasks;

/// <summary>Repositório SQLite para bibliotecas.</summary>
public class SqliteLibraryRepository : ILibraryRepository
{
    private readonly string _connectionString;

    public SqliteLibraryRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<IEnumerable<Library>> GetAllAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Library>(
            "SELECT RatingKey, Title, Type, Agent FROM Library");
    }

    public async Task<Library?> GetByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Library>(
            "SELECT RatingKey, Title, Type, Agent FROM Library WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task UpsertAsync(Library library)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            @"INSERT INTO Library (RatingKey, Title, Type, Agent, SyncedAt)
              VALUES (@RatingKey, @Title, @Type, @Agent, datetime('now'))
              ON CONFLICT(RatingKey) DO UPDATE SET
                Title = excluded.Title,
                Type = excluded.Type,
                Agent = excluded.Agent,
                SyncedAt = datetime('now')",
            library);
    }

    public async Task DeleteAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        // Get series in this library to delete their episodes and markers
        var seriesRatingKeys = await conn.QueryAsync<string>(
            "SELECT RatingKey FROM Series WHERE LibraryRatingKey = @LibraryRatingKey",
            new { LibraryRatingKey = ratingKey });

        // Delete markers for episodes of these series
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

        // Delete episodes, series, then library
        await conn.ExecuteAsync("DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (SELECT RatingKey FROM Series WHERE LibraryRatingKey = @LibraryRatingKey)", new { LibraryRatingKey = ratingKey });
        await conn.ExecuteAsync("DELETE FROM Series WHERE LibraryRatingKey = @LibraryRatingKey", new { LibraryRatingKey = ratingKey });
        await conn.ExecuteAsync("DELETE FROM Library WHERE RatingKey = @RatingKey", new { RatingKey = ratingKey });
    }

    public async Task<int> GetCountAsync()
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Library WHERE Type = 'show'");
    }
}