using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;

namespace PlexAutoplay.Infrastructure.PlexProxy;

/// <summary>
/// Partial do <see cref="PlexApiClient"/> com endpoints de séries
/// (catálogo paginado e episódios de uma série).
/// </summary>
public partial class PlexApiClient
{
    public async Task<PlexSeriesPage> GetSeriesAsync(string sectionKey, int containerStart, int containerSize)
    {
        using var activity = ActivitySource.StartActivity("Plex.GetSeries");
        activity?.SetTag("service.name", "plex");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.url", $"/library/sections/{sectionKey}/all");

        var startTime = DateTime.UtcNow;

        try
        {
            // NOTA: O parâmetro ?type=show foi removido porque o Plex Media Server
            // (versão 1.43.x) retorna HTTP 500 "bad lexical cast" quando esse
            // parâmetro é enviado em /library/sections/{key}/all. O filtro por
            // tipo "show" já é feito do lado do cliente no parsing da resposta.
            // NOTA 2: ?title.contains= é ignorado pelo servidor — a correspondência
            // por título é feita no cliente (FileSystemAwareSyncUseCase) sobre
            // a lista paginada de todas as séries.
            var url = $"library/sections/{sectionKey}/all";

            using var request = new HttpRequestMessage(HttpMethod.Get, await BuildUrlAsync(url));
            // Paginação delegada ao Plex via cabeçalhos de container
            request.Headers.Add("X-Plex-Container-Start", containerStart.ToString());
            request.Headers.Add("X-Plex-Container-Size", containerSize.ToString());

            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                activity?.SetTag("http.status_code", (int)response.StatusCode);
                activity?.SetTag("error", true);
                _logger.LogWarning("Plex API returned {StatusCode} for GetSeries", (int)response.StatusCode);
                return PlexSeriesPage.FailedResult($"Plex API retornou status {(int)response.StatusCode} ao buscar séries da biblioteca {sectionKey}");
            }

            activity?.SetTag("http.status_code", (int)response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var (series, totalSize) = PlexResponseParser.ParseSeries(json);

            var durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogInformation("Plex API call: GetSeries {@Data}", new { external_service = "plex", duration_ms = durationMs, status_code = (int)response.StatusCode, section_key = sectionKey, count = series.Count, total_size = totalSize });

            return new PlexSeriesPage(series, totalSize);
        }
        catch (Exception ex)
        {
            var durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
            activity?.SetTag("error", true);
            activity?.SetTag("error.message", ex.Message);
            PlexErrorCounter.Add(1, new KeyValuePair<string, object?>("service", "plex"), new KeyValuePair<string, object?>("error_type", ex.GetType().Name));
            _logger.LogError(ex, "Plex API call failed: GetSeries {@Data}", new { external_service = "plex", duration_ms = durationMs, error_type = ex.GetType().Name, section_key = sectionKey });
            return new PlexSeriesPage([], 0, Failed: true);
        }
    }

    public async Task<PlexEpisodesResult> GetSeriesEpisodesAsync(string seriesKey)
    {
        using var activity = ActivitySource.StartActivity("Plex.GetSeriesEpisodes");
        activity?.SetTag("service.name", "plex");
        activity?.SetTag("http.method", "GET");
        activity?.SetTag("http.url", $"/library/metadata/{seriesKey}/allLeaves");

        var startTime = DateTime.UtcNow;

        try
        {
            var response = await _httpClient.GetAsync(await BuildUrlAsync($"library/metadata/{seriesKey}/allLeaves"));

            if (!response.IsSuccessStatusCode)
            {
                activity?.SetTag("http.status_code", (int)response.StatusCode);
                activity?.SetTag("error", true);
                var statusCode = (int)response.StatusCode;
                var errorMessage = $"Plex API retornou status {statusCode} ao buscar episódios da série {seriesKey}. Verifique a conexão com o servidor Plex.";
                _logger.LogWarning("Plex API returned {StatusCode} for GetSeriesEpisodes", statusCode);
                return PlexEpisodesResult.FailedResult(errorMessage);
            }

            activity?.SetTag("http.status_code", (int)response.StatusCode);

            var json = await response.Content.ReadAsStringAsync();
            var episodes = PlexResponseParser.ParseSeriesEpisodes(json);

            var durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogInformation("Plex API call: GetSeriesEpisodes {@Data}", new { external_service = "plex", duration_ms = durationMs, status_code = (int)response.StatusCode, series_key = seriesKey, count = episodes.Count });

            return new PlexEpisodesResult(episodes);
        }
        catch (Exception ex)
        {
            var durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds;
            activity?.SetTag("error", true);
            activity?.SetTag("error.message", ex.Message);
            PlexErrorCounter.Add(1, new KeyValuePair<string, object?>("service", "plex"), new KeyValuePair<string, object?>("error_type", ex.GetType().Name));
            var errorMessage = $"Falha ao contatar a API do Plex ao buscar episódios da série {seriesKey}: {ex.Message}. Verifique se o servidor Plex está acessível e se o token está configurado corretamente.";
            _logger.LogError(ex, "Plex API call failed: GetSeriesEpisodes {@Data}", new { external_service = "plex", duration_ms = durationMs, error_type = ex.GetType().Name, series_key = seriesKey });
            return PlexEpisodesResult.FailedResult(errorMessage);
        }
    }
}
