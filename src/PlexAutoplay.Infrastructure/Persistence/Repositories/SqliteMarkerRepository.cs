namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading.Tasks;

public class SqliteMarkerRepository : IMarkerRepository
{
    private readonly string _connectionString;

    public SqliteMarkerRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<IEnumerable<Marker>> GetAllAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Marker>(
            "SELECT RatingKey, Kind, StartMs, EndMs, Origin FROM Markers");
    }

    public async Task<IEnumerable<Marker>> GetByRatingKeyAsync(string ratingKey)
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<Marker>(
            "SELECT RatingKey, Kind, StartMs, EndMs, Origin FROM Markers WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task AddAsync(Marker marker)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "INSERT INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin) VALUES (@RatingKey, @Kind, @StartMs, @EndMs, @Origin)",
            marker);
    }

    public async Task UpdateAsync(Marker marker)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE Markers SET StartMs = @StartMs, EndMs = @EndMs WHERE RatingKey = @RatingKey AND Kind = @Kind",
            marker);
    }

    public async Task DeleteAsync(string ratingKey, string kind)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM Markers WHERE RatingKey = @RatingKey AND Kind = @Kind",
            new { RatingKey = ratingKey, Kind = kind });
    }

    public async Task<bool> ExistsAsync(string ratingKey, string kind)
    {
        using var conn = CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Markers WHERE RatingKey = @RatingKey AND Kind = @Kind",
            new { RatingKey = ratingKey, Kind = kind });
        return count > 0;
    }

    public async Task<int> GetCountAsync()
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Markers");
    }

    public async Task<ISet<string>> GetRatingKeysWithMarkersAsync()
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync<string>(
            """
            SELECT m1.RatingKey
            FROM Markers m1
            INNER JOIN Markers m2 ON m1.RatingKey = m2.RatingKey
            WHERE m1.Kind = 'intro' AND m2.Kind = 'credits'
            GROUP BY m1.RatingKey
            """);
        return new HashSet<string>(rows);
    }

    public async Task DeleteByEpisodeRatingKeyAsync(string episodeRatingKey)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM Markers WHERE RatingKey = @RatingKey",
            new { RatingKey = episodeRatingKey });
    }
}
