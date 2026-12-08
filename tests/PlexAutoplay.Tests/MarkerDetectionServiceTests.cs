using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using Xunit;

namespace PlexAutoplay.Tests;

/// <summary>
/// Tests specifically for MarkerDetectionService, focusing on the batch optimization skip path.
/// Regression test for: skip parou de funcionar após otimização com knownMarkers.
/// </summary>
public class MarkerDetectionServiceTests : IDisposable
{
    private readonly Mock<IMarkerDetector> _detectorMock = new();
    private readonly Mock<IChromaprintDetector> _chromaprintDetectorMock = new();
    private readonly Mock<IBlackFrameDetector> _blackFrameDetectorMock = new();
    private readonly Mock<IMarkerFileCache> _fileCacheMock = new();
    private readonly Mock<IMarkerRepository> _repoMock = new();
    private readonly Mock<ISeriesEpisodeRepository> _episodeRepoMock = new();
    private readonly Mock<IPathResolver> _pathResolverMock = new();
    private readonly Mock<ILogger<MarkerDetectionService>> _loggerMock = new();
    private readonly MarkerDetectionService _service;
    private readonly string _tempDir;

    public MarkerDetectionServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "plex-autoplay-marker-detection-tests", System.Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);

        _chromaprintDetectorMock.Setup(d => d.IsAvailable).Returns(false);
        _blackFrameDetectorMock.Setup(d => d.IsAvailable).Returns(false);
        _fileCacheMock.Setup(c => c.GetFingerprintAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((uint[]?)null);

        _service = new MarkerDetectionService(
            _detectorMock.Object,
            _chromaprintDetectorMock.Object,
            _blackFrameDetectorMock.Object,
            _fileCacheMock.Object,
            _repoMock.Object,
            _episodeRepoMock.Object,
            _pathResolverMock.Object,
            _loggerMock.Object);

        // Default: no markers exist
        _repoMock.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    private EpisodeSeed CreateSeed(string ratingKey = "12345", int season = 1, int episode = 1, string title = "Episode 1", string filePath = "/data/ep1.mkv")
        => new(ratingKey, "series1", season, episode, title, filePath);

    private string CreateTempFile(string name)
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllText(path, "dummy video content");
        return path;
    }

    #region KnownMarkers Fast Path (Batch Optimization)

    [Fact]
    public async Task DetectAsync_KnownMarkersContainsEpisode_SkipsFastPath()
    {
        // Arrange - episode is in knownMarkers set (already has markers in DB)
        var seed = CreateSeed("12345");
        var knownMarkers = new HashSet<string> { "12345" }; // Episode already has markers

        // No files needed - should skip before file check
        _repoMock.Setup(r => r.ExistsAsync("12345", "intro")).ReturnsAsync(true); // Fallback should not be called
        _repoMock.Setup(r => r.ExistsAsync("12345", "credits")).ReturnsAsync(true);

        // Act
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("skipped");
        result.ErrorMessage.Should().Be("already has markers");
        result.FilePath.Should().BeNullOrEmpty();

        // Verify fast path was taken - detector NOT called, file NOT checked, DB NOT queried
        _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
        _repoMock.Verify(r => r.ExistsAsync("12345", "intro"), Times.Never); // Fallback not called
        _repoMock.Verify(r => r.ExistsAsync("12345", "credits"), Times.Never);
        _episodeRepoMock.Verify(e => e.UpsertAsync(It.IsAny<SeriesEpisode>()), Times.Never); // Fast path returns early
    }

    [Fact]
    public async Task DetectAsync_KnownMarkersDoesNotContainEpisode_FallsBackToDbCheck()
    {
        // Arrange - episode is NOT in knownMarkers but HAS markers in DB
        var seed = CreateSeed("12346");
        var knownMarkers = new HashSet<string> { "12345" }; // Different episode!

        var filePath = CreateTempFile("ep.mkv");
        _pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.FilePath))
            .Returns(filePath);

        // Episode has intro marker in DB (not in knownMarkers set)
        _repoMock.Setup(r => r.ExistsAsync("12346", "intro")).ReturnsAsync(true);
        _repoMock.Setup(r => r.ExistsAsync("12346", "credits")).ReturnsAsync(false);

        // Act
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert - should skip via fallback DB check
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("skipped");
        result.ErrorMessage.Should().Be("already has markers");

        // Fallback was called
        _repoMock.Verify(r => r.ExistsAsync("12346", "intro"), Times.Once);
        _repoMock.Verify(r => r.ExistsAsync("12346", "credits"), Times.Once);

        // Detector NOT called (skip happened)
        _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DetectAsync_KnownMarkersEmpty_FallsBackToDbCheck()
    {
        // Arrange - empty knownMarkers set (first sync or no markers yet)
        var seed = CreateSeed("12347");
        var knownMarkers = new HashSet<string>(); // Empty set

        var filePath = CreateTempFile("ep.mkv");
        _pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.FilePath))
            .Returns(filePath);

        // Episode has markers in DB
        _repoMock.Setup(r => r.ExistsAsync("12347", "intro")).ReturnsAsync(true);

        // Act
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert - should skip via fallback DB check
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("skipped");

        // Fallback was called
        _repoMock.Verify(r => r.ExistsAsync("12347", "intro"), Times.Once);
        _repoMock.Verify(r => r.ExistsAsync("12347", "credits"), Times.Once);

        // Detector NOT called
        _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DetectAsync_KnownMarkersNull_FallsBackToDbCheck()
    {
        // Arrange - null knownMarkers (no batch optimization)
        var seed = CreateSeed("12348");
        ISet<string>? knownMarkers = null;

        var filePath = CreateTempFile("ep.mkv");
        _pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.FilePath))
            .Returns(filePath);

        // Episode has credits marker in DB
        _repoMock.Setup(r => r.ExistsAsync("12348", "intro")).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExistsAsync("12348", "credits")).ReturnsAsync(true);

        // Act
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert - should skip via fallback DB check
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("skipped");

        // Fallback was called for both checks
        _repoMock.Verify(r => r.ExistsAsync("12348", "intro"), Times.Once);
        _repoMock.Verify(r => r.ExistsAsync("12348", "credits"), Times.Once);

        // Detector NOT called
        _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DetectAsync_KnownMarkersDoesNotContainEpisode_NoMarkersInDb_Processes()
    {
        // Arrange - episode NOT in knownMarkers AND no markers in DB
        var seed = CreateSeed("12349");
        var knownMarkers = new HashSet<string> { "12345", "12346" };

        var filePath = CreateTempFile("ep.mkv");
        _pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.FilePath))
            .Returns(filePath);

        // No markers in DB
        _repoMock.Setup(r => r.ExistsAsync("12349", "intro")).ReturnsAsync(false);
        _repoMock.Setup(r => r.ExistsAsync("12349", "credits")).ReturnsAsync(false);

        // Detector returns intro marker
        _detectorMock.Setup(d => d.Detect(filePath))
            .Returns(new[] { new Domain.Entities.Marker { Kind = "intro", StartMs = 0, EndMs = 90000, Origin = "silence", RatingKey = "" } });

        // Act
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert - should be processed (not skipped)
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("intro");
        result.IntroStartMs.Should().Be(0);
        result.IntroEndMs.Should().Be(90000);

        // Fallback was called (pre-check + loop check)
        _repoMock.Verify(r => r.ExistsAsync("12349", "intro"), Times.AtLeastOnce);
        _repoMock.Verify(r => r.ExistsAsync("12349", "credits"), Times.AtLeastOnce);

        // Detector WAS called
        _detectorMock.Verify(d => d.Detect(filePath), Times.Once);

        // Episode + markers were upserted atomically
        _episodeRepoMock.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "12349"),
            It.IsAny<System.Collections.Generic.IEnumerable<Domain.Entities.Marker>>()), Times.Once);
    }

    [Fact]
    public async Task DetectAsync_CreditsOnlyInKnownMarkers_Skips()
    {
        // Arrange - episode only has credits in knownMarkers (not intro)
        var seed = CreateSeed("12350");
        var knownMarkers = new HashSet<string> { "12350" }; // In set (has credits)

        // Act - fast path should skip without any DB queries
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("skipped");
        result.FilePath.Should().BeNullOrEmpty();

        // Fast path taken - no DB queries at all
        _repoMock.Verify(r => r.ExistsAsync("12350", "intro"), Times.Never);
        _repoMock.Verify(r => r.ExistsAsync("12350", "credits"), Times.Never);
        _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DetectAsync_IntroOnlyInKnownMarkers_Skips()
    {
        // Arrange - episode only has intro in knownMarkers (not credits)
        var seed = CreateSeed("12351");
        var knownMarkers = new HashSet<string> { "12351" }; // In set (has intro)

        // Act - fast path should skip
        var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.MarkerType.Should().Be("skipped");
        result.ErrorMessage.Should().Be("already has markers");

        // Fast path taken - no DB queries or file checks
        _repoMock.Verify(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region Fallback Path Verification

    [Fact]
    public async Task DetectAsync_IntroOrCreditsInDb_SkipsBothCases()
    {
        // Test all combinations of DB marker existence
        var combinations = new[]
        {
            (hasIntro: true, hasCredits: true, shouldSkip: true),
            (hasIntro: true, hasCredits: false, shouldSkip: true), // Only intro
            (hasIntro: false, hasCredits: true, shouldSkip: true), // Only credits
            (hasIntro: false, hasCredits: false, shouldSkip: false), // No markers - should process
        };

        foreach (var (hasIntro, hasCredits, shouldSkip) in combinations)
        {
            // Arrange
            var ratingKey = $"fb_{hasIntro}_{hasCredits}";
            var seed = CreateSeed(ratingKey);
            var knownMarkers = new HashSet<string>(); // Empty - force fallback

            var filePath = CreateTempFile($"{ratingKey}.mkv");
            _pathResolverMock.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), seed.FilePath))
                .Returns(filePath);

            _repoMock.Setup(r => r.ExistsAsync(ratingKey, "intro")).ReturnsAsync(hasIntro);
            _repoMock.Setup(r => r.ExistsAsync(ratingKey, "credits")).ReturnsAsync(hasCredits);

            if (!shouldSkip)
            {
                _detectorMock.Setup(d => d.Detect(filePath))
                    .Returns(new[] { new Domain.Entities.Marker { Kind = "intro", StartMs = 0, EndMs = 90000, Origin = "silence", RatingKey = "" } });
            }

            // Act
            var result = await _service.DetectAsync(seed, new[] { "/mnt/media" }, knownMarkers, "detected", CancellationToken.None);

            // Assert
            if (shouldSkip)
            {
                result.Success.Should().BeTrue();
                result.MarkerType.Should().Be("skipped", $"Expected skip when intro={hasIntro}, credits={hasCredits}");
                _detectorMock.Verify(d => d.Detect(It.IsAny<string>()), Times.Never,
                    $"Detector should not be called when intro={hasIntro}, credits={hasCredits}");
            }
            else
            {
                result.Success.Should().BeTrue();
                result.MarkerType.Should().NotBe("skipped", "Should not skip when no markers exist");
                _detectorMock.Verify(d => d.Detect(filePath), Times.Once,
                    "Detector should be called when no markers exist");
            }

            // Reset mocks for next iteration
            _detectorMock.Invocations.Clear();
            _repoMock.Invocations.Clear();
            _pathResolverMock.Invocations.Clear();
        }
    }

    #endregion
}
