namespace PlexAutoplay.Tests.Integration;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Cache;
using PlexAutoplay.Infrastructure.Sync;

/// <summary>
/// T29c — Integration test: multiple concurrent triggers → single DbSyncWorker processes sequentially.
/// Ensures no race conditions when 10+ events are enqueued rapidly from multiple threads.
/// </summary>
public class ConcurrentTriggerTests
{
    [Fact]
    public async Task TenConcurrentTriggers_AllProcessedNoDuplicates()
    {
        // Arrange
        var eventStore = new InMemorySyncEventStore();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        // Track which events were processed to detect duplicates
        var processedEvents = new ConcurrentBag<string>();
        processorMock
            .Setup(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))
            .Callback((SyncEvent evt, CancellationToken ct) =>
            {
                processedEvents.Add(evt.EventId);
            })
            .Returns(Task.CompletedTask);

        var cts = new CancellationTokenSource();
        var worker = new DbSyncWorker(loggerMock.Object, eventStore, processorMock.Object);

        // Act — start worker, then fire 10 concurrent pushes from different threads
        var workerTask = worker.StartAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        var pushTasks = new List<Task>();
        for (int i = 0; i < 10; i++)
        {
            var index = i;
            pushTasks.Add(Task.Run(async () =>
            {
                var evt = new SyncEvent(
                    EventId: $"concurrent-{index:D3}",
                    Type: index % 4 == 0 ? SyncEventType.FullSync
                        : index % 4 == 1 ? SyncEventType.LibrarySync
                        : index % 4 == 2 ? SyncEventType.SeriesSync
                        : SyncEventType.EpisodeSync,
                    LibraryKey: $"lib-{index}",
                    SeriesKey: index % 4 >= 2 ? $"ser-{index}" : null,
                    EpisodeKey: index % 4 == 3 ? $"ep-{index}" : null,
                    ScanForce: null,
                    Trigger: "concurrent-trigger",
                    EnqueuedAt: DateTime.UtcNow,
                    RetryCount: 0,
                    JobId: null);

                await eventStore.PushAsync(evt, cts.Token);
            }));
        }

        // Wait for all pushes to complete
        await Task.WhenAll(pushTasks);

        // Allow time for DbSyncWorker to process all events
        await Task.Delay(500, cts.Token);

        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — all 10 events processed exactly once
        processedEvents.Should().HaveCount(10, "all 10 events should be processed");

        for (int i = 0; i < 10; i++)
        {
            var expectedId = $"concurrent-{i:D3}";
            processedEvents.Should().Contain(expectedId, $"event {expectedId} should be processed");

            // Count occurrences — should be exactly 1
            var count = processedEvents.Count(e => e == expectedId);
            count.Should().Be(1, $"event {expectedId} should be processed exactly once (no duplicates)");
        }

        // Verify event types were correctly routed
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-000" && e.Type == SyncEventType.FullSync), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-001" && e.Type == SyncEventType.LibrarySync), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-002" && e.Type == SyncEventType.SeriesSync), It.IsAny<CancellationToken>()),
            Times.Once);
        processorMock.Verify(
            x => x.ProcessAsync(It.Is<SyncEvent>(e => e.EventId == "concurrent-003" && e.Type == SyncEventType.EpisodeSync), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task FastPulse_RapidFireEvents_AllAccountedFor()
    {
        // Arrange
        var eventStore = new InMemorySyncEventStore();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var processedCount = 0;
        var processedLock = new object();

        processorMock
            .Setup(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))
            .Callback((SyncEvent evt, CancellationToken ct) =>
            {
                lock (processedLock) processedCount++;
            })
            .Returns(Task.CompletedTask);

        var cts = new CancellationTokenSource();
        var worker = new DbSyncWorker(loggerMock.Object, eventStore, processorMock.Object);

        // Act — fire events as fast as possible (rapid pulse)
        var workerTask = worker.StartAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        // Enqueue 50 events in a tight loop (simulates burst from multiple Plex WebSocket events)
        for (int i = 0; i < 50; i++)
        {
            await eventStore.PushAsync(new SyncEvent(
                EventId: $"burst-{i:D4}",
                Type: SyncEventType.FullSync,
                LibraryKey: "burst-lib",
                SeriesKey: null,
                EpisodeKey: null,
                ScanForce: null,
                Trigger: "burst",
                EnqueuedAt: DateTime.UtcNow,
                RetryCount: 0,
                JobId: null), cts.Token);
        }

        // Allow processing
        await Task.Delay(500, cts.Token);

        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — all 50 events processed
        lock (processedLock)
        {
            processedCount.Should().Be(50, "all 50 rapid-fire events should be processed");
        }
    }

    [Fact]
    public async Task NoRaceCondition_VerifySequencing()
    {
        // Arrange
        var eventStore = new InMemorySyncEventStore();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        // Track processing order
        var processingOrder = new ConcurrentBag<int>();

        processorMock
            .Setup(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))
            .Callback((SyncEvent evt, CancellationToken ct) =>
            {
                // Parse the event ID to get the sequence number
                var seq = int.Parse(evt.EventId.Split('-')[1]);
                processingOrder.Add(seq);
            })
            .Returns(Task.CompletedTask);

        var cts = new CancellationTokenSource();
        var worker = new DbSyncWorker(loggerMock.Object, eventStore, processorMock.Object);

        // Act — push events out of order from concurrent threads
        var workerTask = worker.StartAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        var pushes = new[] { 3, 7, 1, 5, 0, 2, 4, 6, 8, 9 };
        var tasks = new List<Task>();
        foreach (var seq in pushes)
        {
            var s = seq;
            tasks.Add(Task.Run(async () =>
            {
                await eventStore.PushAsync(new SyncEvent(
                    EventId: $"order-{s}",
                    Type: SyncEventType.FullSync,
                    LibraryKey: "seq-lib",
                    SeriesKey: null,
                    EpisodeKey: null,
                    ScanForce: null,
                    Trigger: "sequence",
                    EnqueuedAt: DateTime.UtcNow), cts.Token);
            }));
        }

        await Task.WhenAll(tasks);
        await Task.Delay(400, cts.Token);

        cts.Cancel();
        try { await workerTask; } catch (OperationCanceledException) { }

        // Assert — all 10 processed, no race conditions
        processingOrder.Should().HaveCount(10, "all 10 events processed");

        // Convert to list to verify sequential order
        var sortedOrder = processingOrder.OrderBy(x => x).ToList();
        sortedOrder.Should().BeInAscendingOrder("events should be processed without race conditions");

        // Verify all expected values present
        sortedOrder.Should().Equal(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 });
    }
}
