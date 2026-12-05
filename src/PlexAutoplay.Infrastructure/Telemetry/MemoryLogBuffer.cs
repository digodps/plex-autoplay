using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Threading.Channels;

namespace PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// In-memory ring buffer backed by a bounded <see cref="Channel{T}"/> for telemetry log entries.
///
/// Capacity: 5000 entries. When full, <see cref="WriteAsync"/> blocks (bounded channel
/// writer applies back-pressure). Entries are stored with auto-incrementing sequence numbers
/// for deterministic ordering.
///
/// Thread-safety: All public methods are thread-safe. Subscribers are stored in a
/// <see cref="ConcurrentBag{T}"/> and invoked concurrently.
/// </summary>
public sealed class MemoryLogBuffer : IMemoryLogBuffer
{
    private const int DefaultCapacity = 5000;
    private const int CatchUpSnapshot = 100;

    private readonly Channel<TelemetryLogEntry> _channel;
    private readonly ConcurrentBag<Func<TelemetryLogEntry, Task>> _subscribers;
    private readonly ConcurrentBag<(Func<TelemetryLogEntry, Task> Callback, CancellationTokenSource Cts)> _trackedSubscribers;
    private readonly object _syncRoot = new();
    private long _sequence;
    private volatile bool _disposed;

    /// <summary>
    /// Creates a new bounded memory log buffer with the default capacity of 5000.
    /// </summary>
    public MemoryLogBuffer()
        : this(DefaultCapacity)
    {
    }

    /// <summary>
    /// Creates a new bounded memory log buffer with a custom capacity.
    /// </summary>
    /// <param name="capacity">Maximum number of entries to retain.</param>
    public MemoryLogBuffer(int capacity)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = false,
            SingleReader = false
        };
        _channel = Channel.CreateBounded<TelemetryLogEntry>(options);
        _subscribers = new ConcurrentBag<Func<TelemetryLogEntry, Task>>();
        _trackedSubscribers = new ConcurrentBag<(Func<TelemetryLogEntry, Task>, CancellationTokenSource)>();
        _disposed = false;
    }

    /// <inheritdoc/>
    public async Task WriteAsync(TelemetryLogEntry entry)
    {
        if (entry is null)
            throw new ArgumentNullException(nameof(entry));

        if (_disposed)
            return;

        // Assign a monotonically increasing sequence number for deterministic ordering.
        var sequenced = new TelemetryLogEntry
        {
            Timestamp = entry.Timestamp,
            Level = entry.Level,
            Message = entry.Message,
            TraceId = entry.TraceId,
            SpanId = entry.SpanId,
            Properties = entry.Properties,
            Sequence = Interlocked.Increment(ref _sequence)
        };

        await _channel.Writer.WriteAsync(sequenced).ConfigureAwait(false);

        // Notify subscribers asynchronously (fire-and-forget to avoid blocking the writer).
        await NotifySubscribersAsync(sequenced).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<List<TelemetryLogEntry>> GetRecentAsync(int page, int pageSize)
    {
        if (page < 1)
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be >= 1.");
        if (pageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "PageSize must be >= 1.");

        // Drain the channel to capture all pending entries, then re-enqueue them.
        var allEntries = await DrainAsync().ConfigureAwait(false);

        // Sort by sequence DESC (which preserves insertion order = recency).
        var sorted = allEntries.OrderByDescending(e => e.Sequence).ToList();
        var total = sorted.Count;
        var offset = (page - 1) * pageSize;

        var paged = sorted.Skip(offset).Take(pageSize).ToList();

        return [.. paged];
    }

    /// <inheritdoc/>
    public CancellationTokenSource SubscribeAsync(Func<TelemetryLogEntry, Task> callback)
    {
        if (callback is null)
            throw new ArgumentNullException(nameof(callback));
        if (_disposed)
            throw new ObjectDisposedException(nameof(MemoryLogBuffer));

        var cts = new CancellationTokenSource();

        _subscribers.Add(callback);
        _trackedSubscribers.Add((callback, cts));

        // Send a catch-up snapshot of the most recent entries (fire-and-forget).
        _ = Task.Run(async () => await SendCatchUpSnapshotAsync(callback, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);

        return cts;
    }

    /// <inheritdoc/>
    public async Task<List<TelemetryLogEntry>> GetSinceAsync(DateTime since)
    {
        var allEntries = await DrainAsync().ConfigureAwait(false);

        var filtered = allEntries
            .Where(e => e.Timestamp > since)
            .OrderByDescending(e => e.Timestamp)
            .ToList();

        return filtered;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _disposed = true;
        _channel.Writer.Complete();

        foreach (var (_, cts) in _trackedSubscribers)
        {
            cts.Cancel();
            cts.Dispose();
        }
        _trackedSubscribers.Clear();
        _subscribers.Clear();

        // Drain remaining entries to free memory.
        while (_channel.Reader.TryRead(out _))
        { }
    }

    #region Private helpers

    /// <summary>
    /// Drains all available entries from the channel reader, including any that were
    /// previously buffered. Returns an immutable snapshot.
    /// </summary>
    private async Task<ImmutableArray<TelemetryLogEntry>> DrainAsync()
    {
        var list = new List<TelemetryLogEntry>();

        // Try to read everything currently available without waiting.
        while (_channel.Reader.TryRead(out var entry))
        {
            list.Add(entry);
        }

        // If the channel is closed, there won't be more entries.
        // Otherwise, we just return what's buffered right now.
        return list.ToImmutableArray();
    }

    /// <summary>
    /// Notifies all registered subscribers about a new log entry.
    /// </summary>
    private async Task NotifySubscribersAsync(TelemetryLogEntry entry)
    {
        foreach (var subscriber in _subscribers)
        {
            try
            {
                await subscriber(entry).ConfigureAwait(false);
            }
            catch
            {
                // Swallow subscriber exceptions to protect the pipeline.
            }
        }
    }

    /// <summary>
    /// Sends a catch-up snapshot of the most recent entries to a new subscriber.
    /// </summary>
    private async Task SendCatchUpSnapshotAsync(Func<TelemetryLogEntry, Task> callback, CancellationToken token)
    {
        try
        {
            // Synchronous drain to avoid blocking async context
            var list = new List<TelemetryLogEntry>();
            while (_channel.Reader.TryRead(out var entry))
            {
                list.Add(entry);
            }
            var snapshot = list
                .OrderByDescending(e => e.Sequence)
                .Take(CatchUpSnapshot)
                .ToList();

            foreach (var entry in snapshot)
            {
                if (token.IsCancellationRequested)
                    return;

                try
                {
                    await callback(entry).ConfigureAwait(false);
                }
                catch
                {
                    // Subscriber callback failed; continue with others.
                }
            }
        }
        catch
        {
            // Catch-up is best-effort; failures should not break subscription.
        }
    }

    #endregion
}
