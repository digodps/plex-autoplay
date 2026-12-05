using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Sync;
using System.Text.Json;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de trace para sincronização (tempo real via SSE).
/// </summary>
public static class TraceEndpoints
{
    public static void MapTraceEndpoints(this IEndpointRouteBuilder app)
    {
        // Job ativo ou mais recente
        app.MapGet("/api/sync/trace/active", async (
            [FromServices] IScanJobRepository scanJobs) =>
        {
            var job = await scanJobs.GetActiveOrLatestAsync();
            if (job == null)
            {
                return Results.Ok(new
                {
                    jobId = (string?)null,
                    status = (string?)null,
                    currentStep = (string?)null,
                    currentLibraryKey = (string?)null,
                    currentLibraryTitle = (string?)null,
                    currentSeriesKey = (string?)null,
                    currentSeriesTitle = (string?)null,
                    currentEpisodeKey = (string?)null,
                    currentEpisodeTitle = (string?)null,
                    currentSeasonNumber = (int?)null,
                    currentEpisodeNumber = (int?)null,
                    stepStartedAt = (string?)null,
                    currentMarkerStatus = (string?)null,
                    currentMarkerDetails = (string?)null,
                    currentMarkerError = (string?)null,
                    processed = 0,
                    skipped = 0,
                    errors = 0,
                    startedAt = (string?)null,
                    updatedAt = (string?)null,
                    durationSeconds = 0L
                });
            }

            var trace = new
            {
                jobId = job.JobId,
                status = job.Status,
                currentStep = job.CurrentStep,
                currentLibraryKey = job.CurrentLibraryKey,
                currentLibraryTitle = job.CurrentLibraryTitle,
                currentSeriesKey = job.CurrentSeriesKey,
                currentSeriesTitle = job.CurrentSeriesTitle,
                currentEpisodeKey = job.CurrentEpisodeKey,
                currentEpisodeTitle = job.CurrentEpisodeTitle,
                currentSeasonNumber = job.CurrentSeasonNumber,
                currentEpisodeNumber = job.CurrentEpisodeNumber,
                stepStartedAt = job.StepStartedAt?.ToString("o"),
                currentMarkerStatus = job.CurrentMarkerStatus,
                currentMarkerDetails = job.CurrentMarkerDetails,
                currentMarkerError = job.CurrentMarkerError,
                processed = job.Processed,
                skipped = job.Skipped,
                errors = job.Errors,
                startedAt = job.CreatedAt.ToString("o"),
                updatedAt = job.UpdatedAt.ToString("o"),
                durationSeconds = job.DurationSeconds
            };

            return Results.Json(trace);
        });

        // Snapshot atual do trace
        app.MapGet("/api/sync/trace/{jobId}", async (
            string jobId,
            [FromServices] IScanJobRepository scanJobs) =>
        {
            var job = await scanJobs.GetByIdAsync(jobId);
            if (job == null)
            {
                return Results.NotFound(new { error = "Job not found" });
            }

            var trace = new
            {
                jobId = job.JobId,
                status = job.Status,
                currentStep = job.CurrentStep,
                currentLibraryKey = job.CurrentLibraryKey,
                currentLibraryTitle = job.CurrentLibraryTitle,
                currentSeriesKey = job.CurrentSeriesKey,
                currentSeriesTitle = job.CurrentSeriesTitle,
                currentEpisodeKey = job.CurrentEpisodeKey,
                currentEpisodeTitle = job.CurrentEpisodeTitle,
                currentSeasonNumber = job.CurrentSeasonNumber,
                currentEpisodeNumber = job.CurrentEpisodeNumber,
                stepStartedAt = job.StepStartedAt?.ToString("o"),
                currentMarkerStatus = job.CurrentMarkerStatus,
                currentMarkerDetails = job.CurrentMarkerDetails,
                currentMarkerError = job.CurrentMarkerError,
                processed = job.Processed,
                skipped = job.Skipped,
                errors = job.Errors,
                startedAt = job.CreatedAt.ToString("o"),
                updatedAt = job.UpdatedAt.ToString("o"),
                durationSeconds = job.DurationSeconds
            };

            return Results.Json(trace);
        });

        // Streaming de trace via Server-Sent Events (SSE)
        app.MapGet("/api/sync/trace/{jobId}/stream", async (HttpContext context) =>
        {
            var jobId = context.Request.RouteValues["jobId"]?.ToString();
            if (string.IsNullOrEmpty(jobId))
            {
                context.Response.StatusCode = 400;
                return;
            }

            var scanJobs = context.RequestServices.GetRequiredService<IScanJobRepository>();

            context.Response.Headers["Content-Type"] = "text/event-stream";
            context.Response.Headers["Cache-Control"] = "no-cache";
            context.Response.Headers["Connection"] = "keep-alive";

            var cancellationToken = context.RequestAborted;

            // Send initial connection event
            var initialJob = await scanJobs.GetByIdAsync(jobId);
            if (initialJob == null)
            {
                await context.Response.WriteAsync($"data: {JsonSerializer.Serialize(new { error = "Job not found" })}\n\n");
                return;
            }

            await SendTraceEvent(context, initialJob, cancellationToken);

            // Poll for updates (in a real implementation, this would use a proper event bus)
            var lastUpdatedAt = initialJob.UpdatedAt;
            var lastStep = initialJob.CurrentStep;

            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(1000, cancellationToken); // Poll every 1 second
                    if (cancellationToken.IsCancellationRequested) break;

                    var job = await scanJobs.GetByIdAsync(jobId);
                    if (job == null) break;

                    // Only send if something changed
                    if (job.UpdatedAt > lastUpdatedAt || job.CurrentStep != lastStep)
                    {
                        await SendTraceEvent(context, job, cancellationToken);
                        lastUpdatedAt = job.UpdatedAt;
                        lastStep = job.CurrentStep ?? "";
                    }

                    // Stop if job is finished
                    if (job.Status is "completed" or "failed" or "cancelled")
                    {
                        await SendTraceEvent(context, job, cancellationToken);
                        break;
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // Log error but continue
                    break;
                }
            }
        });

