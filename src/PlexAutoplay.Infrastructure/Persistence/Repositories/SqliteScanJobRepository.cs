using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

/// <summary>Repositório SQLite para jobs de varredura.</summary>
public sealed class SqliteScanJobRepository : IScanJobRepository
{
    private readonly string _connectionString;

    public SqliteScanJobRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    private SqliteConnection CreateConnection() => new SqliteConnection(_connectionString);

    public async Task AddAsync(ScanJob job)
    {
        const string insertSql = """
            INSERT INTO ScanJob (JobId, Status, Trigger, Processed, Skipped, Errors, ErrorMessage, CreatedAt, UpdatedAt,
                CurrentStep, CurrentLibraryKey, CurrentLibraryTitle, CurrentSeriesKey, CurrentSeriesTitle,
                CurrentEpisodeKey, CurrentEpisodeTitle, CurrentSeasonNumber, CurrentEpisodeNumber,
                ScanMode)
            VALUES (@JobId, @Status, @Trigger, @Processed, @Skipped, @Errors, @ErrorMessage, @CreatedAt, @UpdatedAt,
                @CurrentStep, @CurrentLibraryKey, @CurrentLibraryTitle, @CurrentSeriesKey, @CurrentSeriesTitle,
                @CurrentEpisodeKey, @CurrentEpisodeTitle, @CurrentSeasonNumber, @CurrentEpisodeNumber,
                @ScanMode)
            """;

        await SQLiteConnectionGuard.ExecuteWithGuard(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();

            // A2: Queue capacity limit — if full, remove oldest queued jobs
            var currentQueuedCount = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM ScanJob WHERE Status = 'queued'");

            if (currentQueuedCount >= MaxQueueSize)
            {
                var removed = await conn.ExecuteAsync("""
                    DELETE FROM ScanJob WHERE RowId IN (
                        SELECT RowId FROM ScanJob WHERE Status = 'queued'
                        ORDER BY CreatedAt ASC LIMIT @RemovedCount
                    )
                    """, new { RemovedCount = currentQueuedCount - MaxQueueSize + 1 });

                if (removed > 0)
                {
                    // Re-execute insert since we deleted rows
                }
            }

            await conn.ExecuteAsync(insertSql, new
            {
                job.JobId,
                job.Status,
                job.Trigger,
                job.Processed,
                job.Skipped,
                job.Errors,
                job.ErrorMessage,
                CreatedAt = job.CreatedAt.ToString("o"),
                UpdatedAt = job.UpdatedAt.ToString("o"),
                CurrentStep = job.CurrentStep,
                CurrentLibraryKey = job.CurrentLibraryKey,
                CurrentLibraryTitle = job.CurrentLibraryTitle,
                CurrentSeriesKey = job.CurrentSeriesKey,
                CurrentSeriesTitle = job.CurrentSeriesTitle,
                CurrentEpisodeKey = job.CurrentEpisodeKey,
                CurrentEpisodeTitle = job.CurrentEpisodeTitle,
                CurrentSeasonNumber = job.CurrentSeasonNumber,
                CurrentEpisodeNumber = job.CurrentEpisodeNumber,
                ScanMode = job.ScanMode
            });
        });
    }

    public async Task<ScanJob?> GetAsync(string jobId)
    {
        const string sql = "SELECT * FROM ScanJob WHERE JobId = @JobId";

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var row = await conn.QueryFirstOrDefaultAsync(sql, new { JobId = jobId });
            return row != null ? MapJob(row) : null;
        });
    }

    public Task<ScanJob?> GetByIdAsync(string jobId) => GetAsync(jobId);

    public async Task<ScanJob?> GetLatestAsync()
    {
        const string sql = "SELECT * FROM ScanJob ORDER BY UpdatedAt DESC LIMIT 1";

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var row = await conn.QueryFirstOrDefaultAsync(sql);
            return row != null ? MapJob(row) : null;
        });
    }

    public async Task<IEnumerable<ScanJob>> GetAllAsync()
    {
        const string sql = "SELECT * FROM ScanJob ORDER BY CreatedAt DESC";

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var rows = await conn.QueryAsync(sql);
            return rows.Select(MapJob).ToList();
        });
    }

    public async Task<ScanJob?> GetActiveOrLatestAsync()
    {
        const string sql = """
            SELECT * FROM ScanJob
            WHERE Status IN ('running', 'queued')
            ORDER BY CASE WHEN CurrentStep IS NOT NULL THEN 0 ELSE 1 END,
                     CASE WHEN Status = 'running' THEN 0 ELSE 1 END,
                     CreatedAt DESC
            LIMIT 1
            """;

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var row = await conn.QueryFirstOrDefaultAsync(sql);
            if (row != null) return MapJob(row);

            // Fallback: latest non-completed job
            const string fallbackSql = """
                SELECT * FROM ScanJob
                WHERE Status NOT IN ('completed', 'failed', 'cancelled', 'interrupted')
                ORDER BY CASE WHEN CurrentStep IS NOT NULL THEN 0 ELSE 1 END,
                         UpdatedAt DESC
                LIMIT 1
                """;
            var fallbackRow = await conn.QueryFirstOrDefaultAsync(fallbackSql);
            return fallbackRow != null ? MapJob(fallbackRow) : null;
        });
    }

    public async Task<List<ScanJob>> GetHistoryAsync(int page = 1, int pageSize = 100)
    {
        var offset = (page - 1) * pageSize;
        const string sql = "SELECT * FROM ScanJob ORDER BY UpdatedAt DESC LIMIT @Limit OFFSET @Offset";

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var rows = await conn.QueryAsync(sql, new { Limit = pageSize, Offset = offset });
            return rows.Select(MapJob).ToList();
        });
    }

    public async Task UpdateTraceAsync(string jobId, string step, string? libraryKey = null, string? libraryTitle = null,
        string? seriesKey = null, string? seriesTitle = null,
        string? episodeKey = null, string? episodeTitle = null,
        int? seasonNumber = null, int? episodeNumber = null,
        string? markerStatus = null, string? markerDetails = null, string? markerError = null,
        int? processedDelta = null, int? skippedDelta = null, int? errorsDelta = null)
    {
        // Query current counters for delta updates
        int currentProcessed = 0, currentSkipped = 0, currentErrors = 0;
        try
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var row = await conn.QueryFirstOrDefaultAsync("SELECT Processed, Skipped, Errors FROM ScanJob WHERE JobId = @JobId", new { JobId = jobId });
            if (row != null)
            {
                currentProcessed = (int)(long)(row.Processed ?? 0);
                currentSkipped = (int)(long)(row.Skipped ?? 0);
                currentErrors = (int)(long)(row.Errors ?? 0);
            }
        }
        catch { /* counters are non-critical, ignore errors */ }

        const string sql = """
            UPDATE ScanJob
            SET CurrentStep = @Step,
                CurrentLibraryKey = @LibraryKey,
                CurrentLibraryTitle = @LibraryTitle,
                CurrentSeriesKey = @SeriesKey,
                CurrentSeriesTitle = @SeriesTitle,
                CurrentEpisodeKey = @EpisodeKey,
                CurrentEpisodeTitle = @EpisodeTitle,
                CurrentSeasonNumber = @SeasonNumber,
                CurrentEpisodeNumber = @EpisodeNumber,
                CurrentMarkerStatus = @MarkerStatus,
                CurrentMarkerDetails = @MarkerDetails,
                CurrentMarkerError = @MarkerError,
                StepStartedAt = @StepStartedAt,
                Processed = @Processed,
                Skipped = @Skipped,
                Errors = @Errors,
                UpdatedAt = @UpdatedAt
            WHERE JobId = @JobId
            """;

        await using var conn2 = CreateConnection();
        await conn2.OpenAsync();
        await conn2.ExecuteAsync(sql, new
        {
            JobId = jobId,
            Step = step,
            LibraryKey = libraryKey,
            LibraryTitle = libraryTitle,
            SeriesKey = seriesKey,
            SeriesTitle = seriesTitle,
            EpisodeKey = episodeKey,
            EpisodeTitle = episodeTitle,
            SeasonNumber = seasonNumber,
            EpisodeNumber = episodeNumber,
            MarkerStatus = markerStatus,
            MarkerDetails = markerDetails,
            MarkerError = markerError,
            StepStartedAt = DateTime.UtcNow.ToString("o"),
            Processed = currentProcessed + (processedDelta ?? 0),
            Skipped = currentSkipped + (skippedDelta ?? 0),
            Errors = currentErrors + (errorsDelta ?? 0),
            UpdatedAt = DateTime.UtcNow.ToString("o")
        });
    }

    public async Task UpdateAsync(ScanJob job)
    {
        const string sql = """
            UPDATE ScanJob
            SET Status = @Status, Trigger = @Trigger, Processed = @Processed, Skipped = @Skipped, Errors = @Errors,
                ErrorMessage = @ErrorMessage, CurrentStep = @CurrentStep, UpdatedAt = @UpdatedAt
            WHERE JobId = @JobId
            """;

        await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            await conn.ExecuteAsync(sql, new
            {
                job.JobId,
                job.Status,
                job.Trigger,
                job.Processed,
                job.Skipped,
                job.Errors,
                job.ErrorMessage,
                job.CurrentStep,
                UpdatedAt = job.UpdatedAt.ToString("o")
            });
        });
    }

    public async Task<int> ClearJobsAsync()
    {
        const string sql = "DELETE FROM ScanJob";

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        return await conn.ExecuteAsync(sql);
    }

    public async Task<int> MarkInterruptedJobsAsync()
    {
        // 1) Converte jobs running obsoletos em queued para serem reprocessados
        const string sql = """
            UPDATE ScanJob
            SET Status = 'queued', ErrorMessage = @ErrorMessage, UpdatedAt = @UpdatedAt
            WHERE Status = 'running'
            AND replace(replace(UpdatedAt, 'T', ' '), 'Z', '') < replace(datetime('now', '-1 minute'), ' ', 'T')
            """;

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            return await conn.ExecuteAsync(sql, new
            {
                ErrorMessage = "Serviço encerrado anteriormente; job não finalizado.",
                UpdatedAt = DateTime.UtcNow.ToString("o")
            });
        });
    }

    public async Task<ScanJob?> GetQueuedAsync()
    {
        const string sql = """
            SELECT * FROM ScanJob
            WHERE Status = 'queued'
            ORDER BY CASE WHEN Trigger = 'manual' THEN 0 ELSE 1 END, CreatedAt ASC
            LIMIT 1
            """;

        return await SQLiteConnectionGuard.ExecuteWithRetry(async () =>
        {
            await using var conn = CreateConnection();
            await conn.OpenAsync();
            var row = await conn.QueryFirstOrDefaultAsync(sql);
            return row != null ? MapJob(row) : null;
        });
    }

    public async Task<int> RemovePendingManualJobsAsync()
    {
        const string sql = """
            DELETE FROM ScanJob
            WHERE Trigger = 'manual' AND Status IN ('queued', 'running')
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        return await conn.ExecuteAsync(sql);
    }

    public async Task<int> RemovePendingWatcherJobsAsync()
    {
        const string sql = """
            DELETE FROM ScanJob
            WHERE Trigger = 'watcher' AND Status = 'queued'
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        return await conn.ExecuteAsync(sql);
    }

    /// <summary>
    /// Limite máximo da fila de jobs. Quando cheia, remove os jobs mais antigos antes de adicionar novo.
    /// Previne memory leak sob eventos contínuos massivos (Goldfish A2).
    /// </summary>
    private const int MaxQueueSize = 100;

    public async Task<int> RemovePendingJobsBySourceAsync(string triggerType)
    {
        const string sql = """
            DELETE FROM ScanJob
            WHERE Trigger = @TriggerType AND Status IN ('queued', 'running')
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        return await conn.ExecuteAsync(sql, new { TriggerType = triggerType });
    }

    public async Task<int> RemovePendingJobsBySeriesAsync(string seriesKey, string? excludeJobId = null)
    {
        const string sql = """
            DELETE FROM ScanJob
            WHERE CurrentSeriesKey = @SeriesKey
              AND Status = 'queued'
              AND (@ExcludeJobId IS NULL OR JobId != @ExcludeJobId)
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        return await conn.ExecuteAsync(sql, new { SeriesKey = seriesKey, ExcludeJobId = excludeJobId });
    }

    public async Task<bool> HasPendingJobAsync(string triggerType, string identifier)
    {
        // Match by trigger + CurrentEpisodeKey or CurrentLibraryKey
        const string sql = """
            SELECT COUNT(*) FROM ScanJob
            WHERE Trigger = @TriggerType
              AND Status IN ('queued', 'running')
              AND (CurrentEpisodeKey = @Identifier OR CurrentLibraryKey = @Identifier)
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        var count = await conn.ExecuteScalarAsync<int>(sql, new { TriggerType = triggerType, Identifier = identifier });
        return count > 0;
    }

    public async Task<bool> CancelAsync(string jobId)
    {
        const string sql = """
            UPDATE ScanJob
            SET Status = 'cancelled', UpdatedAt = @UpdatedAt
            WHERE JobId = @JobId AND Status IN ('running', 'queued')
            """;

        await using var conn = CreateConnection();
        await conn.OpenAsync();
        var rowsAffected = await conn.ExecuteAsync(sql, new
        {
            JobId = jobId,
            UpdatedAt = DateTime.UtcNow.ToString("o")
        });
        return rowsAffected > 0;
    }

    private static ScanJob MapJob(dynamic row) => new ScanJob
    {
        JobId = row.JobId,
        Status = row.Status,
        Trigger = row.Trigger,
        Processed = (int)(long)row.Processed,
        Skipped = (int)(long)row.Skipped,
        Errors = (int)(long)row.Errors,
        ErrorMessage = row.ErrorMessage,
        CreatedAt = DateTime.Parse(row.CreatedAt),
        UpdatedAt = DateTime.Parse(row.UpdatedAt),
        CurrentStep = row.CurrentStep,
        CurrentLibraryKey = row.CurrentLibraryKey,
        CurrentLibraryTitle = row.CurrentLibraryTitle,
        CurrentSeriesKey = row.CurrentSeriesKey,
        CurrentSeriesTitle = row.CurrentSeriesTitle,
        CurrentEpisodeKey = row.CurrentEpisodeKey,
        CurrentEpisodeTitle = row.CurrentEpisodeTitle,
        CurrentSeasonNumber = row.CurrentSeasonNumber != null ? (int)(long)row.CurrentSeasonNumber : null,
        CurrentEpisodeNumber = row.CurrentEpisodeNumber != null ? (int)(long)row.CurrentEpisodeNumber : null,
        StepStartedAt = row.StepStartedAt != null ? DateTime.Parse((string)row.StepStartedAt) : null,
        CurrentMarkerStatus = row.CurrentMarkerStatus,
        CurrentMarkerDetails = row.CurrentMarkerDetails,
        CurrentMarkerError = row.CurrentMarkerError,
        ScanMode = row.ScanMode
    };
}