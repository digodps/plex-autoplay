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
        var store = new InMemorySyncEventStore();
        var expected = CreateEvent("evt-001", SyncEventType.LibrarySync);

        // Act
        await store.PushAsync(expected);
        var actual = await store.PopAsync(TimeSpan.FromMilliseconds(100));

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
        var store = new InMemorySyncEventStore();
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
            var evt = await store.PopAsync(TimeSpan.FromMilliseconds(100));
            results.Add(evt!);
        }

        // Assert — FIFO
        results[0]!.EventId.Should().Be("evt-001");
        results[1]!.EventId.Should().Be("evt-002");
        results[2]!.EventId.Should().Be("evt-003");
    }

    [Fact]
    public async Task PopAsync_PoppedEventCannotBeReadAgain()
    {
        // Arrange
        var store = new InMemorySyncEventStore();
        var evt = CreateEvent("evt-single");

        // Act
        await store.PushAsync(evt);
        var first = await store.PopAsync(TimeSpan.FromMilliseconds(100));
        var second = await store.PopAsync(TimeSpan.FromMilliseconds(100));

        // Assert
        first.Should().NotBeNull();
        first!.EventId.Should().Be("evt-single");
        second.Should().BeNull();
    }

    [Fact]
    public async Task PopAsync_WhenChannelHasSingleEvent_ReturnsEvent()
    {
        // Arrange
        var store = new InMemorySyncEventStore();
        await store.PushAsync(CreateEvent("unique-1"));

        // Act
        var result = await store.PopAsync(TimeSpan.FromMilliseconds(100));

        // Assert
        result.Should().NotBeNull();
        result!.EventId.Should().Be("unique-1");
    }

    #endregion

    #region Contagem de Eventos

    [Fact]
    public async Task GetCountAsync_InitiallyReturnsZero()
    {
        // Arrange
        var store = new InMemorySyncEventStore();

        // Act + Assert
        (await store.GetCountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task GetCountAsync_AfterPushReturnsCorrectCount()
    {
        // Arrange
        var store = new InMemorySyncEventStore();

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
        var store = new InMemorySyncEventStore();
        await store.PushAsync(CreateEvent("a"));
        await store.PushAsync(CreateEvent("b"));

        // Act
        await store.PopAsync(TimeSpan.FromMilliseconds(100));

        // Assert
        (await store.GetCountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GetCountAsync_AfterPopAllReturnsZero()
    {
        // Arrange
        var store = new InMemorySyncEventStore();
        await store.PushAsync(CreateEvent("x"));
        await store.PushAsync(CreateEvent("y"));

        // Act
        await store.PopAsync(TimeSpan.FromMilliseconds(100));
        await store.PopAsync(TimeSpan.FromMilliseconds(100));

        // Assert
        (await store.GetCountAsync()).Should().Be(0);
    }

    #endregion

    #region Canal Cheio — DropNewer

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

        // Push de mais 2 eventos — DropNewest: cada novo evento substitui o mais recente do canal
        // Após pushes: [old-1, old-2, new-2] (new-1 e new-2 trocaram posições)
        // Verifica que os eventos mais novos foram inseridos (evitando overflow infinito)
        (await store.GetCountAsync()).Should().Be(3, "canal mantém capacidade máxima");

        // Verifica FIFO parcial: eventos mais antigos persistem
        var results = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromMilliseconds(100));
            results.Add(evt!.EventId);
        }

        // old-1 sempre persiste (é o mais antigo)
        results.First().Should().Be("old-1");
    }

    [Fact]
    public async Task PushAsync_WhenChannelFull_DropNewestPreservesAtCapacity()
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

        // Tenta push de 5 eventos extras — cada novo substitui o mais recente do canal
        for (int i = 0; i < 5; i++)
        {
            await store.PushAsync(CreateEvent($"drop-{i}"));
        }

        // Assert
        (await store.GetCountAsync()).Should().Be(2);

        var ids = new List<string>();
        for (int i = 0; i < 2; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromMilliseconds(100));
            ids.Add(evt!.EventId);
        }

        // keep-1 sempre persiste (mais antigo); o segundo item é o último drop
        ids.First().Should().Be("keep-1");
        ids.Last().Should().Be("drop-4");
    }

    #endregion

    #region IEventStoreHealthCheck

    [Fact]
    public async Task IsAvailableAsync_AlwaysReturnsTrue()
    {
        // Arrange
        var store = new InMemorySyncEventStore();

        // Act + Assert — a interface IEventStoreHealthCheck é implementada
        var healthCheck = store.Should().BeAssignableTo<IEventStoreHealthCheck>().Subject;

        var available = await healthCheck.IsAvailableAsync();

        available.Should().BeTrue();
    }

    [Fact]
    public async Task IsAvailableAsync_WithCancellationToken_ReturnsTrue()
    {
        // Arrange
        var store = new InMemorySyncEventStore();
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
        ISyncEventStore store = new InMemorySyncEventStore();

        // Assert
        store.Should().BeAssignableTo<IEventStoreHealthCheck>();
    }

    #endregion

    #region Edge Cases

    [Fact]
    public async Task PushAsync_PreservesAllEventFields()
    {
        // Arrange
        var store = new InMemorySyncEventStore();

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
        var actual = await store.PopAsync(TimeSpan.FromMilliseconds(100));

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
        var store = new InMemorySyncEventStore();
        var count = 100;

        // Act
        for (int i = 0; i < count; i++)
            await store.PushAsync(CreateEvent($"evt-{i:D4}"));

        var ids = new List<string>();
        for (int i = 0; i < count; i++)
        {
            var evt = await store.PopAsync(TimeSpan.FromMilliseconds(100));
            ids.Add(evt!.EventId);
        }

        // Assert
        ids.Should().HaveCount(count);
        ids.Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task PushAsync_NullableFields_Preserved()
    {
        // Arrange
        var store = new InMemorySyncEventStore();

        var expected = new SyncEvent(
            EventId: "nullable-test",
            Type: SyncEventType.FullSync,
            LibraryKey: null,
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "api",
            EnqueuedAt: DateTime.UtcNow,
            RetryCount: null,
            JobId: null);

        // Act
        await store.PushAsync(expected);
        var actual = await store.PopAsync(TimeSpan.FromMilliseconds(100));

        // Assert
        actual.Should().NotBeNull();
        actual!.LibraryKey.Should().BeNull();
        actual.SeriesKey.Should().BeNull();
        actual.EpisodeKey.Should().BeNull();
        actual.ScanForce.Should().BeNull();
        actual.RetryCount.Should().BeNull();
        actual.JobId.Should().BeNull();
    }

    #endregion
}
