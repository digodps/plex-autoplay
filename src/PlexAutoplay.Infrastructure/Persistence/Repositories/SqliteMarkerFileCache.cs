using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Ports;
using System.Data;

namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implementação SQLite do IMarkerFileCache.
/// Armazena hashes SHA256 (primeiros 4KB) de arquivos de mídia para evitar
/// execução desnecessária de ffprobe quando o arquivo não mudou.
/// </summary>
public class SqliteMarkerFileCache : IMarkerFileCache
{
    private readonly string _connectionString;

    public SqliteMarkerFileCache(string connectionString)
    {
        _connectionString = connectionString;
    }

    private IDbConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task<FileCacheEntry?> TryGetAsync(string filePath)
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync<CacheRow>(
            "SELECT FilePath, LastSize, LastHash, LastMtimeTicks, LastDetected " +
            "FROM MarkerFileCache WHERE FilePath = @FilePath AND LastDetected > datetime('now', '-24 hours')",
            new { FilePath = filePath });

        if (row == null)
            return null;

        return new FileCacheEntry(
            row.FilePath,
            row.LastSize,
            row.LastHash,
            row.LastMtimeTicks,
            row.LastDetected);
    }

    public async Task SetAsync(string filePath, long size, string hash, long mtimeTicks, DateTime detected)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            """
            INSERT OR REPLACE INTO MarkerFileCache
                (FilePath, LastSize, LastHash, LastMtimeTicks, LastDetected)
            VALUES (@FilePath, @LastSize, @LastHash, @LastMtimeTicks, @LastDetected)
            """,
            new
            {
                FilePath = filePath,
                LastSize = size,
                LastHash = hash,
                LastMtimeTicks = mtimeTicks,
                LastDetected = detected.ToString("O")
            });
    }

    public async Task CleanupAsync()
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM MarkerFileCache WHERE LastDetected < datetime('now', '-24 hours')");
    }

    // ── Chromaprint Fingerprint Cache ──────────────────────────────────

    public async Task StoreFingerprintAsync(string ratingKey, string fileHash, uint[] fingerprint, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            """
            INSERT OR REPLACE INTO ChromaprintFingerprints
                (RatingKey, FileHash, FingerprintData, CreatedAt)
            VALUES (@RatingKey, @FileHash, @FingerprintData, datetime('now'))
            """,
            new
            {
                RatingKey = ratingKey,
                FileHash = fileHash,
                FingerprintData = fingerprint,
            });
    }

    public async Task<uint[]?> GetFingerprintAsync(string ratingKey, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync<FingerprintRow>(
            "SELECT FileHash, FingerprintData, CreatedAt FROM ChromaprintFingerprints WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });

        if (row == null || row.FingerprintData == null)
            return null;

        return row.FingerprintData.Cast<uint>().ToArray();
    }

    public async Task InvalidateFingerprintAsync(string ratingKey, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "DELETE FROM ChromaprintFingerprints WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });
    }

    public async Task<bool> HasFingerprintAsync(string ratingKey, CancellationToken ct = default)
    {
        using var conn = CreateConnection();
        var count = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM ChromaprintFingerprints WHERE RatingKey = @RatingKey",
            new { RatingKey = ratingKey });

        return count > 0;
    }

    private sealed class CacheRow
    {
        public required string FilePath { get; init; }
        public required long LastSize { get; init; }
        public required string LastHash { get; init; }
        public required long LastMtimeTicks { get; init; }
        public required DateTime LastDetected { get; init; }
    }

    private sealed class FingerprintRow
    {
        public required string FileHash { get; init; } = "";
        public byte[]? FingerprintData { get; init; }
        public required DateTime CreatedAt { get; init; }
    }
}
