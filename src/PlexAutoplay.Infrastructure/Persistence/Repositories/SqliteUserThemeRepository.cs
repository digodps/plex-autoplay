namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using System.Data.Common;

public class SqliteUserThemeRepository : IUserThemeRepository
{
    private readonly string _connectionString;

    public SqliteUserThemeRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<UserThemePreference?> GetAsync(string userId)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<UserThemePreference>(
            "SELECT UserId, Mode FROM UserThemePreferences WHERE UserId = @UserId",
            new { UserId = userId });
    }

    public async Task UpsertAsync(UserThemePreference preference)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(@"INSERT INTO UserThemePreferences (UserId, Mode)
            VALUES (@UserId, @Mode)
            ON CONFLICT(UserId) DO UPDATE SET Mode = excluded.Mode", preference);
    }
}
