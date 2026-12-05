namespace PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// In-memory ring buffer backed by a bounded Channel for telemetry log entries.
/// Supports paginated reads, SSE streaming subscriptions, and catch-up queries.
/// </summary>
public interface IMemoryLogBuffer : IDisposable
{
    /// <summary>
    /// Asynchronously writes a telemetry log entry into the buffer.
    /// Blocks when the buffer is full (bounded capacity 5000).
    /// </summary>
    Task WriteAsync(TelemetryLogEntry entry);

    /// <summary>
    /// Takes a snapshot of the most recent log entries, ordered DESC by timestamp.
    /// Uses offset-based pagination.
    /// </summary>
    /// <param name="page">Page number (1-based, >= 1).</param>
    /// <param name="pageSize">Number of items per page.</param>
    /// <returns>List of log entries for the requested page.</returns>
    Task<List<TelemetryLogEntry>> GetRecentAsync(int page, int pageSize);

    /// <summary>
    /// Subscribes a callback to receive telemetry log entries for SSE streaming.
    /// Also enqueues the last 100 entries for immediate catch-up to the subscriber.
    /// </summary>
    /// <param name="callback">Async callback invoked for each new log entry.</param>
    /// <returns>A CancellationTokenSource that the caller should cancel to unsubscribe.</returns>
    CancellationTokenSource SubscribeAsync(Func<TelemetryLogEntry, Task> callback);

    /// <summary>
    /// Retrieves log entries newer than the specified timestamp, ordered DESC.
    /// Used for catch-up on SSE reconnection.
    /// </summary>
    /// <param name="since">The UTC timestamp to filter entries after.</param>
    /// <returns>List of log entries since the given time.</returns>
    Task<List<TelemetryLogEntry>> GetSinceAsync(DateTime since);
}
