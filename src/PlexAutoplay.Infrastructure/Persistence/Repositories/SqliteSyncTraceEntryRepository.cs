using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

/// <summary>Repositório SQLite para entradas de trace de sincronização.</summary>
public sealed class SqliteSyncTraceEntryRepository : ISyncTraceEntryStore
{
    private readonly string _connectionString;

    public SqliteSyncTraceEntryRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private SqliteConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task AddAsync(string jobId, SyncTraceEntry entry)
    {
        const string sql = """
            INSERT INTO SyncTraceEntry (JobId, EventType, Title, Subtitle, Status, LibraryKey, LibraryTitle,
                                        SeriesKey, SeriesTitle, EpisodeKey, SeasonNumber, EpisodeNumber,
                                        MarkerDetails, Timestamp)
            VALUES (@JobId, @EventType, @Title, @Subtitle, @Status, @LibraryKey, @LibraryTitle,
                    @SeriesKey, @SeriesTitle, @EpisodeKey, @SeasonNumber, @EpisodeNumber,
                    @MarkerDetails, @Timestamp)
            """;

        await SqliteMarkerRepository.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await conn.ExecuteAsync(sql, new
            {
                entry.JobId,
                entry.EventType,
                entry.Title,
                entry.Subtitle,
                entry.Status,
                entry.LibraryKey,
                entry.LibraryTitle,
                entry.SeriesKey,
                entry.SeriesTitle,
                entry.EpisodeKey,
                entry.SeasonNumber,
                entry.EpisodeNumber,
                entry.MarkerDetails,
                Timestamp = entry.Timestamp.ToString("o")
            });
        });
    }

    public async Task<List<SyncTraceEntry>> GetRecentAsync(string jobId, int limit = 20)
    {
        const string sql = """
            SELECT JobId, EventType, Title, Subtitle, Status, LibraryKey, LibraryTitle,
                   SeriesKey, SeriesTitle, EpisodeKey, SeasonNumber, EpisodeNumber,
                   MarkerDetails, Timestamp
            FROM SyncTraceEntry
            WHERE JobId = @JobId
            ORDER BY Timestamp DESC
            LIMIT @Limit
            """;

        return await SqliteMarkerRepository.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var rows = await conn.QueryAsync(sql, new { JobId = jobId, Limit = limit });
            return rows.Select(MapEntry).ToList();
        });
    }

    public async Task<int> CleanupOldAsync(int keepLast = 100)
    {
        const string sql = """
            DELETE FROM SyncTraceEntry
            WHERE ROWID NOT IN (
                SELECT ROWID FROM SyncTraceEntry
                ORDER BY Timestamp DESC
                LIMIT @KeepLast
            )
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        return await conn.ExecuteAsync(sql, new { KeepLast = keepLast });
    }

    private static SyncTraceEntry MapEntry(dynamic row) => new SyncTraceEntry(
        JobId: row.JobId,
        EventType: row.EventType,
        Title: row.Title,
        Subtitle: row.Subtitle,
        Status: row.Status,
        LibraryKey: row.LibraryKey,
        LibraryTitle: row.LibraryTitle,
        SeriesKey: row.SeriesKey,
        SeriesTitle: row.SeriesTitle,
        EpisodeKey: row.EpisodeKey,
        SeasonNumber: row.SeasonNumber,
        EpisodeNumber: row.EpisodeNumber,
        MarkerDetails: row.MarkerDetails,
        Timestamp: DateTime.Parse(row.Timestamp)
    );
}
