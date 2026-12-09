namespace PlexAutoplay.Infrastructure.PlexProxy;

using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;

public class ImageProxyService : IImageProxyService
{
    private readonly HttpClient _httpClient;
    private readonly IAppSettingsStore _settings;
    private readonly ICacheService _cacheService;

    public ImageProxyService(HttpClient httpClient, IAppSettingsStore settings, ICacheService cacheService)
    {
        _httpClient = httpClient;
        _settings = settings;
        _cacheService = cacheService;
    }

    public async Task<byte[]> GetImageAsync(string imagePath)
    {
        // 1. Rejeitar scheme ou path absoluto que escape do plexUrl
        if (imagePath.Contains("://") || imagePath.StartsWith("//"))
        {
            throw new ArgumentException("Invalid image path");
        }

        var settings = await _settings.GetAsync();
        var plexUrl = settings.PlexUrl.TrimEnd('/');

        // 2. Construir com Uri (não concatenação) — Uri normaliza e valida
        if (!Uri.TryCreate(plexUrl, UriKind.Absolute, out var baseUri))
        {
            throw new InvalidOperationException("Invalid Plex URL configured");
        }

        if (!Uri.TryCreate(baseUri, imagePath, out var targetUri))
        {
            throw new ArgumentException("Invalid image path");
        }

        // 3. Host/scheme do target deve ser o mesmo do plexUrl
        if (targetUri.Host != baseUri.Host || targetUri.Scheme != baseUri.Scheme)
        {
            throw new ArgumentException("Image path escapes Plex origin");
        }

        // 4. Cache key usa o path já validado (normalizado)
        var cacheKey = $"image:{plexUrl}:{targetUri.AbsolutePath}";

        var cached = _cacheService.Get(cacheKey);
        if (cached is not null)
        {
            return cached;
        }

        var request = new HttpRequestMessage(HttpMethod.Get, targetUri);
        request.Headers.Add("X-Plex-Token", settings.PlexToken);

        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var imageBytes = await response.Content.ReadAsByteArrayAsync();
        _cacheService.Set(cacheKey, imageBytes);

        return imageBytes;
    }
}
