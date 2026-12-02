using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Domain.Ports;
using Serilog;
using System.Text.Json;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de logs (histórico e streaming via SSE).
/// </summary>
public static class LogEndpoints
{
    public static void MapLogEndpoints(this IEndpointRouteBuilder app)
    {
        // Histórico de logs com filtros e paginação
        app.MapGet("/api/logs", async (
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
            var result = logs.Select(l => new
            {
                timestamp = l.Timestamp.ToString("o"),
                level = l.Level ?? "info",
                message = l.Message ?? "",
                suggestion = l.Suggestion ?? "",
                jobId = l.JobId ?? "",
                jobStatus = l.JobStatus ?? ""
            }).ToList();
            
            var json = JsonSerializer.Serialize(result, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });
            return Results.Text(json, "application/json");
        });

        // Streaming de logs via Server-Sent Events (SSE)
        app.MapGet("/api/logs/stream", async (HttpContext context) =>
        {
            context.Response.Headers["Content-Type"] = "text/event-stream";
            context.Response.Headers["Cache-Control"] = "no-cache";
            context.Response.Headers["Connection"] = "keep-alive";

            var cancellationToken = context.RequestAborted;

            // Send initial connection event
            var connectedBytes = System.Text.Encoding.UTF8.GetBytes("data: {\"type\":\"connected\"}\n\n");
            await context.Response.BodyWriter.WriteAsync(connectedBytes, cancellationToken);
            await context.Response.BodyWriter.FlushAsync(cancellationToken);

            // Use a simple polling approach for log streaming
            // In a real implementation, this would use a proper log sink
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(5000, cancellationToken);
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        var heartbeatBytes = System.Text.Encoding.UTF8.GetBytes("data: {\"type\":\"heartbeat\"}\n\n");
                        await context.Response.BodyWriter.WriteAsync(heartbeatBytes, cancellationToken);
                        await context.Response.BodyWriter.FlushAsync(cancellationToken);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error in log stream");
                    break;
                }
            }
        });
    }
}
