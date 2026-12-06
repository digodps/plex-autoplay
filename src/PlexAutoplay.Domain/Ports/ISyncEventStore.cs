namespace PlexAutoplay.Domain.Ports;

using PlexAutoplay.Domain.Events;

public interface ISyncEventStore
{
    Task PushAsync(SyncEvent @event, CancellationToken ct = default);
    Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default);
    Task<int> GetCountAsync(CancellationToken ct = default);
}

public interface IEventStoreHealthCheck
{
    Task<bool> IsAvailableAsync(CancellationToken ct = default);
}
