using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Ports;
using Serilog;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>Endpoints de integração com o Plex: bibliotecas, varredura, sincronização e logs.</summary>
public static class PlexEndpoints
{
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

        app.MapPost("/api/plex/libraries/{id}/scan", async (
            string id,
            [FromServices] IPlexApiClient plexClient,
            [FromServices] LibraryScanUseCase libraryScan,
            [FromServices] IScanJobRepository scanJobs,
            [FromServices] IScanJobLogStore scanJobLogs,
            [FromServices] IPathResolver pathResolver,
            [FromServices] IAppSettingsStore settings) =>
        {
            var jobId = Guid.NewGuid().ToString();
            var job = new ScanJob { JobId = jobId, Status = "queued", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
            await scanJobs.AddAsync(job);

            _ = Task.Run(async () =>
            {
                try
                {
                    job.Status = "running";
                    job.UpdatedAt = DateTime.UtcNow;
                    await scanJobs.UpdateAsync(job);

                    var librariesResult = await plexClient.GetLibrariesAsync();
                    if (librariesResult.Failed)
                    {
                        job.Status = "failed";
                        job.ErrorMessage = librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex";
                        job.UpdatedAt = DateTime.UtcNow;
                        await scanJobs.UpdateAsync(job);
                        return;
                    }
                    var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
                    await scanJobLogs.AddLogAsync(jobId, "info", $"{seriesLibraries.Count} biblioteca(s) encontrada(s)");

                    int processed = 0;
                    int skipped = 0;
                    int errors = 0;

                    foreach (var lib in seriesLibraries)
                    {
                        if (job.Status == "cancelled") break;

                        try
                        {
                            var episodesResult = await plexClient.GetEpisodesAsync(lib.Key);
                            if (episodesResult.Failed)
                            {
                                errors++;
                                await scanJobLogs.AddLogAsync(jobId, "error", $"Falha ao buscar episódios da biblioteca {lib.Key}", "Verifique conexão com Plex e tente novamente.");
                                continue;
                            }

                            var seeds = episodesResult.Episodes.Select(e => new EpisodeSeed(
                                e.RatingKey,
                                e.ParentRatingKey,
                                e.ParentIndex,
                                e.Index,
                                e.Title,
                                e.FilePath));
                            var current = await settings.GetAsync();
                            var summary = await libraryScan.ScanLibraryAsync(seeds, current.MediaRoots, origin: "detected");

                            processed += summary.Processed;
                            skipped += summary.Skipped;

                            if (summary.Skipped > 0)
                            {
                                await scanJobLogs.AddLogAsync(jobId, "skip", $"{summary.Skipped} episódio(s) pulado(s) na biblioteca {lib.Key}");
                            }
                        }
                        catch (Exception ex)
                        {
                            Log.Warning(ex, "Error scanning library {LibKey}", lib.Key);
                            errors++;
                        }
                    }

                    job.Status = "completed";
                    job.Processed = processed;
                    job.Skipped = skipped;
                    job.Errors = errors;
                    job.UpdatedAt = DateTime.UtcNow;
                    await scanJobs.UpdateAsync(job);
                }
                catch (Exception ex)
                {
                    job.Status = "failed";
                    job.ErrorMessage = ex.Message;
                    job.UpdatedAt = DateTime.UtcNow;
                    await scanJobs.UpdateAsync(job);
                }
            });

            return Results.Ok(new { job_id = jobId });
        });

        app.MapGet("/api/plex/sync/status", async ([FromServices] IScanJobRepository scanJobs, int page = 1, int pageSize = 100) =>
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 500) pageSize = 100;
            var jobs = await scanJobs.GetHistoryAsync(page, pageSize);
            return Results.Ok(jobs.Select(j => new
            {
                job_id = j.JobId,
                status = j.Status,
                processed = j.Processed,
                skipped = j.Skipped,
                errors = j.Errors,
                error = j.ErrorMessage,
                created_at = j.CreatedAt,
                updated_at = j.UpdatedAt
            }));
        });

        app.MapGet("/api/plex/sync/logs", async (
            [FromServices] IScanJobLogStore scanJobLogs,
            string? jobId,
            DateTime? from,
            DateTime? to,
            string? level,
            string? text,
            int page = 1,
            int pageSize = 100) =>
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 500) pageSize = 100;
            var logs = await scanJobLogs.GetLogsAsync(jobId, from, to, level, text, page, pageSize);
            return Results.Ok(logs.Select(l => new
            {
                timestamp = l.Timestamp,
                level = l.Level,
                message = l.Message,
                suggestion = l.Suggestion,
                jobId = l.JobId,
                jobStatus = l.JobStatus
            }));
        });
    }
}
