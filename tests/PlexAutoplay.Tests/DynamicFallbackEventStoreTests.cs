namespace PlexAutoplay.Tests;

using FluentAssertions;
using Moq;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Cache;

public class DynamicFallbackEventStoreTests
{
    private readonly Mock<RedisSyncEventStore> _redisMock;
    private readonly Mock<InMemorySyncEventStore> _inMemoryMock;
    private readonly Mock<IEventStoreHealthCheck> _healthCheckMock;
    private readonly SyncEvent _testEvent;

    public DynamicFallbackEventStoreTests()
    {
        _redisMock = new Mock<RedisSyncEventStore>(MockBehavior.Strict,
            new object[] { null!, null! }); // Constructor args unused — we mock the class
        _inMemoryMock = new Mock<InMemorySyncEventStore>(MockBehavior.Strict);
        _healthCheckMock = new Mock<IEventStoreHealthCheck>();

        _testEvent = new SyncEvent(
            "test-event-id",
            SyncEventType.FullSync,
            "library-1",
            null, null, null,
            "manual",
            DateTime.UtcNow);
    }

    private DynamicFallbackEventStore CreateStore(bool redisAvailable = true)
    {
        _healthCheckMock
            .Setup(h => h.IsAvailableAsync(default))
            .ReturnsAsync(redisAvailable);

        return new DynamicFallbackEventStore(
            _redisMock.Object,
            _inMemoryMock.Object,
            _healthCheckMock.Object);
    }

    [Fact]
    public async Task PushAsync_UsesRedis_WhenRedisIsOk()
    {
        var store = CreateStore(redisAvailable: true);

        await store.PushAsync(_testEvent);

        _redisMock.Verify(r => r.PushAsync(_testEvent, default), Times.Once);
        _inMemoryMock.Verify(m => m.PushAsync(It.IsAny<SyncEvent>(), default), Times.Never);
    }

