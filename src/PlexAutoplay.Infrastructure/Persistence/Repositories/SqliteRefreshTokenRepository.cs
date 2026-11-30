namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Entities;
using System.Data.Common;

/// <summary>
/// SQLite implementation of refresh token repository.
/// </summary>
public class SqliteRefreshTokenRepository : IRefreshTokenRepository
{
    private readonly string _connectionString;

    public SqliteRefreshTokenRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private DbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task CreateAsync(RefreshToken refreshToken)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(
            @"INSERT INTO RefreshToken (TokenHash, UserId, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenHash, FamilyId)
              VALUES (@TokenHash, @UserId, @ExpiresAt, @CreatedAt, @RevokedAt, @ReplacedByTokenHash, @FamilyId)",
            refreshToken);
    }

    public async Task<RefreshToken?> GetByHashAsync(string tokenHash)
    {
        using var connection = CreateConnection();
        return await connection.QuerySingleOrDefaultAsync<RefreshToken>(
            @"SELECT TokenHash, UserId, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenHash, FamilyId
              FROM RefreshToken WHERE TokenHash = @TokenHash",
            new { TokenHash = tokenHash });
    }

    public async Task RevokeAsync(string tokenHash, string? replacedByTokenHash = null)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(
            @"UPDATE RefreshToken SET RevokedAt = datetime('now'), ReplacedByTokenHash = @ReplacedByTokenHash
              WHERE TokenHash = @TokenHash",
            new { TokenHash = tokenHash, ReplacedByTokenHash = replacedByTokenHash });
    }

    public async Task RevokeFamilyAsync(string familyId)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(
            @"UPDATE RefreshToken SET RevokedAt = datetime('now')
              WHERE FamilyId = @FamilyId AND RevokedAt IS NULL",
            new { FamilyId = familyId });
    }

    public async Task RevokeAllForUserAsync(string userId)
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(
            @"UPDATE RefreshToken SET RevokedAt = datetime('now')
              WHERE UserId = @UserId AND RevokedAt IS NULL",
            new { UserId = userId });
    }

    public async Task CleanupExpiredAsync()
    {
        using var connection = CreateConnection();
        await connection.ExecuteAsync(
            @"DELETE FROM RefreshToken WHERE ExpiresAt < datetime('now')");
    }
}