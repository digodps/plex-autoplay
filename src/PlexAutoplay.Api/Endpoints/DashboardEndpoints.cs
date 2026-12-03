using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoint de resumo do painel: contagens do catálogo (bibliotecas, séries,
/// episódios e marcadores), sessões ativas e último processamento.
/// </summary>
public static class DashboardEndpoints
{
    public static void MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/dashboard/summary", async (
            [FromServices] ILibraryRepository libraries,
            [FromServices] ISeriesRepository series,
            [FromServices] ISeriesEpisodeRepository episodes,
            [FromServices] IMarkerRepository markers,
            [FromServices] ISkipMonitor monitor,
            [FromServices] IScanJobRepository scanJobs) =>
        {
            var last = await scanJobs.GetLatestAsync();
            return Results.Ok(new
            {
                libraries = await libraries.GetCountAsync(),
                series = await series.GetTotalCountAsync(),
                episodes = await episodes.GetTotalCountAsync(),
                markers = await markers.GetCountAsync(),
                activeSessions = monitor.Sessions.Count,
                lastProcessing = last is null ? null : new
                {
                    status = last.Status,
                    processed = last.Processed,
                    skipped = last.Skipped,
                    errors = last.Errors,
                    startedAt = last.CreatedAt,
                    finishedAt = last.UpdatedAt
                }
            });
        });

        // Lista de todos os jobs
        app.MapGet("/api/sync/jobs", async ([FromServices] IScanJobRepository scanJobs) =>
        {
            var jobs = await scanJobs.GetAllAsync();
            return Results.Ok(jobs.Select(j => new
            {
                j.JobId,
                j.Status,
                j.Trigger,
                j.CurrentStep,
                j.Processed,
                j.Skipped,
                j.Errors,
                j.ErrorMessage,
                j.CreatedAt,
                j.UpdatedAt,
                j.DurationSeconds
            }));
        });

        // Detalhes de um job específico
        app.MapGet("/api/sync/jobs/{jobId}", async (
            string jobId,
            [FromServices] IScanJobRepository scanJobs) =>
        {
            var job = await scanJobs.GetByIdAsync(jobId);
            if (job == null) return Results.NotFound(new { error = "Job não encontrado" });

            return Results.Ok(new
            {
                jobId = job.JobId,
                status = job.Status,
                trigger = job.Trigger,
                processed = job.Processed,
                skipped = job.Skipped,
                errors = job.Errors,
                errorMessage = job.ErrorMessage,
                startedAt = job.CreatedAt,
                finishedAt = job.UpdatedAt,
                durationSeconds = job.DurationSeconds
            });
        });
    }
}
