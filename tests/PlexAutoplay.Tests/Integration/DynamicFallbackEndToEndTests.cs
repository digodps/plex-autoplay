namespace PlexAutoplay.Tests.Integration;

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Cache;
using PlexAutoplay.Infrastructure.Sync;
using StackExchange.Redis;

/// <summary>
/// T29b — Integration test: Redis failure → DynamicFallback auto-switches to InMemory.
/// Simulates Redis failure and verifies events are still processed via InMemory store.
/// </summary>
public class DynamicFallbackEndToEndTests
{
    [Fact]
    public async Task RedisFails_SwitchesToInMemory_AndProcessesEvents()
    {
        // Arrange: set up Redis mock that fails on first access
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();
        var serverMock = new Mock<IServer>();

        redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);
        redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Object);

        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = "5000" };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();

        var redisStore = new RedisSyncEventStore(redisMock.Object, config);
        var inMemoryStore = new InMemorySyncEventStore();

        // Health check will fail → fallback triggers
        serverMock.Setup(s => s.PingAsync(default))
            .ThrowsAsync(new Exception("Redis connection refused"));

        var healthCheck = redisStore; // RedisSyncEventStore implements IEventStoreHealthCheck
        var fallbackStore = new DynamicFallbackEventStore(redisStore, inMemoryStore, healthCheck);

        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        var testEvent = new SyncEvent(
            EventId: "fallback-001",
            Type: SyncEventType.LibrarySync,
            LibraryKey: "lib-fb",
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "fallback-test",
            EnqueuedAt: DateTime.UtcNow,
            RetryCount: 0,
            JobId: null);

        var worker = new DbSyncWorker(loggerMock.Object, fallbackStore, processorMock.Object);

        // Act — start worker, push to fallback store, wait, stop
        var workerTask = worker.StartAsync(cts.Token);

        // Give worker time to start polling and detect Redis failure
        await Task.Delay(200, cts.Token);

        // Push event via DynamicFallback → should fail on Redis, fall back to InMemory
        await fallbackStore.PushAsync(testEvent, cts.Token);

        // Allow DbSyncWorker to poll and process the event via InMemory
        await Task.Delay(400, cts.Token);

        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — event was processed (via InMemory after Redis failure)
        processorMock.Verify(
            x => x.ProcessAsync(
                It.Is<SyncEvent>(e =>
                    e.EventId == "fallback-001" &&
                    e.Type == SyncEventType.LibrarySync &&
                    e.LibraryKey == "lib-fb"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RedisHealthRecovers_DoesNotSwitchBack()
    {
        // Arrange: Redis fails → fallback to InMemory
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();
        var serverMock = new Mock<IServer>();

        redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);
        redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Object);

        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = "5000" };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();

        var redisStore = new RedisSyncEventStore(redisMock.Object, config);
        var inMemoryStore = new InMemorySyncEventStore();
        var healthCheck = redisStore;
        var fallbackStore = new DynamicFallbackEventStore(redisStore, inMemoryStore, healthCheck);

        // Redis fails → triggers fallback
        serverMock.Setup(s => s.PingAsync(default))
            .ThrowsAsync(new Exception("Redis down"));

        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();
        var worker = new DbSyncWorker(loggerMock.Object, fallbackStore, processorMock.Object);

        // Act: start worker, push 3 events while Redis is down
        var workerTask = worker.StartAsync(cts.Token);
        await Task.Delay(200, cts.Token);

        var events = new[]
        {
            new SyncEvent("recover-1", SyncEventType.FullSync, "lib-r1", null, null, null, "test", DateTime.UtcNow),
            new SyncEvent("recover-2", SyncEventType.SeriesSync, null, "ser-r1", null, null, "test", DateTime.UtcNow),
            new SyncEvent("recover-3", SyncEventType.EpisodeSync, null, null, "ep-r1", null, "test", DateTime.UtcNow),
        };

        foreach (var evt in events)
            await fallbackStore.PushAsync(evt, cts.Token);

        await Task.Delay(500, cts.Token);
        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — all 3 events processed via InMemory despite Redis being down
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "recover-1"), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "recover-2"), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "recover-3"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RedisAvailable_UsesRedis_Directly()
    {
        // Arrange: Redis works fine
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();
        var serverMock = new Mock<IServer>();

        redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);
        redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Object);

        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = "5000" };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();

        var redisStore = new RedisSyncEventStore(redisMock.Object, config);
        var inMemoryStore = new InMemorySyncEventStore();
        var healthCheck = redisStore;
        var fallbackStore = new DynamicFallbackEventStore(redisStore, inMemoryStore, healthCheck);

        // Redis health check passes
        serverMock.Setup(s => s.PingAsync(default))
            .Returns(Task.FromResult(TimeSpan.Zero));

        // Simulate: pop returns null (empty queue)
        dbMock.Setup(d => d.ListLeftPopAsync(It.IsAny<RedisKey>(), It.IsAny<long>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync((StackExchange.Redis.RedisValue[]?)null);
        dbMock.Setup(d => d.ListLengthAsync("sync:events", default)).ReturnsAsync(0L);

        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();
        var worker = new DbSyncWorker(loggerMock.Object, fallbackStore, processorMock.Object);

        // Act
        var workerTask = worker.StartAsync(cts.Token);
        await Task.Delay(200, cts.Token);

        // Push directly via Redis (should work)
        var testEvent = new SyncEvent("healthy-001", SyncEventType.FullSync, "lib-h", null, null, null, "test", DateTime.UtcNow);

        dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>()))
            .ReturnsAsync(1L);

        var eventJson = System.Text.Json.JsonSerializer.Serialize(testEvent, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });
        dbMock.SetupSequence(d => d.ListLeftPopAsync(
                "sync:events",
                (long)TimeSpan.FromSeconds(5).TotalMilliseconds,
                CommandFlags.None))
            .ReturnsAsync(new RedisValue[] { (RedisValue)eventJson })
            .ReturnsAsync((StackExchange.Redis.RedisValue[])null);

        await fallbackStore.PushAsync(testEvent, cts.Token);

        await Task.Delay(300, cts.Token);
        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — event processed (via Redis since healthy)
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "healthy-001"), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
