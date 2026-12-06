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
/// T29 — End-to-end integration test: RedisSyncEventStore → DbSyncWorker → ISyncEventProcessor.
/// Verifies that an event enqueued via RedisSyncEventStore (mocked Redis) is polled and processed by DbSyncWorker.
/// </summary>
public class RedisDbSyncWorkerEndToEndTests
{
    [Fact]
    public async Task EnqueuedViaRedis_ProcessedByWorker()
    {
        // Arrange
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();
        var serverMock = new Mock<IServer>();

        redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);
        redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Object);

        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = "5000" };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        var redisStore = new RedisSyncEventStore(redisMock.Object, config);

        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        // Prepare the event that will be popped by DbSyncWorker
        var testEvent = new SyncEvent(
            EventId: "e2e-redis-001",
            Type: SyncEventType.LibrarySync,
            LibraryKey: "lib-e2e",
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "e2e-test",
            EnqueuedAt: DateTime.UtcNow,
            RetryCount: 0,
            JobId: null);

        var eventJson = System.Text.Json.JsonSerializer.Serialize(testEvent, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        });

        // Simulate: first PopAsync returns our event, second returns null (stop polling)
        dbMock.SetupSequence(d => d.ListLeftPopAsync(
                "sync:events",
                (long)TimeSpan.FromSeconds(5).TotalMilliseconds,
                CommandFlags.None))
            .ReturnsAsync(new RedisValue[] { (RedisValue)eventJson })
            .ReturnsAsync((StackExchange.Redis.RedisValue[])null);

        // ListLength returns 0 (no eviction needed)
        dbMock.Setup(d => d.ListLengthAsync("sync:events", default)).ReturnsAsync(0L);

        var worker = new DbSyncWorker(loggerMock.Object, redisStore, processorMock.Object);

        // Act — start the worker in background, enqueue, wait, stop
        var workerTask = worker.StartAsync(cts.Token);

        // Give worker a moment to start polling
        await Task.Delay(100, cts.Token);

        // Push event into the Redis queue
        await redisStore.PushAsync(testEvent, cts.Token);

        // Allow time for DbSyncWorker to pick up and process the event
        await Task.Delay(300, cts.Token);

        // Stop worker
        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — processor was called with the correct event
        processorMock.Verify(
            x => x.ProcessAsync(
                It.Is<SyncEvent>(e =>
                    e.EventId == "e2e-redis-001" &&
                    e.Type == SyncEventType.LibrarySync &&
                    e.LibraryKey == "lib-e2e"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task MultipleEvents_AllProcessed()
    {
        // Arrange
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();
        var serverMock = new Mock<IServer>();

        redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);
        redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Object);

        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = "5000" };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        var redisStore = new RedisSyncEventStore(redisMock.Object, config);

        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        var events = new[]
        {
            new SyncEvent("e2e-multi-1", SyncEventType.FullSync, "lib-1", null, null, null, "e2e", DateTime.UtcNow),
            new SyncEvent("e2e-multi-2", SyncEventType.SeriesSync, null, "ser-1", null, null, "e2e", DateTime.UtcNow),
            new SyncEvent("e2e-multi-3", SyncEventType.EpisodeSync, null, null, "ep-1", null, "e2e", DateTime.UtcNow),
        };

        // First call returns all 3 events (Redis list stores them as a stack via RightPush)
        var eventJsons = events.Select(e =>
            System.Text.Json.JsonSerializer.Serialize(e, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
            })).ToList();

        // Order: Last Pushed is First Popped (Redis RPUSH/LPOP = stack)
        dbMock.SetupSequence(d => d.ListLeftPopAsync(
                "sync:events",
                (long)TimeSpan.FromSeconds(5).TotalMilliseconds,
                CommandFlags.None))
            .ReturnsAsync(new RedisValue[] { (RedisValue)eventJsons[2] })
            .ReturnsAsync(new RedisValue[] { (RedisValue)eventJsons[1] })
            .ReturnsAsync(new RedisValue[] { (RedisValue)eventJsons[0] })
            .ReturnsAsync((StackExchange.Redis.RedisValue[])null);

        dbMock.Setup(d => d.ListLengthAsync("sync:events", default)).ReturnsAsync(0L);

        var worker = new DbSyncWorker(loggerMock.Object, redisStore, processorMock.Object);

        // Act
        var workerTask = worker.StartAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        foreach (var evt in events)
            await redisStore.PushAsync(evt, cts.Token);

        await Task.Delay(400, cts.Token);

        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — all 3 events processed
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "e2e-multi-1"), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "e2e-multi-2"), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "e2e-multi-3"), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task WorkerStopsGracefully_OnCancellation()
    {
        // Arrange
        var redisMock = new Mock<IConnectionMultiplexer>();
        var dbMock = new Mock<IDatabase>();
        var serverMock = new Mock<IServer>();

        redisMock.Setup(r => r.GetDatabase()).Returns(dbMock.Object);
        redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(serverMock.Object);

        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = "5000" };
        var config = new ConfigurationBuilder().AddInMemoryCollection(dict).Build();
        var redisStore = new RedisSyncEventStore(redisMock.Object, config);

        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        dbMock.Setup(d => d.ListLeftPopAsync(It.IsAny<RedisKey>(), It.IsAny<long>(), It.IsAny<CommandFlags>()))
            .ReturnsAsync((StackExchange.Redis.RedisValue[]?)null);

        var worker = new DbSyncWorker(loggerMock.Object, redisStore, processorMock.Object);

        // Act
        var workerTask = worker.StartAsync(cts.Token);

        // Wait for start log
        await Task.Delay(100, cts.Token);

        cts.Cancel();
        await workerTask;

        // Assert — logged start and stop
        loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains("iniciado")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        loggerMock.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains("encerrado")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);

        // Processor never called (queue empty)
        processorMock.Verify(
            x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
