namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Application;
using System.Data.Common;

/// <summary>
/// SQLite implementation of password history repository.
/// </summary>
public class SqlitePasswordHistoryRepository : IPasswordHistoryRepository
{
    private readonly string _connectionString;

    public SqlitePasswordHistoryRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task AddAsync(string userId, string passwordHash)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO PasswordHistory (UserId, PasswordHash, CreatedAt)
              VALUES (@UserId, @PasswordHash, datetime('now'))",
            new { UserId = userId, PasswordHash = passwordHash });
    }

    public async Task<IReadOnlyList<string>> GetRecentHashesAsync(string userId, int count)
    {
        using var connection = CreateConnection();
        var hashes = await connection.QueryAsync<string>(
            @"SELECT PasswordHash FROM PasswordHistory 
              WHERE UserId = @UserId 
              ORDER BY CreatedAt DESC 
              LIMIT @Count",
            new { UserId = userId, Count = count });
        return hashes.ToList();
    }
}