using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;

namespace PlexAutoplay.Infrastructure.PlexProxy;

/// <summary>
/// Partial do <see cref="PlexApiClient"/> com endpoints de filmes
/// (catálogo paginado).
/// </summary>
public partial class PlexApiClient
{
    public async Task<PlexMoviesPage> GetMoviesAsync(string sectionKey, int containerStart, int containerSize)
    {
        using var activity = ActivitySource.StartActivity("Plex.GetMovies");
        activity?.SetTag("service.name", "plex");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.url", $"/library/sections/{sectionKey}/all");

        var startTime = DateTime.UtcNow;

        try
        {
            var url = $"library/sections/{sectionKey}/all?type=movie";

            using var request = new HttpRequestMessage(HttpMethod.Get, await BuildUrlAsync(url));
            // Paginação delegada ao Plex via cabeçalhos de container
            request.Headers.Add("X-Plex-Container-Start", containerStart.ToString());
            request.Headers.Add("X-Plex-Container-Size", containerSize.ToString());

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                activity?.SetTag("http.status_code", (int)response.StatusCode);
                activity?.SetTag("error", true);
                _logger.LogWarning("Plex API returned {StatusCode} for GetMovies", (int)response.StatusCode);
                return new PlexMoviesPage([], 0, 0, 0);
            }

            activity?.SetTag("http.status_code", (int)response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var (movies, totalSize) = PlexResponseParser.ParseMovies(json);

            var durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogInformation("Plex API call: GetMovies {@Data}", new { external_service = "plex", duration_ms = durationMs, status_code = (int)response.StatusCode, section_key = sectionKey, count = movies.Count, total_size = totalSize });

            return new PlexMoviesPage(movies, totalSize, containerStart, containerSize);
        }
        catch (Exception ex)
        {
            var durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
            activity?.SetTag("error", true);
            activity?.SetTag("error.message", ex.Message);
            PlexErrorCounter.Add(1, new KeyValuePair<string, object?>("service", "plex"), new KeyValuePair<string, object?>("error_type", ex.GetType().Name));
            _logger.LogError(ex, "Plex API call failed: GetMovies {@Data}", new { external_service = "plex", duration_ms = durationMs, error_type = ex.GetType().Name, section_key = sectionKey });
            return new PlexMoviesPage([], 0, 0, 0);
        }
    }
}