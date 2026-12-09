using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Infrastructure.Security;
using Xunit;

namespace PlexAutoplay.Tests;

/// <summary>
/// C4 — FileSystemAuthorizationService: o escopo de browse é o ancestral
/// comum mais profundo dos media roots (permite o seletor de mídia
/// descobrir e adicionar roots novos sem expor o resto do filesystem).
/// </summary>
public class FileSystemAuthorizationServiceTests
{
    private readonly Mock<IAppSettingsStore> _settingsStore = new();
    private readonly Mock<ILogger<FileSystemAuthorizationService>> _logger = new();
    private readonly FileSystemAuthorizationService _service;

    public FileSystemAuthorizationServiceTests()
    {
        _service = new FileSystemAuthorizationService(_settingsStore.Object, _logger.Object);
    }

    private void GivenRoots(params string[] roots)
    {
        _settingsStore
            .Setup(s => s.GetAsync())
            .ReturnsAsync(new AppSettingsSnapshot(
                "http://plex:32400", "token", roots, true));
    }

    [Fact]
    public async Task NoRoots_ReturnsNotConfigured()
    {
        GivenRoots();

        var result = await _service.AuthorizePathAsync("/media");

        result.MediaRootsNotConfigured.Should().BeTrue();
        result.IsAllowed.Should().BeFalse();
    }

    [Theory]
    [InlineData("/media")]
    [InlineData("/media/Animes")]
    [InlineData("/media/Animes/Tempestade/S01")]
    public async Task MultipleRoots_PathsWithinCommonAncestor_AreAllowed(string path)
    {
        GivenRoots("/media/Animes", "/media/Filmes");

        var result = await _service.AuthorizePathAsync(path);

        result.IsAllowed.Should().BeTrue();
        result.NormalizedPath.Should().Be(path);
    }

    [Theory]
    [InlineData("/etc")]
    [InlineData("/app")]
    [InlineData("/mediaX")] // prefixo parecido, nao é o mesmo
    [InlineData("/media/../../etc")] // traversal neutralizado pelo GetFullPath
    public async Task MultipleRoots_PathsOutsideCommonAncestor_AreDenied(string path)
    {
        GivenRoots("/media/Animes", "/media/Filmes");

        var result = await _service.AuthorizePathAsync(path);

        result.IsAllowed.Should().BeFalse();
        result.MediaRootsNotConfigured.Should().BeFalse();
    }

    [Theory]
    [InlineData("/media")]
    [InlineData("/media/Animes")]
    [InlineData("/media/Filmes")]
    public async Task SingleRoot_RootAndSubpaths_AreAllowed(string path)
    {
        GivenRoots("/media");

        var result = await _service.AuthorizePathAsync(path);

        result.IsAllowed.Should().BeTrue();
    }

    [Theory]
    [InlineData("/etc")]
    [InlineData("/mnt")]
    public async Task SingleRoot_PathsOutsideRoot_AreDenied(string path)
    {
        GivenRoots("/media");

        var result = await _service.AuthorizePathAsync(path);

        result.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task DisjointRoots_RestrictsToExistingRootsOnly()
    {
        GivenRoots("/mnt/animes", "/opt/filmes");

        (string path, bool expected)[] cases =
        [
            ("/mnt/animes", true),
            ("/mnt/animes/S01", true),
            ("/opt/filmes", true),
            ("/mnt", false),      // nao sobe acima dos roots
            ("/opt", false),
            ("/etc", false),
            ("/", false),         // base degenerada nao libera listing livre
        ];

        foreach (var (path, expected) in cases)
        {
            var result = await _service.AuthorizePathAsync(path);
            result.IsAllowed.Should().Be(expected, $"path {path}");
        }
    }

    [Fact]
    public async Task EmptyOrWhitespacePath_IsDenied()
    {
        GivenRoots("/media");

        (var result1, var result2) =
            (await _service.AuthorizePathAsync(""), await _service.AuthorizePathAsync("   "));

        result1.IsAllowed.Should().BeFalse();
        result2.IsAllowed.Should().BeFalse();
    }

    [Fact]
    public async Task CaseInsensitiveRootMatching_AllowsSubpathWithDifferentCase()
    {
        GivenRoots("/media/animes");

        var result = await _service.AuthorizePathAsync("/media/Animes");

        result.IsAllowed.Should().BeTrue();
    }
}
