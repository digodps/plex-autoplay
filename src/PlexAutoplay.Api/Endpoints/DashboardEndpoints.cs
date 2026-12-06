using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Application.UseCases;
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
        // GET /api/dashboard/summary — resumo com contagens e lastSyncAt
        app.MapGet("/api/dashboard/summary", async (
            [FromServices] ILibraryRepository libraries,
            [FromServices] ISeriesRepository series,
            [FromServices] ISeriesEpisodeRepository episodes,
            [FromServices] IMarkerRepository markers,
            [FromServices] ISkipMonitor monitor,
            [FromServices] IScanJobRepository scanJobs) =>
        {
            var last = await scanJobs.GetLatestAsync();

            // lastSyncAt: updatedAt do último job com status "completed"
            string? lastSyncAt = null;
            if (last is not null && last.Status == "completed")
            {
                lastSyncAt = last.UpdatedAt.ToString("o");
            }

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
                },
                lastSyncAt
            });
        });

        // POST /api/dashboard/refresh — dispara sincronização completa (catálogo + marcadores)
        app.MapPost("/api/dashboard/refresh", async (
            [FromServices] IScanJobRepository scanJobs,
            [FromServices] IServiceProvider serviceProvider,
            [FromServices] ILogger logger,
            CancellationToken ct) =>
        {
            // Verificar se já existe um job refresh pendente ou rodando (evita duplicação)
            var allJobs = await scanJobs.GetAllAsync();
            var existingRefreshJob = allJobs
                .FirstOrDefault(j => j.Trigger == "refresh" && (j.Status == "queued" || j.Status == "running"));

            if (existingRefreshJob != null)
            {
                logger.LogInformation("Refresh já em andamento, reutilizando job {JobId}", existingRefreshJob.JobId);
                return Results.Accepted($"/api/sync/jobs/{existingRefreshJob.JobId}", new { jobId = existingRefreshJob.JobId, status = existingRefreshJob.Status });
            }

            // Limpar jobs manuais antigos antes de criar novo
            await scanJobs.RemovePendingManualJobsAsync();

            var jobId = Guid.NewGuid().ToString("N");

            var job = new ScanJob
            {
                JobId = jobId,
                Status = "queued",
                Trigger = "refresh",
                CurrentStep = "starting",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            try
            {
                await scanJobs.AddAsync(job);
            }
            catch
            {
                throw;
            }

            // Executar sincronização em background (não bloqueia a resposta)
            _ = Task.Run(async () =>
            {
                try
                {
                    var syncUseCase = serviceProvider.GetRequiredService<SynchronizationUseCase>();
                    await syncUseCase.RunAsync(jobId, ct);
                }
                catch (OperationCanceledException)
                {
                    // Job foi cancelado — ignorar
                }
                catch (Exception ex)
                {
                    // Registrar falha no job
                    try
                    {
                        var existingJob = await scanJobs.GetByIdAsync(jobId);
                        if (existingJob != null && existingJob.Status != "completed")
                        {
                            existingJob.Status = "failed";
                            existingJob.ErrorMessage = ex.Message;
                            existingJob.UpdatedAt = DateTime.UtcNow;
                            await scanJobs.UpdateAsync(existingJob);
                        }
                    }
                    catch (Exception updateEx)
                    {
                        // Log interno: falha ao atualizar status não perde a exception original
                        logger.LogWarning(updateEx,
                            "Failed to update job {JobId} to failed status", jobId);
                    }
                }
            }, ct);

            return Results.Accepted($"/api/sync/jobs/{jobId}", new { jobId, status = "queued" });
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
