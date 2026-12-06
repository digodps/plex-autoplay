using FluentAssertions;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Events;

namespace PlexAutoplay.Tests;

public class SyncRequestFactoryTests
{
    private readonly SyncRequestFactory _factory = new();

    [Fact]
    public void Create_ReturnsCorrectSyncRequest_ForFullSync()
    {
        // Arrange
        var @event = new SyncEvent(
            EventId: "evt-001",
            Type: SyncEventType.FullSync,
            LibraryKey: null,
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow);

        // Act
        var request = _factory.Create(@event);

        // Assert
        request.Mode.Should().Be(FileSystemAwareSyncUseCase.SyncMode.All);
        request.LibraryKey.Should().BeNull();
        request.SeriesKey.Should().BeNull();
        request.EpisodeRatingKey.Should().BeNull();
    }

    [Fact]
    public void Create_ReturnsCorrectSyncRequest_ForLibrarySync()
    {
        // Arrange
        var libraryKey = "/library/sections/5";
        var @event = new SyncEvent(
            EventId: "evt-002",
            Type: SyncEventType.LibrarySync,
            LibraryKey: libraryKey,
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow);

        // Act
        var request = _factory.Create(@event);

        // Assert
        request.Mode.Should().Be(FileSystemAwareSyncUseCase.SyncMode.Library);
        request.LibraryKey.Should().Be(libraryKey);
        request.SeriesKey.Should().BeNull();
        request.EpisodeRatingKey.Should().BeNull();
    }

    [Fact]
    public void Create_ReturnsCorrectSyncRequest_ForSeriesSync()
    {
        // Arrange
        var seriesKey = "/library/metadata/12345";
        var @event = new SyncEvent(
            EventId: "evt-003",
            Type: SyncEventType.SeriesSync,
            LibraryKey: null,
            SeriesKey: seriesKey,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow);

        // Act
        var request = _factory.Create(@event);

        // Assert
        request.Mode.Should().Be(FileSystemAwareSyncUseCase.SyncMode.Series);
        request.LibraryKey.Should().BeNull();
        request.SeriesKey.Should().Be(seriesKey);
        request.EpisodeRatingKey.Should().BeNull();
    }

    [Fact]
    public void Create_ReturnsCorrectSyncRequest_ForEpisodeSync()
    {
        // Arrange
        var episodeKey = "/library/metadata/67890";
        var @event = new SyncEvent(
            EventId: "evt-004",
            Type: SyncEventType.EpisodeSync,
            LibraryKey: null,
            SeriesKey: null,
            EpisodeKey: episodeKey,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow);

        // Act
        var request = _factory.Create(@event);

        // Assert
        request.Mode.Should().Be(FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode);
        request.LibraryKey.Should().BeNull();
        request.SeriesKey.Should().BeNull();
        request.EpisodeRatingKey.Should().Be(episodeKey);
    }
}
