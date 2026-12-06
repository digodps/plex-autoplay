namespace PlexAutoplay.Tests;

using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Sync;

public class DbSyncWorkerTests
{
    [Fact]
    public async Task StartAsync_BeginsPollingLoop()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();
        var eventToReturn = new SyncEvent(
            EventId: "evt-1",
            Type: SyncEventType.FullSync,
            LibraryKey: "1",
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow,
            RetryCount: 0,
            JobId: null);

        // First PopAsync returns an event so the worker enters ProcessAsync
        eventStoreMock.SetupSequence(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SyncEvent?)eventToReturn)
            .ReturnsAsync((SyncEvent?)null);

        var worker = new DbSyncWorker(loggerMock.Object, eventStoreMock.Object, processorMock.Object);

        // Act
        var task = worker.StartAsync(cts.Token);

        // Small delay to let the worker begin
        await Task.Delay(100, cts.Token);

        // Assert: PopAsync was called (polling loop started)
        eventStoreMock.Verify(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.AtLeast(1));

        // Assert: ProcessAsync was called when event was returned
        processorMock.Verify(x => x.ProcessAsync(eventToReturn, It.IsAny<CancellationToken>()), Times.AtLeast(1));

        // Cleanup
        cts.Cancel();
        await task;
    }

    [Fact]
    public async Task StopAsync_StopsPollingLoop()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        // PopAsync returns null quickly so loop iterates and sees cancellation
        eventStoreMock.Setup(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SyncEvent?)null);

        var worker = new DbSyncWorker(loggerMock.Object, eventStoreMock.Object, processorMock.Object);

        // Act
        var started = worker.StartAsync(cts.Token);

        // Give worker time to start polling
        await Task.Delay(100, cts.Token);

        // Act: Cancel the token — worker should stop
        cts.Cancel();

        // Assert: The worker task completes (or is cancelled)
        try
        {
            await started;
        }
        catch (OperationCanceledException)
        {
            // Expected when the ExecuteAsync loop sees IsCancellationRequested
        }

        // Verify: Worker logged start and stop messages
        loggerMock.Verify(x =>
            x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) =>
                {
                    var s = o.ToString();
                    return s != null && s.Contains("iniciado");
                }),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once());

        loggerMock.Verify(x =>
            x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) =>
                {
                    var s = o.ToString();
                    return s != null && s.Contains("encerrado");
                }),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once());
    }

    [Fact]
    public async Task ErrorInLoop_ContinuesWithDelay()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        int callCount = 0;
        eventStoreMock.Setup(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                callCount++;
                if (callCount == 1)
                    throw new InvalidOperationException("Simulated DB error");
                // After the error, return null to exit loop cleanly
                return Task.FromResult<SyncEvent?>(null);
            });

        var worker = new DbSyncWorker(loggerMock.Object, eventStoreMock.Object, processorMock.Object);

        // Act
        var task = worker.StartAsync(cts.Token);
        await Task.Delay(500, cts.Token);
        cts.Cancel();
        await task;

        // Assert: PopAsync was called at least twice (error + retry after delay)
        eventStoreMock.Verify(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()), Times.AtLeast(2));

        // Assert: Error was logged
        loggerMock.Verify(x =>
            x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) =>
                {
                    var s = o.ToString();
                    return s != null && s.Contains("Erro no loop principal do DbSyncWorker");
                }),
                It.Is<Exception>(ex => ex is InvalidOperationException),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once());

        // Assert: Processor was NEVER called (exception prevented processing)
        processorMock.Verify(x => x.ProcessAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task DelegatesProcessingToISyncEventProcessor()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var processorMock = new Mock<ISyncEventProcessor>();
        var loggerMock = new Mock<ILogger<DbSyncWorker>>();

        var cts = new CancellationTokenSource();

        var testEvent = new SyncEvent(
            EventId: "evt-delegate",
            Type: SyncEventType.LibrarySync,
            LibraryKey: "lib-1",
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow,
            RetryCount: 0,
            JobId: "job-123");

        eventStoreMock.SetupSequence(x => x.PopAsync(It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SyncEvent?)testEvent)
            .ReturnsAsync((SyncEvent?)null);

        var worker = new DbSyncWorker(loggerMock.Object, eventStoreMock.Object, processorMock.Object);

        // Act
        var task = worker.StartAsync(cts.Token);
        await Task.Delay(300, cts.Token);
        cts.Cancel();
        await task;

        // Assert: processor was called with the correct event
        processorMock.Verify(
            x => x.ProcessAsync(
                It.Is<SyncEvent>(e =>
                    e.EventId == "evt-delegate" &&
                    e.Type == SyncEventType.LibrarySync &&
                    e.LibraryKey == "lib-1"),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }
}
