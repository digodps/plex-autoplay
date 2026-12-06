namespace PlexAutoplay.Tests;

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Cache;
using StackExchange.Redis;

public class RedisSyncEventStoreTests
{
    private readonly Mock<IConnectionMultiplexer> _redisMock;
    private readonly Mock<IDatabase> _dbMock;
    private readonly Mock<IConfiguration> _configMock;
    private readonly Mock<IServer> _serverMock;

    public RedisSyncEventStoreTests()
    {
        _redisMock = new Mock<IConnectionMultiplexer>();
        _dbMock = new Mock<IDatabase>();
        _configMock = new Mock<IConfiguration>();
        _serverMock = new Mock<IServer>();

        _redisMock.Setup(r => r.GetDatabase()).Returns(_dbMock.Object);
        _redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[] { new DnsEndPoint("localhost", 6379) });
        _redisMock.Setup(r => r.GetServer(It.IsAny<EndPoint>())).Returns(_serverMock.Object);
    }
    private RedisSyncEventStore CreateStore(int maxQueueSize = 5000)
    {
        var dict = new Dictionary<string, string> { ["RedisQueueMaxSize"] = maxQueueSize.ToString() };
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(dict)
            .Build();
        return new RedisSyncEventStore(_redisMock.Object, config);
    }

    }

    [Fact]
    public async Task PushAsync_SerializesAndPushesToRight()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            "test-event-id",
            SyncEventType.FullSync,
            "library-1",
            null, null, null,
            "manual",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        await store.PushAsync(@event);

        _dbMock.Verify(
            d => d.ListRightPushAsync(
                "sync:events",
                It.Is<RedisValue>(v => v.ToString().Contains("test-event-id")),
                default),
            Times.Once);
    }

    [Fact]
    public async Task PushAsync_EvictsOldestWhenQueueFull()
    {
        var store = CreateStore(maxQueueSize: 2);
        var @event = new SyncEvent(
            "new-event",
            SyncEventType.LibrarySync,
            "lib-1",
            null, null, null,
            "manual",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(2L);
        _dbMock.Setup(d => d.ListLeftPopAsync("sync:events", default))
               .ReturnsAsync((RedisValue)"oldest-event-json");
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(2L);

        await store.PushAsync(@event);

        _dbMock.Verify(d => d.ListLeftPopAsync("sync:events", default), Times.Once);
        _dbMock.Verify(
            d => d.ListRightPushAsync(
                "sync:events",
                It.Is<RedisValue>(v => v.ToString().Contains("new-event")),
                default),
            Times.Once);
    }

    [Fact]
    public async Task PushAsync_DoesNotEvictWhenQueueNotFull()
    {
        var store = CreateStore(maxQueueSize: 5000);
        var @event = new SyncEvent(
            "event-1",
            SyncEventType.SeriesSync,
            null, null, null, null,
            "api",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(3L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(4L);

        await store.PushAsync(@event);

        _dbMock.Verify(d => d.ListLeftPopAsync("sync:events", default), Times.Never);
    }

    [Fact]
    public async Task PopAsync_DeserializesEvent()
    {
        var store = CreateStore();
        var json = @"{""EventId"":""pop-test-id"",""Type"":""EpisodeSync"",""LibraryKey"":null,""SeriesKey"":null,""EpisodeKey"":null,""ScanForce"":null,""Trigger"":""file"",""EnqueuedAt"":""2026-01-01T00:00:00Z"",""RetryCount"":null,""JobId"":null}";

        var resultValue = new RedisValue[] { (RedisValue)json };
        _dbMock.Setup(d => d.ListLeftPopAsync("sync:events", (long)TimeSpan.FromSeconds(5).TotalMilliseconds, CommandFlags.None))
               .ReturnsAsync((RedisValue[])resultValue);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().NotBeNull();
        result!.EventId.Should().Be("pop-test-id");
        result.Type.Should().Be(SyncEventType.EpisodeSync);
        result.Trigger.Should().Be("file");
    }

    [Fact]
    public async Task PopAsync_ReturnsNullWhenEmpty()
    {
        var store = CreateStore();
        _dbMock.Setup(d => d.ListLeftPopAsync("sync:events", (long)TimeSpan.FromSeconds(5).TotalMilliseconds, CommandFlags.None))
               .ReturnsAsync((RedisValue[]?)null);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().BeNull();
    }

    [Fact]
    public async Task PopAsync_AppliesTimeout()
    {
        var store = CreateStore();
        var timeout = TimeSpan.FromSeconds(10);
        _dbMock.Setup(d => d.ListLeftPopAsync("sync:events", (long)timeout.TotalMilliseconds, CommandFlags.None))
               .ReturnsAsync((RedisValue[]?)null);

        await store.PopAsync(timeout);

        _dbMock.Verify(
            d => d.ListLeftPopAsync("sync:events", (long)timeout.TotalMilliseconds, CommandFlags.None),
            Times.Once);
    }

    [Fact]
    public async Task GetCountAsync_ReturnsListLength()
    {
        var store = CreateStore();
        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(42L);

        var count = await store.GetCountAsync();

        count.Should().Be(42);
    }

    [Fact]
    public async Task IsAvailableAsync_ReturnsTrue_WhenServerPings()
    {
        var store = CreateStore();
        _serverMock.Setup(s => s.PingAsync(default))
                   .Returns(Task.FromResult(TimeSpan.Zero));

        var available = await store.IsAvailableAsync();

        available.Should().BeTrue();
    }

    [Fact]
    public async Task IsAvailableAsync_ReturnsFalse_WhenPingFails()
    {
        var store = CreateStore();
        _serverMock.Setup(s => s.PingAsync(default))
                   .ThrowsAsync(new Exception("Connection lost"));

        var available = await store.IsAvailableAsync();

        available.Should().BeFalse();
    }

    [Fact]
    public void ValidateEventFields_ThrowsWhenEventIdTooLong()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            new string('x', 65),
            SyncEventType.FullSync,
            null, null, null, null,
            "manual",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().ThrowAsync<ArgumentException>()
           .WithParameterName("EventId");
    }

    [Fact]
    public void ValidateEventFields_ThrowsWhenTriggerTooLong()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            "valid-id",
            SyncEventType.LibrarySync,
            null, null, null, null,
            new string('x', 33),
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().ThrowAsync<ArgumentException>()
           .WithParameterName("Trigger");
    }

    [Fact]
    public void ValidateEventFields_ThrowsWhenLibraryKeyTooLong()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            "valid-id",
            SyncEventType.FullSync,
            new string('x', 129),
            null, null, null,
            "manual",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().ThrowAsync<ArgumentException>()
           .WithParameterName("LibraryKey");
    }

    [Fact]
    public void ValidateEventFields_ThrowsWhenSeriesKeyTooLong()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            "valid-id",
            SyncEventType.SeriesSync,
            null, new string('x', 129), null, null,
            "manual",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().ThrowAsync<ArgumentException>()
           .WithParameterName("SeriesKey");
    }

    [Fact]
    public void ValidateEventFields_ThrowsWhenEpisodeKeyTooLong()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            "valid-id",
            SyncEventType.EpisodeSync,
            null, null, new string('x', 129), null,
            "manual",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().ThrowAsync<ArgumentException>()
           .WithParameterName("EpisodeKey");
    }

    [Fact]
    public void ValidateEventFields_ThrowsWhenJobIdTooLong()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            "valid-id",
            SyncEventType.FullSync,
            null, null, null, null,
            "manual",
            DateTime.UtcNow,
            JobId: new string('x', 129));

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().ThrowAsync<ArgumentException>()
           .WithParameterName("JobId");
    }

    [Fact]
    public void ValidateEventFields_PassesWithMaxLengthValues()
    {
        var store = CreateStore();
        var @event = new SyncEvent(
            new string('x', 64),
            SyncEventType.FullSync,
            new string('x', 128),
            new string('x', 128),
            new string('x', 128),
            null,
            new string('x', 32),
            DateTime.UtcNow,
            JobId: new string('y', 128));

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(0L);
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(1L);

        var act = () => store.PushAsync(@event);
        act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task IsAvailableAsync_ReturnsFalse_WhenNoEndpoints()
    {
        _redisMock.Setup(r => r.GetEndPoints()).Returns(new EndPoint[0]);
        var store = CreateStore();

        var available = await store.IsAvailableAsync();

        available.Should().BeFalse();
    }

    [Fact]
    public async Task PushAsync_UsesRedisQueueMaxSizeConfig()
    {
        var store = CreateStore(maxQueueSize: 100);
        var @event = new SyncEvent(
            "event-1",
            SyncEventType.FullSync,
            null, null, null, null,
            "api",
            DateTime.UtcNow);

        _dbMock.Setup(d => d.ListLengthAsync("sync:events", default))
               .ReturnsAsync(100L);
        _dbMock.Setup(d => d.ListLeftPopAsync("sync:events", default))
               .ReturnsAsync((RedisValue)"oldest");
        _dbMock.Setup(d => d.ListRightPushAsync("sync:events", It.IsAny<RedisValue>(), default))
               .ReturnsAsync(100L);

        await store.PushAsync(@event);

        _dbMock.Verify(d => d.ListLeftPopAsync("sync:events", default), Times.Once);
    }
}
