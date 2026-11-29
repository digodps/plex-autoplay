using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Ports;
using Serilog;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>Endpoints de integração com o Plex: bibliotecas e sincronização assíncrona.</summary>
public static class PlexEndpoints
{
    public record SyncRequest(
        string Mode = "All",
        string? LibraryKey = null,
        string? SeriesKey = null,
        string? EpisodeRatingKey = null);

    public static void MapPlexEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/plex/libraries", async ([FromServices] IPlexApiClient plexClient) =>
        {
            var result = await plexClient.GetLibrariesAsync();
            if (result.Failed) return Results.Problem(result.ErrorMessage ?? "Não foi possível consultar as bibliotecas no Plex. Verifique a conexão com o servidor e tente novamente.", statusCode: 502);

            var showLibraries = result.Libraries.Where(l => l.Type == "show").ToList();
            var enriched = new List<object>();

            foreach (var lib in showLibraries)
            {
                var seriesResult = await plexClient.GetSeriesAsync(lib.Key, 0, 1);
                var seriesCount = seriesResult.Failed ? 0 : seriesResult.TotalSize;
                enriched.Add(new
                {
                    key = lib.Key,
                    title = lib.Title,
                    type = lib.Type,
                    agent = lib.Agent,
                    seriesCount,
                    lastScan = lib.UpdatedAt.HasValue
                        ? DateTimeOffset.FromUnixTimeSeconds(lib.UpdatedAt.Value).ToString("o")
                        : null
                });
            }

            return Results.Ok(enriched);
        });

        app.MapPost("/api/sync/run", async (
            [FromServices] IScanJobRepository scanJobs,
            [FromServices] IServiceProvider serviceProvider,
            [FromBody] SyncRequest request,
            CancellationToken ct) =>
        {
            // Remove jobs manuais anteriores (queued ou running) para manter apenas o último na fila
            await scanJobs.RemovePendingManualJobsAsync();

            var jobId = Guid.NewGuid().ToString("N");

            // Cria job manual na fila
            var job = new ScanJob
            {
                JobId = jobId,
                Status = "queued",
                Trigger = "manual",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            await scanJobs.AddAsync(job);

            // Fire-and-forget: dispara execução em background (será processado pelo background service ou worker)
            return Results.Accepted($"/api/sync/jobs/{jobId}", new { jobId, status = "queued" });
        })
        .AllowAnonymous();
    }
}
