namespace PlexAutoplay.Infrastructure.Cache;

using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;

/// <summary>
/// FIX (Clean Code #4): Wrapper that falls back to in-memory if Redis fails.
/// Checks Redis health on each pop operation, not just at startup.
/// </summary>
internal sealed class DynamicFallbackEventStore : ISyncEventStore
{
    private readonly RedisSyncEventStore _redis;
    private readonly InMemorySyncEventStore _inMemory;
    private readonly IEventStoreHealthCheck _healthCheck;
    private bool _usingRedis = true;

    public DynamicFallbackEventStore(
        RedisSyncEventStore redis,
        InMemorySyncEventStore inMemory,
        IEventStoreHealthCheck healthCheck)
    {
        _redis = redis;
        _inMemory = inMemory;
        _healthCheck = healthCheck;
    }

    public async Task PushAsync(SyncEvent @event, CancellationToken ct = default)
    {
        try
        {
            if (_usingRedis)
            {
                await _redis.PushAsync(@event, ct);
            }
            else
            {
                await _inMemory.PushAsync(@event, ct);
            }
        }
        catch
        {
            _usingRedis = false; // Switch to in-memory on failure
            await _inMemory.PushAsync(@event, ct);
        }
    }

    public async Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        // FIX: Check health before each pop (not just at startup)
        if (_usingRedis && !await _healthCheck.IsAvailableAsync(ct))
        {
            _usingRedis = false; // Redis went down at runtime
        }

        try
        {
            if (_usingRedis)
                return await _redis.PopAsync(timeout, ct);
            return await _inMemory.PopAsync(timeout, ct);
        }
        catch
        {
            _usingRedis = false;
            return await _inMemory.PopAsync(timeout, ct);
        }
    }

    public Task<int> GetCountAsync(CancellationToken ct = default)
    {
        return _usingRedis ? _redis.GetCountAsync(ct) : _inMemory.GetCountAsync(ct);
    }
}
