using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Tests;

public class FileSystemAwareSyncUseCaseTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _rootA; // biblioteca Animes
    private readonly string _rootB; // biblioteca Animes Dublados

    private readonly Mock<IPlexApiClient> _plexClient = new();
    private readonly Mock<ILibraryRepository> _libraryRepo = new();
    private readonly Mock<ISeriesRepository> _seriesRepo = new();
    private readonly Mock<ISeriesEpisodeRepository> _episodeRepo = new();
    private readonly Mock<IMarkerRepository> _markerRepo = new();
    private readonly Mock<IMarkerDetector> _detector = new();
    private readonly Mock<IPathResolver> _pathResolver = new();
    private readonly Mock<IScanJobRepository> _scanJobs = new();
    private readonly Mock<IScanJobLogStore> _scanJobLogs = new();
    private readonly Mock<ISyncTraceEntryStore> _traceEntries = new();
    private readonly Mock<ILogger<FileSystemAwareSyncUseCase>> _logger = new();

    private readonly LibraryLocationResolver _libraryResolver = new();

    public FileSystemAwareSyncUseCaseTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "plex-autoplay-sync-tests", Guid.NewGuid().ToString());
        _rootA = Path.Combine(_tempDir, "Animes");
        _rootB = Path.Combine(_tempDir, "Animes Dublados");
        Directory.CreateDirectory(Path.Combine(_rootA, "Black Clover", "Temporada 2"));
        Directory.CreateDirectory(Path.Combine(_rootB, "[Oshi no Ko]", "Temporada 1"));

        var blackCloverEp1 = Path.Combine(_rootA, "Black Clover", "Temporada 2", "Black Clover 2 -01.mp4");
        var blackCloverEp2 = Path.Combine(_rootA, "Black Clover", "Temporada 2", "Black Clover 2-02.mp4");
        var oshiNoKoEp1 = Path.Combine(_rootB, "[Oshi no Ko]", "Temporada 1", "[Oshi no Ko] Dublado -01.mp4");
        foreach (var f in new[] { blackCloverEp1, blackCloverEp2, oshiNoKoEp1 })
            File.WriteAllText(f, "dummy");

        // Resolvers
        _pathResolver.Setup(p => p.Resolve(It.IsAny<IReadOnlyList<string>>(), It.IsAny<string>()))
            .Returns<IReadOnlyList<string>, string>((_, p) => p);

        // Repositórios default
        _libraryRepo.Setup(r => r.GetByRatingKeyAsync(It.IsAny<string>())).ReturnsAsync((Library?)null);
        _markerRepo.Setup(r => r.ExistsAsync(It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(false);
        _markerRepo.Setup(r => r.GetAllExistingMarkerPairsAsync()).ReturnsAsync(new HashSet<(string RatingKey, string Kind)>());
        // UpsertEpisodeWithMarkersAsync returns the number of markers inserted
        _episodeRepo.Setup(e => e.UpsertEpisodeWithMarkersAsync(
            It.IsAny<SeriesEpisode>(),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()))
            .Returns((SeriesEpisode _, System.Collections.Generic.IEnumerable<Marker> markers) =>
            {
                var count = markers?.Count() ?? 0;
                return Task.FromResult(count);
            });

        // Detector: um marcador intro por arquivo
        _detector.Setup(d => d.Detect(It.IsAny<string>()))
            .Returns(new[] { new Marker { RatingKey = "", Kind = "intro", StartMs = 0, EndMs = 1000 } });

        // Plex client
        var libraries = new[]
        {
            new PlexLibraryDto("6", "Animes", "show", "tv.plex.agents.series", null, new[] { _rootA }),
            new PlexLibraryDto("5", "Animes Dublados", "show", "tv.plex.agents.series", null, new[] { _rootB }),
        };
        _plexClient.Setup(c => c.GetLibrariesAsync()).ReturnsAsync(new PlexLibrariesResult(libraries));

        var blackCloverSeries = new PlexSeriesDto("5250", "Black Clover", "summary", "thumb", "Drama");
        var oshiNoKoSeries = new PlexSeriesDto("4779", "[Oshi no Ko]", "summary", "thumb", "Drama");
        _plexClient.Setup(c => c.GetSeriesAsync("6", It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new PlexSeriesPage(new[] { blackCloverSeries }, 1));
        _plexClient.Setup(c => c.GetSeriesAsync("5", It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync(new PlexSeriesPage(new[] { oshiNoKoSeries }, 1));

        // Episódios por série — fpath aponta para os arquivos reais no disco
        _plexClient.Setup(c => c.GetSeriesEpisodesAsync("5250"))
            .ReturnsAsync(new PlexEpisodesResult(new[]
            {
                new PlexEpisodeDto("ep-1", "Ep 1", 2, 1, blackCloverEp1),
                new PlexEpisodeDto("ep-2", "Ep 2", 2, 2, blackCloverEp2),
            }));
        _plexClient.Setup(c => c.GetSeriesEpisodesAsync("4779"))
            .ReturnsAsync(new PlexEpisodesResult(new[]
            {
                new PlexEpisodeDto("ep-3", "Ep 1", 1, 1, oshiNoKoEp1),
            }));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    [Fact]
    public async Task Sync_FindsSeriesInCorrectLibraries_NotOnlyFirstLibrary()
    {
        // Arrange — uma série por biblioteca (a segunda tem título similar ao de outra biblioteca)
        var useCase = CreateUseCase();

        // Act
        var result = await useCase.RunAsync(new FileSystemAwareSyncUseCase.SyncRequest(FileSystemAwareSyncUseCase.SyncMode.All), new[] { _rootA, _rootB });

        // Assert — ambas as bibliotecas processadas
        result.SeriesScanned.Should().Be(2, "uma série por biblioteca");
        result.EpisodesScanned.Should().Be(3);

        // A série da biblioteca SEGUNDA (Animes Dublados) deve ter sido persistida com a biblioteca correta
        _seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "4779" && s.LibraryRatingKey == "5")), Times.Once);
        // A série da biblioteca PRIMEIRA (Animes) deve ter sido persistida com a biblioteca correta
        _seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "5250" && s.LibraryRatingKey == "6")), Times.Once);

        // Marcadores detectados para episódios de AMBAS as bibliotecas
        result.MarkersDetected.Should().Be(3, "uma intro por episódio (2 no Animes + 1 no Animes Dublados)");
        _episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3"),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
    }

    [Fact]
    public async Task Sync_ParsesFileNamesWithoutSeasonToken()
    {
        // Arrange — os padrões "Título 2 -01" e "Título -01" não contêm token S/season
        var useCase = CreateUseCase();

        // Act
        var result = await useCase.RunAsync(new FileSystemAwareSyncUseCase.SyncRequest(FileSystemAwareSyncUseCase.SyncMode.All), new[] { _rootA, _rootB });

        // Assert — episódios de S2 (folder) parseados do nome do arquivo
        _episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-1" && s.SeasonNumber == 2 && s.EpisodeNumber == 1),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
        _episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-2" && s.SeasonNumber == 2 && s.EpisodeNumber == 2),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
        // Episódio da série de outra biblioteca (folder Temporada 1)
        _episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3" && s.SeasonNumber == 1 && s.EpisodeNumber == 1),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
    }

    [Fact]
    public async Task Sync_InLibraryMode_OnlyProcessesRequestedLibrary()
    {
        // Arrange — modos Library (animes) devem ignorar a biblioteca dublada
        var useCase = CreateUseCase();

        // Act
        var result = await useCase.RunAsync(new FileSystemAwareSyncUseCase.SyncRequest(FileSystemAwareSyncUseCase.SyncMode.Library, LibraryKey: "6"), new[] { _rootA, _rootB });

        // Debug: mostrar o que aconteceu
        System.Console.Error.WriteLine($"[DEBUG] SeriesScanned={result.SeriesScanned}, EpisodesScanned={result.EpisodesScanned}, MarkersDetected={result.MarkersDetected}, EpisodesProcessed={result.EpisodesProcessed}, EpisodesSkipped={result.EpisodesSkipped}, EpisodesErrors={result.EpisodesErrors}");

        // Assert — apenas a série da biblioteca 6 (Animes)
        result.SeriesScanned.Should().Be(1);
        _seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "5250" && s.LibraryRatingKey == "6")), Times.Once);
        _seriesRepo.Verify(r => r.UpsertAsync(It.Is<Series>(s => s.RatingKey == "4779")), Times.Never);
        // Marcadores: 2 episódios × 1 marcador (intro) = 2
        result.MarkersDetected.Should().Be(2, $"SeriesScanned={result.SeriesScanned}, EpisodesScanned={result.EpisodesScanned}, EpisodesProcessed={result.EpisodesProcessed}, EpisodesErrors={result.EpisodesErrors}");
    }

    [Fact]
    public async Task Sync_FindsOnlyRequestedSeriesInSeriesMode()
    {
        // Arrange — modos Series para série da biblioteca dublada
        var useCase = CreateUseCase();

        // Act
        var result = await useCase.RunAsync(new FileSystemAwareSyncUseCase.SyncRequest(FileSystemAwareSyncUseCase.SyncMode.Series, SeriesKey: "4779"), new[] { _rootA, _rootB });

        // Assert — apenas o episódio da série alvo é processado
        result.SeriesScanned.Should().Be(1);
        _episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-3"),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Once);
        _episodeRepo.Verify(e => e.UpsertEpisodeWithMarkersAsync(
            It.Is<SeriesEpisode>(s => s.RatingKey == "ep-1"),
            It.IsAny<System.Collections.Generic.IEnumerable<Marker>>()), Times.Never);
    }

    private FileSystemAwareSyncUseCase CreateUseCase()
    {
        return new FileSystemAwareSyncUseCase(
            _plexClient.Object,
            _libraryRepo.Object,
            _seriesRepo.Object,
            _episodeRepo.Object,
            _markerRepo.Object,
            _detector.Object,
            _pathResolver.Object,
            _scanJobs.Object,
            _scanJobLogs.Object,
            _traceEntries.Object,
            _logger.Object,
            _libraryResolver);
    }
}