    [Fact]
    public async Task PushAsync_SwitchesToInMemory_WhenRedisThrows()
    {
        _redisMock
            .Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), default))
            .ThrowsAsync(new Exception("Redis is down"));

        var store = CreateStore(redisAvailable: true);

        await store.PushAsync(_testEvent);

        // Should have tried Redis first, then switched to InMemory
        _redisMock.Verify(r => r.PushAsync(_testEvent, default), Times.Once);
        _inMemoryMock.Verify(m => m.PushAsync(_testEvent, default), Times.Once);
    }

    [Fact]
    public async Task PushAsync_UsesInMemory_WhenAlreadySwitched()
    {
        // First push fails — triggers switch
        _redisMock
            .Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), default))
            .ThrowsAsync(new Exception("Redis down"));

        var store = CreateStore(redisAvailable: true);

        await store.PushAsync(_testEvent); // This should trigger the switch

        // Now Redis fails again — should still go to InMemory (no second switch needed)
        _redisMock.Invocations.Clear();
        await store.PushAsync(_testEvent);

        _redisMock.Verify(r => r.PushAsync(It.IsAny<SyncEvent>(), default), Times.Once); // Only the first call
        _inMemoryMock.Verify(m => m.PushAsync(_testEvent, default), Times.Exactly(2));
    }

    [Fact]
    public async Task PopAsync_UsesRedis_WhenRedisIsHealthy()
    {
        var expectedEvent = new SyncEvent(
            "redis-popped-event",
            SyncEventType.LibrarySync,
            "lib-1",
            null, null, null,
            "file",
            DateTime.UtcNow);

        _redisMock
            .Setup(r => r.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync(expectedEvent);

        var store = CreateStore(redisAvailable: true);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().BeSameAs(expectedEvent);
        _redisMock.Verify(r => r.PopAsync(TimeSpan.FromSeconds(5), default), Times.Once);
        _inMemoryMock.Verify(m => m.PopAsync(It.IsAny<TimeSpan>(), default), Times.Never);
    }

    [Fact]
    public async Task PopAsync_SwitchesToInMemory_WhenHealthCheckReturnsFalse()
    {
        var inMemoryEvent = new SyncEvent(
            "inmemory-popped-event",
            SyncEventType.EpisodeSync,
            null, "series-1", "ep-1", null,
            "websocket",
            DateTime.UtcNow);

        // Health check says Redis is unavailable
        _healthCheckMock
            .Setup(h => h.IsAvailableAsync(default))
            .ReturnsAsync(false);

        _inMemoryMock
            .Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync(inMemoryEvent);

        var store = CreateStore(redisAvailable: true);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().BeSameAs(inMemoryEvent);
        _redisMock.Verify(r => r.PopAsync(It.IsAny<TimeSpan>(), default), Times.Never);
        _inMemoryMock.Verify(m => m.PopAsync(TimeSpan.FromSeconds(5), default), Times.Once);
    }

    [Fact]
    public async Task PopAsync_SwitchesToInMemory_WhenRedisThrows()
    {
        var inMemoryEvent = new SyncEvent(
            "fallback-popped-event",
            SyncEventType.SeriesSync,
            null, "s-1", null, null,
            "api",
            DateTime.UtcNow);

        _redisMock
            .Setup(r => r.PopAsync(It.IsAny<TimeSpan>(), default))
            .ThrowsAsync(new Exception("Redis connection lost"));

        _inMemoryMock
            .Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync(inMemoryEvent);

        var store = CreateStore(redisAvailable: true);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().BeSameAs(inMemoryEvent);
        _redisMock.Verify(r => r.PopAsync(TimeSpan.FromSeconds(5), default), Times.Once);
        _inMemoryMock.Verify(m => m.PopAsync(TimeSpan.FromSeconds(5), default), Times.Once);
    }

    [Fact]
    public async Task PopAsync_AutoSwitches_WhenRedisCascadesAfterSuccessfulPop()
    {
        var firstEvent = new SyncEvent(
            "first-event",
            SyncEventType.FullSync,
            null, null, null, null,
            "manual",
            DateTime.UtcNow);

        var secondEvent = new SyncEvent(
            "second-event",
            SyncEventType.LibrarySync,
            "lib-2",
            null, null, null,
            "file",
            DateTime.UtcNow);

        // First pop succeeds via Redis
        _redisMock
            .SetupSequence(r => r.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync(firstEvent)
            .ThrowsAsync(new Exception("Redis went down during runtime"));

        // After switch, InMemory serves events
        _inMemoryMock
            .Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync(secondEvent);

        var store = CreateStore(redisAvailable: true);

        // First pop — Redis works fine
        var result1 = await store.PopAsync(TimeSpan.FromSeconds(5));
        result1.Should().BeSameAs(firstEvent);

        // Second pop — Redis throws, triggers switch to InMemory
        var result2 = await store.PopAsync(TimeSpan.FromSeconds(5));
        result2.Should().BeSameAs(secondEvent);

        _redisMock.Verify(
            r => r.PopAsync(TimeSpan.FromSeconds(5), default),
            Times.Exactly(2));
        _inMemoryMock.Verify(
            m => m.PopAsync(TimeSpan.FromSeconds(5), default),
            Times.Once);
    }

    [Fact]
    public async Task GetCountAsync_DelegatesToRedis_WhenUsingRedis()
    {
        _redisMock
            .Setup(r => r.GetCountAsync(default))
            .ReturnsAsync(42);

        var store = CreateStore(redisAvailable: true);

        var count = await store.GetCountAsync();

        count.Should().Be(42);
        _redisMock.Verify(r => r.GetCountAsync(default), Times.Once);
        _inMemoryMock.Verify(m => m.GetCountAsync(default), Times.Never);
    }

    [Fact]
    public async Task GetCountAsync_DelegatesToInMemory_WhenAfterSwitch()
    {
        // First push fails to trigger switch
        _redisMock
            .Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), default))
            .ThrowsAsync(new Exception("Redis down"));

        _inMemoryMock
            .Setup(m => m.GetCountAsync(default))
            .ReturnsAsync(17);

        var store = CreateStore(redisAvailable: true);

        // Trigger the switch via a failed push
        await store.PushAsync(_testEvent);

        // Now GetCountAsync should delegate to InMemory
        var count = await store.GetCountAsync();

        count.Should().Be(17);
        _inMemoryMock.Verify(m => m.GetCountAsync(default), Times.Once);
        _redisMock.Verify(r => r.GetCountAsync(default), Times.Never);
    }

    [Fact]
    public async Task PopAsync_ReturnsNullFromInMemory_WhenInMemoryIsEmpty()
    {
        _healthCheckMock
            .Setup(h => h.IsAvailableAsync(default))
            .ReturnsAsync(false);

        _inMemoryMock
            .Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync((SyncEvent?)null);

        var store = CreateStore(redisAvailable: true);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().BeNull();
        _inMemoryMock.Verify(m => m.PopAsync(TimeSpan.FromSeconds(5), default), Times.Once);
    }

    [Fact]
    public async Task PopAsync_HealthCheckSkipped_WhenAlreadyUsingInMemory()
    {
        var inMemoryEvent = new SyncEvent(
            "delayed-event",
            SyncEventType.FullSync,
            null, null, null, null,
            "manual",
            DateTime.UtcNow);

        // Trigger switch first
        _redisMock
            .Setup(r => r.PushAsync(It.IsAny<SyncEvent>(), default))
            .ThrowsAsync(new Exception("Redis down"));

        _inMemoryMock
            .Setup(m => m.PopAsync(It.IsAny<TimeSpan>(), default))
            .ReturnsAsync(inMemoryEvent);

        var store = CreateStore(redisAvailable: true);

        // Trigger switch
        await store.PushAsync(_testEvent);

        // Pop — health check should NOT be called because _usingRedis is false
        _healthCheckMock.Setup(h => h.IsAvailableAsync(default)).ReturnsAsync(true);

        var result = await store.PopAsync(TimeSpan.FromSeconds(5));

        result.Should().BeSameAs(inMemoryEvent);
        _healthCheckMock.Verify(h => h.IsAvailableAsync(default), Times.Never);
    }
}