        // Cancela o job de sincronização em execução (botão "Parar" da UI).
        // O SynchronizationBackgroundService recebe o OCE, marca o job como
        // "cancelled" e continua o loop da fila.
        app.MapPost("/api/sync/cancel", async (
            [FromServices] SyncCancellationManager cancellation,
            [FromServices] IScanJobRepository scanJobs) =>
        {
            var currentJobId = cancellation.CurrentJobId;
            if (currentJobId == null || !cancellation.TryCancel())
            {
                return Results.NotFound(new { error = "Nenhum job em execução para cancelar" });
            }

            // Pré-marca para a UI/SSE refletirem o estado imediatamente;
            // o serviço confirma o status ao terminar o use case.
            var job = await scanJobs.GetByIdAsync(currentJobId);
            if (job != null && job.Status == "running")
            {
                job.Status = "cancelled";
                job.UpdatedAt = DateTime.UtcNow;
                await scanJobs.UpdateAsync(job);
            }

            return Results.Ok(new { jobId = currentJobId, status = "cancelled" });
        });

        // Últimas N entradas de trace (timeline da UI)
        app.MapGet("/api/sync/trace/{jobId}/entries", async (
            string jobId,
            [FromQuery] int? limit,
            [FromServices] ISyncTraceEntryStore traceStore) =>
        {
            if (string.IsNullOrEmpty(jobId))
            {
                return Results.BadRequest(new { error = "jobId is required" });
            }

            var entries = await traceStore.GetRecentAsync(jobId, limit ?? 20);
            // Return in chronological order (oldest first for timeline display)
            var result = entries.OrderBy(e => e.Timestamp).Select(e => new
            {
                e.EventType,
                e.Title,
                e.Subtitle,
                e.Status,
                e.LibraryTitle,
                e.SeriesTitle,
                e.EpisodeKey,
                e.SeasonNumber,
                e.EpisodeNumber,
                Timestamp = e.Timestamp.ToString("o"),
                RelativeTime = GetRelativeTimeString(e.Timestamp)
            }).ToList();

            return Results.Json(result, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });
        });
    }

    private static async Task SendTraceEvent(HttpContext context, ScanJob job, CancellationToken ct)
    {
        var trace = new
        {
            jobId = job.JobId,
            status = job.Status,
            currentStep = job.CurrentStep,
            currentLibraryKey = job.CurrentLibraryKey,
            currentLibraryTitle = job.CurrentLibraryTitle,
            currentSeriesKey = job.CurrentSeriesKey,
            currentSeriesTitle = job.CurrentSeriesTitle,
            currentEpisodeKey = job.CurrentEpisodeKey,
            currentEpisodeTitle = job.CurrentEpisodeTitle,
            currentSeasonNumber = job.CurrentSeasonNumber,
            currentEpisodeNumber = job.CurrentEpisodeNumber,
            stepStartedAt = job.StepStartedAt?.ToString("o"),
            currentMarkerStatus = job.CurrentMarkerStatus,
            currentMarkerDetails = job.CurrentMarkerDetails,
            currentMarkerError = job.CurrentMarkerError,
            processed = job.Processed,
            skipped = job.Skipped,
            errors = job.Errors,
            updatedAt = job.UpdatedAt.ToString("o")
        };

        var json = JsonSerializer.Serialize(trace, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var eventBytes = System.Text.Encoding.UTF8.GetBytes($"data: {json}\n\n");
        await context.Response.BodyWriter.WriteAsync(eventBytes, ct);
        await context.Response.BodyWriter.FlushAsync(ct);
    }

    private static string GetRelativeTimeString(DateTime timestamp)
    {
        var diff = DateTime.UtcNow - timestamp;
        if (diff.TotalSeconds < 5) return "agora";
        if (diff.TotalSeconds < 60) return $"{(int)diff.TotalSeconds}s atrás";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}min atrás";
        return $"{(int)diff.TotalHours}h atrás";
    }
}