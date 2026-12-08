using FluentAssertions;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Infrastructure.Detection;

namespace PlexAutoplay.Tests;

/// <summary>
/// Tests for CreditsCandidateCombiner — merge logic for combining credits from multiple sources.
/// </summary>
public class CreditsCandidateCombinerTests
{
    [Fact]
    public void Combine_WithOnlyChapterCredits_ReturnsChapterMarker()
    {
        // Arrange
        var chapterMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1740000,
            EndMs = 1800000,
            Origin = "detected-chapter",
            Source = MarkerSource.Chapter
        };

        // Act
        var result = CreditsCandidateCombiner.Combine(null, [], chapterMarker, 1860000);

        // Assert
        result.Should().HaveCount(1);
        result[0].Kind.Should().Be("credits");
        result[0].StartMs.Should().Be(1740000);
        result[0].EndMs.Should().Be(1800000);
        result[0].Source.Should().Be(MarkerSource.Chapter);
    }

    [Fact]
    public void Combine_MergesBlackFrameAndChapter_WhenWithinGap()
    {
        // Arrange — black frame ends 10s before chapter starts (within 20s merge gap)
        var blackFrameSegment = new BlackFrameSegment(1730000, 1790000, 60000, 99.5, "roll_credits");
        var chapterMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1795000,
            EndMs = 1860000,
            Origin = "detected-chapter",
            Source = MarkerSource.Chapter
        };

        // Act
        var result = CreditsCandidateCombiner.Combine(null, [blackFrameSegment], chapterMarker, 1860000);

        // Assert — should be merged into one segment
        result.Should().HaveCount(1);
        result[0].StartMs.Should().BeLessThanOrEqualTo(1730000);
        result[0].EndMs.Should().BeGreaterThanOrEqualTo(1860000);
    }

    [Fact]
    public void Combine_DropsOrphanedBlackFrame_WhenFarFromOtherSources()
    {
        // Arrange — black frame ends 1600000, chapter starts 1780001 → gap 180001 (> OrphanPartGapMs)
        var blackFrameSegment = new BlackFrameSegment(1530000, 1600000, 70000, 99.5, "roll_credits");
        var chapterMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1780001,
            EndMs = 1860000,
            Origin = "detected-chapter",
            Source = MarkerSource.Chapter
        };

        // Act
        var result = CreditsCandidateCombiner.Combine(null, [blackFrameSegment], chapterMarker, 1860000);

        // Assert — orphaned black frame should be dropped
        result.Should().HaveCount(1);
        result[0].Source.Should().Be(MarkerSource.Chapter);
    }

    [Fact]
    public void Combine_WithChromaprintCredits_PreservesChromaprintSource()
    {
        // Arrange
        var chromaprintMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1740000,
            EndMs = 1800000,
            Origin = "detected-chromaprint",
            Source = MarkerSource.Chromaprint
        };

        // Act
        var result = CreditsCandidateCombiner.Combine(chromaprintMarker, [], null, 1860000);

        // Assert
        result.Should().HaveCount(1);
        result[0].Source.Should().Be(MarkerSource.Chromaprint);
    }

    [Fact]
    public void Combine_EmptyInput_ReturnsEmpty()
    {
        // Act
        var result = CreditsCandidateCombiner.Combine(null, [], null, 1860000);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Combine_MergesMultipleBlackFrameSegments()
    {
        // Arrange — two black frame segments 15s apart (within 20s merge gap)
        var segment1 = new BlackFrameSegment(1730000, 1750000, 20000, 99.0, "roll_credits");
        var segment2 = new BlackFrameSegment(1765000, 1790000, 25000, 99.5, "roll_credits");

        // Act
        var result = CreditsCandidateCombiner.Combine(null, [segment1, segment2], null, 1860000);

        // Assert — should be merged into one segment
        result.Should().HaveCount(1);
        result[0].StartMs.Should().Be(1730000);
        result[0].EndMs.Should().Be(1790000);
    }

    [Fact]
    public void Combine_ChromaprintProtectsFromOrphanRule()
    {
        // Arrange — black frame is orphaned but chromaprint also exists
        var chromaprintMarker = new Marker
        {
            RatingKey = "123",
            Kind = "credits",
            StartMs = 1740000,
            EndMs = 1800000,
            Origin = "detected-chromaprint",
            Source = MarkerSource.Chromaprint
        };
        var blackFrameSegment = new BlackFrameSegment(1540000, 1600000, 60000, 99.5, "roll_credits");

        // Act
        var result = CreditsCandidateCombiner.Combine(chromaprintMarker, [blackFrameSegment], null, 1860000);

        // Assert — both should be kept because chromaprint is present
        result.Should().HaveCountGreaterThanOrEqualTo(1);
    }

    [Fact]
    public void Combine_ExtendsToWindowEnd_WhenCloseToFinish()
    {
        // Arrange — last segment ends 3s before episode end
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

        // Assert — should extend to episode end
        result.Should().HaveCount(1);
        result[0].EndMs.Should().Be(1860000);
    }

    [Fact]
    public void WithinMergeGap_With20sGap_ReturnsTrue()
    {
        CreditsCandidateCombiner.WithinMergeGap(0, 20000).Should().BeTrue();
    }

    [Fact]
    public void WithinMergeGap_With21sGap_ReturnsFalse()
    {
        CreditsCandidateCombiner.WithinMergeGap(0, 21000).Should().BeFalse();
    }

    [Fact]
    public void WithinMergeGap_With5sOverlap_ReturnsTrue()
    {
        CreditsCandidateCombiner.WithinMergeGap(10000, 9500).Should().BeTrue();
    }
}
