namespace PlexAutoplay.Infrastructure.Cache;

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using StackExchange.Redis;

public class RedisSyncEventStore : ISyncEventStore, IEventStoreHealthCheck
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private const string QueueKey = "sync:events";
    private readonly int _maxQueueSize;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public RedisSyncEventStore(IConnectionMultiplexer redis, IConfiguration config)
    {
        _redis = redis;
        _db = redis.GetDatabase();
        _maxQueueSize = config.GetValue<int>("RedisQueueMaxSize", 5000);
    }

    public async Task PushAsync(SyncEvent @event, CancellationToken ct = default)
    {
        ValidateEventFields(@event);

        var currentLength = await _db.ListLengthAsync(QueueKey);
        if (currentLength >= _maxQueueSize)
        {
            await _db.ListLeftPopAsync(QueueKey);
        }

        var json = JsonSerializer.Serialize(@event, JsonOptions);
        await _db.ListRightPushAsync(QueueKey, json);
    }

    public async Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _db.ListLeftPopAsync(QueueKey, (long)timeout.TotalMilliseconds);
        if (result == null || result.Length == 0) return null;
        return JsonSerializer.Deserialize<SyncEvent>(result[^1].ToString(), JsonOptions);
    }

    public async Task<int> GetCountAsync(CancellationToken ct = default)
    {
        var length = await _db.ListLengthAsync(QueueKey);
        return (int)length;
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            var server = _redis.GetServer(_redis.GetEndPoints()[0]);
            await server.PingAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void ValidateEventFields(SyncEvent @event)
    {
        if (@event.EventId.Length > 64)
            throw new ArgumentException("EventId too long", nameof(@event.EventId));
        if (@event.Trigger.Length > 32)
            throw new ArgumentException("Trigger too long", nameof(@event.Trigger));
        if (@event.LibraryKey is not null && @event.LibraryKey.Length > 128)
            throw new ArgumentException("LibraryKey too long", nameof(@event.LibraryKey));
        if (@event.SeriesKey is not null && @event.SeriesKey.Length > 128)
            throw new ArgumentException("SeriesKey too long", nameof(@event.SeriesKey));
        if (@event.EpisodeKey is not null && @event.EpisodeKey.Length > 128)
            throw new ArgumentException("EpisodeKey too long", nameof(@event.EpisodeKey));
        if (@event.JobId is not null && @event.JobId.Length > 128)
            throw new ArgumentException("JobId too long", nameof(@event.JobId));
    }
}
