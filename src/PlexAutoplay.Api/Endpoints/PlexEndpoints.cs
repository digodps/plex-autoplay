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
        string? EpisodeRatingKey = null,
        string? ScanMode = "Default");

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
                    locations = lib.Locations ?? Array.Empty<string>(),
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
            // Remover jobs manuais anteriores para manter apenas o último na fila
            await scanJobs.RemovePendingManualJobsAsync();

            var jobId = Guid.NewGuid().ToString("N");

            // Determinar modo — valida que o filtro tem valor correspondente
            var mode = request.Mode switch
            {
                "Library" when !string.IsNullOrEmpty(request.LibraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
                "Library" => FileSystemAwareSyncUseCase.SyncMode.All, // "Library" mas sem LibraryKey → trata como All
                "Series" when !string.IsNullOrEmpty(request.SeriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
                "Series" => FileSystemAwareSyncUseCase.SyncMode.All, // "Series" mas sem SeriesKey → trata como All
                "Episode" when !string.IsNullOrEmpty(request.EpisodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
                "DeltaEpisode" when !string.IsNullOrEmpty(request.EpisodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
                "DeltaEpisode" => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode, // "DeltaEpisode" com EpisodeRatingKey já garantido
                "All" => FileSystemAwareSyncUseCase.SyncMode.All,
                _ => FileSystemAwareSyncUseCase.SyncMode.All
            };

            // Validar: se mode != All, precisa de filtro válido
            if (mode != FileSystemAwareSyncUseCase.SyncMode.All && mode != FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode)
            {
                if (mode == FileSystemAwareSyncUseCase.SyncMode.Library && string.IsNullOrEmpty(request.LibraryKey))
                    mode = FileSystemAwareSyncUseCase.SyncMode.All;
                if (mode == FileSystemAwareSyncUseCase.SyncMode.Series && string.IsNullOrEmpty(request.SeriesKey))
                    mode = FileSystemAwareSyncUseCase.SyncMode.All;
            }

            // Mapear scanMode para ScanForceMode
            var scanForce = request.ScanMode switch
            {
                "ForceAll" => FileSystemAwareSyncUseCase.ScanForceMode.ForceAll,
                "DeltaOnly" => FileSystemAwareSyncUseCase.ScanForceMode.DeltaOnly,
                "PartialOnly" => FileSystemAwareSyncUseCase.ScanForceMode.PartialOnly,
                _ => FileSystemAwareSyncUseCase.ScanForceMode.Default
            };

            // Criar job manual na fila com trace
            var job = new ScanJob
            {
                JobId = jobId,
                Status = "queued",
                Trigger = "manual",
                CurrentStep = "starting",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            if (!string.IsNullOrEmpty(request.LibraryKey))
            {
                job.CurrentLibraryKey = request.LibraryKey;
                job.CurrentStep = "catalog:library";
            }

            if (!string.IsNullOrEmpty(request.SeriesKey))
            {
                job.CurrentSeriesKey = request.SeriesKey;
                job.CurrentStep = "catalog:series";
            }

            job.ScanMode = request.ScanMode;

            await scanJobs.AddAsync(job);

            return Results.Accepted($"/api/sync/jobs/{jobId}", new { jobId, status = "queued" });
        });
    }
}
