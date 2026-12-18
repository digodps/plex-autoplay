using FluentAssertions;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.PlexProxy;
using Xunit;

namespace PlexAutoplay.Tests;

/// <summary>
/// M12 — ImageProxyService: a construção da URL do upstream é origin-bound
/// (composição de Uri + rejeição de scheme/prefixo que escapam da origem do
/// Plex). Nenhum path inválido pode tocar o upstream (SSRF).
/// </summary>
public class ImageProxyServiceTests
{
    private readonly Mock<IAppSettingsStore> _settingsStore = new();
    private readonly FakeCacheService _cache = new();
    private readonly StubHttpHandler _handler = new([1, 2, 3]);
    private readonly ImageProxyService _service;

    public ImageProxyServiceTests()
    {
        _service = new ImageProxyService(new HttpClient(_handler), _settingsStore.Object, _cache);
    }

    private void GivenPlexUrl(string plexUrl, string token = "plex-token")
    {
        _settingsStore
            .Setup(s => s.GetAsync())
            .ReturnsAsync(new AppSettingsSnapshot(plexUrl, token, [], true));
    }

    [Fact]
    public async Task PathWithScheme_ThrowsBeforeAnyRequest()
    {
        GivenPlexUrl("http://plex:32400");

        var act = () => _service.GetImageAsync("http://evil.example/img.jpg");

        await act.Should().ThrowAsync<ArgumentException>();
        _handler.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task ProtocolRelativePath_ThrowsBeforeAnyRequest()
    {
        GivenPlexUrl("http://plex:32400");

        var act = () => _service.GetImageAsync("//evil.example/img.jpg");

        await act.Should().ThrowAsync<ArgumentException>();
        _handler.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task InvalidPlexUrl_ThrowsInvalidOperationException()
    {
        GivenPlexUrl("not a url");

        var act = () => _service.GetImageAsync("/library/1/img.jpg");

        await act.Should().ThrowAsync<InvalidOperationException>();
        _handler.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task EmptyPlexUrl_ThrowsInvalidOperationException()
    {
        GivenPlexUrl("");

        var act = () => _service.GetImageAsync("/library/1/img.jpg");

        await act.Should().ThrowAsync<InvalidOperationException>();
        _handler.RequestCount.Should().Be(0);
    }

    [Fact]
    public async Task ValidPath_ReturnsBytesAndSendsTokenToPlexOrigin()
    {
        GivenPlexUrl("http://plex:32400");

        var bytes = await _service.GetImageAsync("/library/sections/1/thumb.jpg");

        bytes.Should().Equal([1, 2, 3]);
        _handler.RequestCount.Should().Be(1);
        _handler.LastRequest!.RequestUri!.ToString().Should().Be("http://plex:32400/library/sections/1/thumb.jpg");
        _handler.LastRequest.Headers.TryGetValues("X-Plex-Token", out var token).Should().BeTrue();
        token.Should().BeEquivalentTo("plex-token");
    }

    [Fact]
    public async Task SecondCall_UsesCache()
    {
        GivenPlexUrl("http://plex:32400");

        await _service.GetImageAsync("/library/1/img.jpg");
        var second = await _service.GetImageAsync("/library/1/img.jpg");

        second.Should().Equal([1, 2, 3]);
        _handler.RequestCount.Should().Be(1);
        _cache.Count.Should().Be(1);
    }
}

/// <summary>
/// Cache em memória mínima — o mock do Moq devolve array vazio por padrão
/// para <c>byte[]?</c> e <c>Set</c> seria no-op, o que esconderia o hit de
/// cache. A fake real armazena e devolve.
/// </summary>
internal sealed class FakeCacheService : ICacheService
{
    private readonly Dictionary<string, byte[]> _entries = new();

    public int Count => _entries.Count;

    public byte[]? Get(string key) => _entries.TryGetValue(key, out var value) ? value : null;

    public void Set(string key, byte[] data, TimeSpan? expiry = null) => _entries[key] = data;

    public void Remove(string key) => _entries.Remove(key);
}

internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly byte[] _payload;

    public int RequestCount { get; private set; }
    public HttpRequestMessage? LastRequest { get; private set; }

    public StubHttpHandler(byte[] payload) => _payload = payload;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestCount++;
        LastRequest = request;
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(_payload)
        });
    }
}
