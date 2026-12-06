using System.Collections.Generic;
using System.IO;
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

public class LibraryScanUseCaseTests : IDisposable
{
    private readonly Mock<IMarkerRepository> _markerRepo = new();
    private readonly Mock<IBulkInsertService> _bulkInsert = new();
    private readonly Mock<IMarkerDetector> _detector = new();
    private readonly Mock<IPathResolver> _pathResolver = new();
    private readonly Mock<IMarkerFileCache> _fileCache = new();
    private readonly Mock<ILogger<LibraryScanUseCase>> _logger = new();
    private readonly Mock<IScanJobLogStore> _scanJobLogs = new();
    private readonly LibraryScanUseCase _useCase;
    private readonly string _tempDir;

    public LibraryScanUseCaseTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "plex-autoplay-tests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);

        _useCase = new LibraryScanUseCase(
            _detector.Object,
            _markerRepo.Object,
            _bulkInsert.Object,
            _pathResolver.Object,
            _fileCache.Object,
            _logger.Object);

        // Default: no markers exist for any episode
        _markerRepo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
        _markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()))
            .Returns((Func<IEnumerable<string>, Task<HashSet<(string, string)>>>) (keys => Task.FromResult<HashSet<(string, string)>>(new HashSet<(string, string)>( ))));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    private EpisodeSeed CreateSeed(string ratingKey = "ep1", int season = 1, int episode = 1, string title = "Episode 1")
        => new(ratingKey, "series1", season, episode, title, $"/data/{ratingKey}.mkv");

    private string CreateTempFile(string name)
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllText(path, "dummy");
        return path;
    }

    [Fact]
    public async Task ScanLibraryAsync_SkipsEpisodesWithBothMarkers()
    {
        // Arrange
        var seeds = new[]
        {
            CreateSeed("ep1", 1, 1, "Ep 1"),
            CreateSeed("ep2", 1, 2, "Ep 2"),
        };

        var ep2Path = CreateTempFile("ep2.mkv");

        // ep1 has both markers — configure GetAllByRatingKeysAsync to return markers for ep1
        var ep1Markers = new HashSet<(string RatingKey, string Kind)>
        {
            ("ep1", "intro"),
            ("ep1", "credits")
        };
        // GetAllByRatingKeysAsync receives all keys at once — return all markers for all requested keys
        _markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()))
            .Returns((Func<IEnumerable<string>, Task<HashSet<(string, string)>>>)(keys =>
            {
                var result = new HashSet<(string, string)>();
                foreach (var key in keys)
                {
                    if (key == "ep1")
                    {
                        result.Add(("ep1", "intro"));
                        result.Add(("ep1", "credits"));
                    }
                }
                return Task.FromResult(result);
            }));

        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep2.mkv"))
            .Returns(ep2Path);
        _detector.Setup(d => d.Detect(ep2Path))
            .Returns(new[] { new Marker { RatingKey = "ep2", Kind = "intro", StartMs = 0, EndMs = 90000 } });

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert
        result.Processed.Should().Be(1);
        result.Skipped.Should().Be(1); // ep1 skipped
        result.Errors.Should().Be(0);

        _markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep2")), Times.Once);
        _detector.Verify(d => d.Detect(ep2Path), Times.Once);
        _detector.Verify(d => d.Detect(It.Is<string>(s => s.Contains("ep1"))), Times.Never);
    }

    [Fact]
    public async Task ScanLibraryAsync_SkipsMissingFiles()
    {
        // Arrange
        var seeds = new[] { CreateSeed("ep1") };

        // ep1 has no markers (uses default false)
        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))
            .Returns("/nonexistent/path.mkv");

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert
        result.Processed.Should().Be(0);
        result.Skipped.Should().Be(1);
        result.Errors.Should().Be(0);
        _detector.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ScanLibraryAsync_ProcessesNewEpisodesInParallel()
    {
        // Arrange
        var seeds = new[]
        {
            CreateSeed("ep1", 1, 1, "Ep 1"),
            CreateSeed("ep2", 1, 2, "Ep 2"),
            CreateSeed("ep3", 1, 3, "Ep 3"),
        };

        var ep1Path = CreateTempFile("ep1.mkv");
        var ep2Path = CreateTempFile("ep2.mkv");
        var ep3Path = CreateTempFile("ep3.mkv");

        // All episodes have no markers (empty set from default setup)

        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep1.mkv"))
            .Returns(ep1Path);
        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep2.mkv"))
            .Returns(ep2Path);
        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep3.mkv"))
            .Returns(ep3Path);

        _detector.Setup(d => d.Detect(ep1Path))
            .Returns(new[] { new Marker { RatingKey = "ep1", Kind = "intro", StartMs = 0, EndMs = 90000 } });
        _detector.Setup(d => d.Detect(ep2Path))
            .Returns(new[] { new Marker { RatingKey = "ep2", Kind = "intro", StartMs = 0, EndMs = 90000 } });
        _detector.Setup(d => d.Detect(ep3Path))
            .Returns(new[] { new Marker { RatingKey = "ep3", Kind = "intro", StartMs = 0, EndMs = 90000 } });

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert
        result.Processed.Should().Be(3);
        result.Skipped.Should().Be(0);
        result.Errors.Should().Be(0);

        // Verify all three were processed (parallel execution means order doesn't matter)
        _markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep1")), Times.Once);
        _markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep2")), Times.Once);
        _markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep3")), Times.Once);
    }

    [Fact]
    public async Task ScanLibraryAsync_SkipsEpisodesWithOnlyOneMarker()
    {
        // Arrange
        var seeds = new[] { CreateSeed("ep1") };

        var ep1Path = CreateTempFile("ep1.mkv");

        // ep1 has intro but not credits → already processed, skip
        _markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>()))
            .Returns((Func<IEnumerable<string>, Task<HashSet<(string, string)>>>)(keys =>
            {
                var result = new HashSet<(string, string)>();
                foreach (var key in keys)
                {
                    if (key == "ep1")
                        result.Add(("ep1", "intro"));
                }
                return Task.FromResult(result);
            }));

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert — episode is skipped because it already has intro (was previously processed)
        result.Processed.Should().Be(0);
        result.Skipped.Should().Be(1);
        result.Errors.Should().Be(0);
        _detector.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ScanLibraryAsync_LogsErrorsButContinues()
    {
        // Arrange
        var seeds = new[]
        {
            CreateSeed("ep1"),
            CreateSeed("ep2"),
        };

        var ep1Path = CreateTempFile("ep1.mkv");
        var ep2Path = CreateTempFile("ep2.mkv");

        // Both have no markers (uses default false)

        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep1.mkv"))
            .Returns(ep1Path);
        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), "/data/ep2.mkv"))
            .Returns(ep2Path);

        _detector.Setup(d => d.Detect(ep1Path))
            .Throws(new IOException("Disk error"));
        _detector.Setup(d => d.Detect(ep2Path))
            .Returns(new[] { new Marker { RatingKey = "ep2", Kind = "intro", StartMs = 0, EndMs = 90000 } });

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert
        result.Processed.Should().Be(1); // ep2 succeeded
        result.Skipped.Should().Be(0);
        result.Errors.Should().Be(1); // ep1 failed

        _markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep2")), Times.Once);
    }

    [Fact]
    public async Task ScanLibraryAsync_DetectorIsCalled()
    {
        // Arrange
        var seeds = new[] { CreateSeed("ep1") };

        var ep1Path = CreateTempFile("ep1.mkv");

        // Note: GetAllByRatingKeysAsync returns empty set (default constructor setup)
        // so the episode will be processed by the detector

        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))
            .Returns(ep1Path);
        _detector.Setup(d => d.Detect(ep1Path))
            .Returns(new[] { new Marker { RatingKey = "ep1", Kind = "intro", StartMs = 0, EndMs = 90000 } });

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert — detector should be called since no markers exist for ep1
        result.Processed.Should().Be(1);
        result.Skipped.Should().Be(0);
        result.Errors.Should().Be(0);
        _detector.Verify(d => d.Detect(ep1Path), Times.Once);
        _markerRepo.Verify(r => r.AddAsync(It.Is<Marker>(m => m.RatingKey == "ep1")), Times.Once);
    }

    [Fact]
    public async Task ScanLibraryAsync_AllEpisodesHaveMarkers_ReturnsSkippedCount()
    {
        // Arrange
        var seeds = new[]
        {
            CreateSeed("ep1"),
            CreateSeed("ep2"),
            CreateSeed("ep3"),
        };

        foreach (var seed in seeds)
        {
            _markerRepo.Setup(r => r.ExistsAsync(seed.RatingKey, "intro")).ReturnsAsync(true);
            _markerRepo.Setup(r => r.ExistsAsync(seed.RatingKey, "credits")).ReturnsAsync(true);
        }

        // Also configure GetAllByRatingKeysAsync for all episode keys
        var allMarkers = new HashSet<(string RatingKey, string Kind)>
        {
            ("ep1", "intro"), ("ep1", "credits"),
            ("ep2", "intro"), ("ep2", "credits"),
            ("ep3", "intro"), ("ep3", "credits")
        };
        _markerRepo.Setup(r => r.GetAllByRatingKeysAsync(It.IsAny<IEnumerable<string>>())).ReturnsAsync(allMarkers);

        // Act
        var result = await _useCase.ScanLibraryAsync(seeds, new[] { "/mnt/media" }, "detected", "job1", _scanJobLogs.Object);

        // Assert
        result.Processed.Should().Be(0);
        result.Skipped.Should().Be(3);
        result.Errors.Should().Be(0);
        _detector.Verify(d => d.Detect(It.IsAny<string>()), Times.Never);
    }
}