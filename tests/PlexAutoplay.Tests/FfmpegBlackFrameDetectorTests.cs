using FluentAssertions;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Infrastructure.Detection;

namespace PlexAutoplay.Tests;

/// <summary>
/// Tests for BlackFrameDetector — scene detection and credits candidate combining.
/// Since we can't call FFmpeg in unit tests, we test the pure algorithm logic
/// and the CreditsCandidateCombiner that it works with.
/// </summary>
public class FfmpegBlackFrameDetectorTests
{
    [Fact]
    public void DetectCreditsAsync_FileNotFound_ThrowsFileNotFoundException()
    {
        // Arrange
        var detector = new FfmpegBlackFrameDetector();

        // Act & Assert
        var act = async () => await detector.DetectCreditsAsync("/nonexistent/file.mp4", 1800000);
        act.Should().ThrowAsync<FileNotFoundException>();
    }

    [Fact]
    public void CreditsCandidateCombiner_ExtendsToWindowEnd()
    {
        // Arrange — last segment ends 3s before episode end (within 5s threshold)
        var chapterMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1857000,
            EndMs = 1859000,
            Origin = "detected-chapter",
            Source = MarkerSource.Chapter
        };

        // Act
        var result = CreditsCandidateCombiner.Combine(null, [], chapterMarker, 1860000);

        // Assert
        result.Should().HaveCount(1);
        result[0].EndMs.Should().Be(1860000);
    }

    [Fact]
    public void CreditsCandidateCombiner_DoesNotExtendWhenFarFromEnd()
    {
        // Arrange — last segment ends 30s before episode end
        var chapterMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1830000,
            EndMs = 1855000,
            Origin = "detected-chapter",
            Source = MarkerSource.Chapter
        };

        // Act
        var result = CreditsCandidateCombiner.Combine(null, [], chapterMarker, 1860000);

        // Assert — should NOT extend to episode end
        result.Should().HaveCount(1);
        result[0].EndMs.Should().Be(1855000); // not extended
    }
}
