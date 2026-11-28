using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Domain.Ports;
using Serilog;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de streaming de logs via Server-Sent Events (SSE).
/// </summary>
public static class LogEndpoints
{
    public static void MapLogEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/logs/stream", async (HttpContext context) =>
        {
            context.Response.Headers["Content-Type"] = "text/event-stream";
            context.Response.Headers["Cache-Control"] = "no-cache";
            context.Response.Headers["Connection"] = "keep-alive";

            var cancellationToken = context.RequestAborted;

            // Send initial connection event
            await context.Response.WriteAsync("data: {\"type\":\"connected\"}\n\n");
            await context.Response.Body.FlushAsync(cancellationToken);

            // Use a simple polling approach for log streaming
            // In a real implementation, this would use a proper log sink
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(5000, cancellationToken);
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        await context.Response.WriteAsync("data: {\"type\":\"heartbeat\"}\n\n");
                        await context.Response.Body.FlushAsync(cancellationToken);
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
