namespace PlexAutoplay.Infrastructure.Cache;

using System.Collections.Generic;
using System.Threading;
using System.Threading.Channels;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;

public class InMemorySyncEventStore : ISyncEventStore, IEventStoreHealthCheck
{
    // DropNewer: preserves newer events (retries) over older originals
    private readonly Channel<SyncEvent> _channel;

    public InMemorySyncEventStore(Channel<SyncEvent>? channel = null)
    {
        _channel = channel ?? Channel.CreateBounded<SyncEvent>(
            new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.DropNewest,
                SingleWriter = false,
                SingleReader = false
            });
    }

    public async Task PushAsync(SyncEvent @event, CancellationToken ct = default)
        => await _channel.Writer.WriteAsync(@event, ct);

    public async Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        try
        {
            if (await _channel.Reader.WaitToReadAsync(cts.Token))
                return _channel.Reader.TryRead(out var e) ? e : null;
        }
        catch (OperationCanceledException) when (cts.Token.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            // Timeout cancelled - return null as expected
        }
        return null;
    }

    public Task<int> GetCountAsync(CancellationToken ct = default)
        => Task.FromResult(_channel.Reader.Count);

    public Task<bool> IsAvailableAsync(CancellationToken ct = default)
        => Task.FromResult(true);
}
