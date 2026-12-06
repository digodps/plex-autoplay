namespace PlexAutoplay.Tests;

using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;

public class SyncTriggerGatewayTests
{
    [Fact]
    public async Task TriggerAsync_FullSync_CreatesEventAndPush_ReturnsSuccess()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var loggerMock = new Mock<ILogger<SyncTriggerGateway>>();
        var gateway = new SyncTriggerGateway(eventStoreMock.Object, loggerMock.Object);

        // Act
        var result = await gateway.TriggerAsync(SyncEventType.FullSync, trigger: "manual");

        // Assert
        result.Success.Should().BeTrue();
        result.EventId.Should().NotBeNullOrEmpty();
        result.Error.Should().BeNull();

        eventStoreMock.Verify(
            s => s.PushAsync(
                It.Is<SyncEvent>(e =>
                    e.Type == SyncEventType.FullSync &&
                    e.Trigger == "manual" &&
                    e.JobId == null),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task TriggerAsync_LibrarySync_WithLibraryKey_CreatesCorrectEvent()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var loggerMock = new Mock<ILogger<SyncTriggerGateway>>();
        var gateway = new SyncTriggerGateway(eventStoreMock.Object, loggerMock.Object);

        // Act
        var result = await gateway.TriggerAsync(
            SyncEventType.LibrarySync,
            libraryKey: "library-123",
            trigger: "auto");

        // Assert
        result.Success.Should().BeTrue();
        result.EventId.Should().NotBeNullOrEmpty();

        eventStoreMock.Verify(
            s => s.PushAsync(
                It.Is<SyncEvent>(e =>
                    e.Type == SyncEventType.LibrarySync &&
                    e.LibraryKey == "library-123" &&
                    e.Trigger == "auto"),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task TriggerAsync_SeriesSync_WithSeriesKey_CreatesCorrectEvent()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var loggerMock = new Mock<ILogger<SyncTriggerGateway>>();
        var gateway = new SyncTriggerGateway(eventStoreMock.Object, loggerMock.Object);

        // Act
        var result = await gateway.TriggerAsync(
            SyncEventType.SeriesSync,
            libraryKey: "library-456",
            seriesKey: "series-789",
            trigger: "manual");

        // Assert
        result.Success.Should().BeTrue();
        result.EventId.Should().NotBeNullOrEmpty();

        eventStoreMock.Verify(
            s => s.PushAsync(
                It.Is<SyncEvent>(e =>
                    e.Type == SyncEventType.SeriesSync &&
                    e.LibraryKey == "library-456" &&
                    e.SeriesKey == "series-789" &&
                    e.Trigger == "manual"),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task TriggerAsync_EpisodeSync_WithEpisodeKey_CreatesCorrectEvent()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var loggerMock = new Mock<ILogger<SyncTriggerGateway>>();
        var gateway = new SyncTriggerGateway(eventStoreMock.Object, loggerMock.Object);

        // Act
        var result = await gateway.TriggerAsync(
            SyncEventType.EpisodeSync,
            libraryKey: "library-111",
            seriesKey: "series-222",
            episodeKey: "episode-333",
            trigger: "manual");

        // Assert
        result.Success.Should().BeTrue();
        result.EventId.Should().NotBeNullOrEmpty();

        eventStoreMock.Verify(
            s => s.PushAsync(
                It.Is<SyncEvent>(e =>
                    e.Type == SyncEventType.EpisodeSync &&
                    e.LibraryKey == "library-111" &&
                    e.SeriesKey == "series-222" &&
                    e.EpisodeKey == "episode-333" &&
                    e.Trigger == "manual"),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task TriggerAsync_WithJobId_PassesJobIdToEvent()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var loggerMock = new Mock<ILogger<SyncTriggerGateway>>();
        var gateway = new SyncTriggerGateway(eventStoreMock.Object, loggerMock.Object);

        // Act
        var result = await gateway.TriggerAsync(
            SyncEventType.FullSync,
            jobId: "scan-job-999",
            trigger: "manual");

        // Assert
        result.Success.Should().BeTrue();
        result.EventId.Should().NotBeNullOrEmpty();

        eventStoreMock.Verify(
            s => s.PushAsync(
                It.Is<SyncEvent>(e =>
                    e.JobId == "scan-job-999"),
                CancellationToken.None),
            Times.Once);
    }

    [Fact]
    public async Task TriggerAsync_WhenPushThrowsException_ReturnsFailure()
    {
        // Arrange
        var eventStoreMock = new Mock<ISyncEventStore>();
        var loggerMock = new Mock<ILogger<SyncTriggerGateway>>();
        var expectedException = new InvalidOperationException("Redis connection failed");

        eventStoreMock
            .Setup(s => s.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        var gateway = new SyncTriggerGateway(eventStoreMock.Object, loggerMock.Object);

        // Act
        var result = await gateway.TriggerAsync(SyncEventType.FullSync, trigger: "manual");

        // Assert
        result.Success.Should().BeFalse();
        result.EventId.Should().NotBeNullOrEmpty();
        result.Error.Should().Be("Redis connection failed");

        // LogError is an extension method; just verify the result assertion covers
        // that the exception was caught and handled properly.
        loggerMock.Verify(
            l => l.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.IsAny<It.Is<IEnumerable<object>>>(o => true),
                expectedException,
                It.IsAny<Func<object, Exception?, string>>()),
            Times.Once);
    }
}
