namespace PlexAutoplay.Tests;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using FluentAssertions;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Cache;

public class InMemorySyncEventStoreTests
{
    private static SyncEvent CreateEvent(string eventId, SyncEventType type = SyncEventType.FullSync)
        => new(eventId, type, null, null, null, null, "test", DateTime.UtcNow);

    #region Push e Pop

    [Fact]
    public async Task PushAsync_ThenPopAsync_ReturnsSameEvent()
    {
        // Arrange
        var store = CreateStore();
        var expected = CreateEvent("evt-001", SyncEventType.LibrarySync);

        // Act
        await store.PushAsync(expected);
        var actual = await store.PopAsync(TimeSpan.FromSeconds(1));

        // Assert
        actual.Should().NotBeNull();
        actual!.EventId.Should().Be("evt-001");
        actual.Type.Should().Be(SyncEventType.LibrarySync);
        actual.Trigger.Should().Be("test");
    }

    [Fact]
    public async Task PushAsync_MultipleEvents_PopsInFifoOrder()
    {
        // Arrange
        var store = CreateStore();
        var events = new[]
        {
            CreateEvent("evt-001", SyncEventType.FullSync),
            CreateEvent("evt-002", SyncEventType.LibrarySync),
            CreateEvent("evt-003", SyncEventType.SeriesSync),
        };

        // Act
        foreach (var e in events)
            await store.PushAsync(e);

        var results = new List<SyncEvent>();
        for (var i = 0; i < 3; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromSeconds(1));
            results.Add(evt!);
        }

