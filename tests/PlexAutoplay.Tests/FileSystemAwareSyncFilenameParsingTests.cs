using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace PlexAutoplay.Tests;

/// <summary>
/// Testes de parsing de nomes de arquivo contra os padrões reais encontrados no disco
/// (sem token S/season, com sufixo "es-NN", etc.).
/// </summary>
public class FileSystemAwareSyncFilenameParsingTests : IDisposable
{
    private readonly string _tempDir;
    private string _root = "";
    private readonly List<string> _files = [];

    public FileSystemAwareSyncFilenameParsingTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "plex-autoplay-parse-tests", Guid.NewGuid().ToString());
        _root = Path.Combine(_tempDir, "Animes");
        var seriesDir = Path.Combine(_root, "Black Clover", "Temporada 2");
        Directory.CreateDirectory(seriesDir);

        var names = new[]
        {
            "Black Clover 2 -01.mp4",   // padrão "Título 2 -01"
            "Black Clover 2 -02.mp4",   // padrão "Título 2 -01"
            "Demons Crest -  3  es-03.mp4", // sufixo "es-NN" — S/season não existe
            "Hotaru no Yomeiri-07.mp4",  // apenas episódio
        };

        foreach (var name in names)
        {
            var path = Path.Combine(seriesDir, name);
            File.WriteAllText(path, "dummy");
            _files.Add(path);
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [Fact]
    public async Task Sync_ParsesRealDiskFileNames_IntoSeasonAndEpisode()
    {
        // Arrange
        var plexClient = new Mock<IPlexApiClient>();
        var libraryRepo = new Mock<ILibraryRepository>();
        var seriesRepo = new Mock<ISeriesRepository>();
        var episodeRepo = new Mock<ISeriesEpisodeRepository>();
        var markerRepo = new Mock<IMarkerRepository>();
        var detector = new Mock<IMarkerDetector>();
        var pathResolver = new Mock<IPathResolver>();
        var scanJobs = new Mock<IScanJobRepository>();
        var scanJobLogs = new Mock<IScanJobLogStore>();
        var logger = new Mock<ILogger<FileSystemAwareSyncUseCase>>();
        var libraryResolver = new LibraryLocationResolver();

        pathResolver
            .Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))
            .Returns<IReadOnlyList<string>, string>((_, p) => p);

        libraryRepo.Setup(r => r.GetByRatingKeyAsync(It.IsAny<string>())).ReturnsAsync((Library?)null);
        markerRepo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
        markerRepo.Setup(r => r.GetAllExistingMarkerPairsAsync()).ReturnsAsync(new HashSet<(string RatingKey, string Kind)>());
        detector
            .Setup(d => d.Detect(It.IsAny<string>()))
            .Returns(new[] { new Marker { RatingKey = "", Kind = "intro", StartMs = 0, EndMs = 1000 } });

        var library = new PlexLibraryDto("6", "Animes", "show", "tv.plex.agents.series", null, new[] { _root });
        plexClient.Setup(c => c.GetLibrariesAsync()).ReturnsAsync(new PlexLibrariesResult(new[] { library }));

        var blackClover = new PlexSeriesDto("5250", "Black Clover", "summary", "thumb", "Drama");
        plexClient.Setup(c => c.GetSeriesAsync("6", It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new PlexSeriesPage(new[] { blackClover }, 1));

        // Episódios devolvidos pelo Plex (path = arquivo real no disco)
        plexClient.Setup(c => c.GetSeriesEpisodesAsync("5250"))
            .ReturnsAsync(new PlexEpisodesResult(new[]
            {
                new PlexEpisodeDto("ep-1", "Ep 1", 2, 1, _files[0]),  // Black Clover 2 -01 → (2,1)
                new PlexEpisodeDto("ep-2", "Ep 2", 2, 2, _files[1]),  // Black Clover 2 -02 → (2,2)
                new PlexEpisodeDto("ep-3", "Ep 3", 2, 3, _files[2]),  // Demons Crest es-03 → (2,3)
                new PlexEpisodeDto("ep-7", "Ep 7", 2, 7, _files[3]),  // Hotaru no Yomeiri-07 → (2,7)
            }));

        var traceEntries = new Mock<ISyncTraceEntryStore>();
        var useCase = new FileSystemAwareSyncUseCase(
            plexClient.Object, libraryRepo.Object, seriesRepo.Object, episodeRepo.Object,
            markerRepo.Object, detector.Object, pathResolver.Object, scanJobs.Object,
            scanJobLogs.Object, traceEntries.Object, logger.Object, libraryResolver);

        // Act
        var result = await useCase.RunAsync(
            new FileSystemAwareSyncUseCase.SyncRequest(FileSystemAwareSyncUseCase.SyncMode.All),
            new[] { _root });

        // Assert
        result.EpisodesScanned.Should().Be(4, "os 4 arquivos devem ser parseados (temporada 2 via pasta)");

        episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-1" && s.SeasonNumber == 2 && s.EpisodeNumber == 1),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
        episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-2" && s.SeasonNumber == 2 && s.EpisodeNumber == 2),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
        episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3" && s.SeasonNumber == 2 && s.EpisodeNumber == 3),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
        episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-7" && s.SeasonNumber == 2 && s.EpisodeNumber == 7),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
    }
}