        // Assert — FIFO
        results[0]!.EventId.Should().Be("evt-001");
        results[1]!.EventId.Should().Be("evt-002");
        results[2]!.EventId.Should().Be("evt-003");
    }

    [Fact]
    public async Task PopAsync_WhenEmpty_WithTimeout_ReturnsNull()
    {
        // Arrange
        var store = CreateStore();

        // Act
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await store.PopAsync(TimeSpan.FromMilliseconds(200));
        sw.Stop();

        // Assert
        result.Should().BeNull();
        sw.Elapsed.Should().BeCloseTo(TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(150));
    }

    [Fact]
    public async Task PopAsync_WithZeroTimeout_ReturnsNullImmediately()
    {
        // Arrange
        var store = CreateStore();

        // Act
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var result = await store.PopAsync(TimeSpan.Zero);
        sw.Stop();

        // Assert
        result.Should().BeNull();
        sw.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public async Task PopAsync_PoppedEventCannotBeReadAgain()
    {
        // Arrange
        var store = CreateStore();
        var evt = CreateEvent("evt-single");

        // Act
        await store.PushAsync(evt);
        var first = await store.PopAsync(TimeSpan.FromSeconds(1));
        var second = await store.PopAsync(TimeSpan.FromSeconds(1));

        // Assert
        first.Should().NotBeNull();
        first!.EventId.Should().Be("evt-single");
        second.Should().BeNull();
    }

    #endregion

    #region Contagem de Eventos

    [Fact]
    public async Task GetCountAsync_InitiallyReturnsZero()
    {
        // Arrange
        var store = CreateStore();

        // Act + Assert
        (await store.GetCountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GetCountAsync_AfterPushReturnsCorrectCount()
    {
        // Arrange
        var store = CreateStore();

        // Act
        await store.PushAsync(CreateEvent("a"));
        await store.PushAsync(CreateEvent("b"));
        await store.PushAsync(CreateEvent("c"));

        // Assert
        (await store.GetCountAsync()).Should().Be(3);
    }

    [Fact]
    public async Task GetCountAsync_AfterPopDecrementsCount()
    {
        // Arrange
        var store = CreateStore();
        await store.PushAsync(CreateEvent("a"));
        await store.PushAsync(CreateEvent("b"));

        // Act
        await store.PopAsync(TimeSpan.FromSeconds(1));

        // Assert
        (await store.GetCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GetCountAsync_AfterPopAllReturnsZero()
    {
        // Arrange
        var store = CreateStore();
        await store.PushAsync(CreateEvent("x"));
        await store.PushAsync(CreateEvent("y"));

        // Act
        await store.PopAsync(TimeSpan.FromSeconds(1));
        await store.PopAsync(TimeSpan.FromSeconds(1));

        // Assert
        (await store.GetCountAsync()).Should().Be(0);
    }

    #endregion

    #region Canal Cheio — DropNewest

    [Fact]
    public async Task PushAsync_WhenChannelFull_DropNewestDiscardsNewest()
    {
        // Arrange — canal com capacidade de 3
        var channel = Channel.CreateBounded<SyncEvent>(new BoundedChannelOptions(3)
        {
            FullMode = BoundedChannelFullMode.DropNewest,
            SingleWriter = false,
            SingleReader = false
        });

        var store = new InMemorySyncEventStore(channel);

        // Enche o canal com 3 eventos
        await store.PushAsync(CreateEvent("old-1"));
        await store.PushAsync(CreateEvent("old-2"));
        await store.PushAsync(CreateEvent("old-3"));
        (await store.GetCountAsync()).Should().Be(3);

        // Push de mais 2 eventos — os 2 mais novos devem ser descartados
        await store.PushAsync(CreateEvent("new-1"));
        await store.PushAsync(CreateEvent("new-2"));

        // Assert — apenas os 3 originais permanecem (novos foram dropados)
        (await store.GetCountAsync()).Should().Be(3);

        // Verifica FIFO: os eventos lidos devem ser os originais
        var results = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromSeconds(1));
            results.Add(evt!.EventId);
        }

        results.Should().Equal("old-1", "old-2", "old-3");
    }

    [Fact]
    public async Task PushAsync_WhenChannelFull_DropNewestPreservesOlderOverNewer()
    {
        // Arrange — canal com capacidade de 2
        var channel = Channel.CreateBounded<SyncEvent>(new BoundedChannelOptions(2)
        {
            FullMode = BoundedChannelFullMode.DropNewest,
            SingleWriter = false,
            SingleReader = false
        });

        var store = new InMemorySyncEventStore(channel);

        // Enche o canal
        await store.PushAsync(CreateEvent("keep-1"));
        await store.PushAsync(CreateEvent("keep-2"));

        // Tenta push de 5 eventos extras — todos devem ser dropados
        for (int i = 0; i < 5; i++)
        {
            await store.PushAsync(CreateEvent($"drop-{i}"));
        }

        // Assert
        (await store.GetCountAsync()).Should().Be(2);

        var ids = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromSeconds(1));
            ids.Add(evt!.EventId);
        }

        ids.Should().Equal("keep-1", "keep-2");
    }

    #endregion

    #region IEventStoreHealthCheck

    [Fact]
    public async Task IsAvailableAsync_AlwaysReturnsTrue()
    {
        // Arrange
        var store = CreateStore();

        // Act + Assert — a interface IEventStoreHealthCheck é implementada
        var healthCheck = store.Should().BeAssignableTo<IEventStoreHealthCheck>().Subject;

        var available = await healthCheck.IsAvailableAsync();

        available.Should().BeTrue();
    }

    [Fact]
    public async Task IsAvailableAsync_WithCancellationToken_ReturnsTrue()
    {
        // Arrange
        var store = CreateStore();
        using var cts = new CancellationTokenSource();

        // Act + Assert
        var healthCheck = store.Should().BeAssignableTo<IEventStoreHealthCheck>().Subject;
        var available = await healthCheck.IsAvailableAsync(cts.Token);

        available.Should().BeTrue();
    }

    [Fact]
    public async Task IsAvailableAsync_ImplementsInterface()
    {
        // Arrange
        ISyncEventStore store = CreateStore();

        // Assert
        store.Should().BeAssignableTo<IEventStoreHealthCheck>();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task PushAsync_PreservesAllEventFields()
    {
        // Arrange
        var store = CreateStore();

        var expected = new SyncEvent(
            EventId: "evt-fields",
            Type: SyncEventType.EpisodeSync,
            LibraryKey: "lib-123",
            SeriesKey: "series-456",
            EpisodeKey: "ep-789",
            ScanForce: ScanForceMode.ForceAll,
            Trigger: "file-watcher",
            EnqueuedAt: new DateTime(2025, 1, 15, 10, 30, 0, DateTimeKind.Utc),
            RetryCount: 2,
            JobId: "job-999");

        // Act
        await store.PushAsync(expected);
        var actual = await store.PopAsync(TimeSpan.FromSeconds(1));

        // Assert
        actual.Should().NotBeNull();
        actual!.EventId.Should().Be("evt-fields");
        actual.Type.Should().Be(SyncEventType.EpisodeSync);
        actual.LibraryKey.Should().Be("lib-123");
        actual.SeriesKey.Should().Be("series-456");
        actual.EpisodeKey.Should().Be("ep-789");
        actual.ScanForce.Should().Be(ScanForceMode.ForceAll);
        actual.Trigger.Should().Be("file-watcher");
        actual.EnqueuedAt.Should().Be(new DateTime(2025, 1, 15, 10, 30, 0, DateTimeKind.Utc));
        actual.RetryCount.Should().Be(2);
        actual.JobId.Should().Be("job-999");
    }

    [Fact]
    public async Task PushAsync_ManyEvents_PopsAllInOrder()
    {
        // Arrange
        var store = CreateStore();
        var count = 100;

        // Act
        for (int i = 0; i < count; i++)
            await store.PushAsync(CreateEvent($"evt-{i:D4}"));

        var ids = new List<string>();
        for (int i = 0; i < count; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromSeconds(1));
            ids.Add(evt!.EventId);
        }

        // Assert
        ids.Should().HaveCount(count);
        ids.Should().BeInAscendingOrder();
    }

    #endregion

    private static InMemorySyncEventStore CreateStore(Channel<SyncEvent>? channel = null)
        => channel is not null
            ? new InMemorySyncEventStore(channel)
            : new InMemorySyncEventStore();
}
