using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using PlexAutoplay.Infrastructure.Telemetry;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Telemetry API endpoints: paginated log queries and SSE real-time streaming.
/// </summary>
public static class TelemetryEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static void MapTelemetryEndpoints(this IEndpointRouteBuilder app)
    {
        // Paginated log query with filters
        app.MapGet("/api/telemetry/logs", async (
            [FromServices] IMemoryLogBuffer buffer,
            string? level,
            string? traceId,
            string? text,
            int page = 1,
            int pageSize = 50) =>
        {
            if (page < 1)
                return Results.BadRequest(new { error = "Page must be >= 1" });

            if (pageSize < 1 || pageSize > 500)
                return Results.BadRequest(new { error = "PageSize must be between 1 and 500" });

            var logs = await buffer.GetRecentAsync(page, pageSize);

            var filtered = logs
                .Where(l =>
                    (level == null || string.Equals(l.Level, level, StringComparison.OrdinalIgnoreCase))
                    && (traceId == null || l.TraceId?.StartsWith(traceId, StringComparison.OrdinalIgnoreCase) == true)
                    && (text == null || l.Message.Contains(text, StringComparison.OrdinalIgnoreCase))
                )
                .Select(l => new
                {
                    timestamp = l.Timestamp,
                    level = l.Level,
                    message = l.Message,
                    traceId = l.TraceId,
                    spanId = l.SpanId,
                    properties = l.Properties
                })
                .ToList();

            return Results.Json(new
            {
                logs = filtered,
                total = filtered.Count,
                page = page,
                pageSize = pageSize
            }, JsonOptions);
        });

        // SSE real-time log streaming
        app.MapGet("/api/telemetry/logs/stream", async (HttpContext context) =>
        {
            context.Response.Headers["Content-Type"] = "text/event-stream";
            context.Response.Headers["Cache-Control"] = "no-cache";
            context.Response.Headers["Connection"] = "keep-alive";

            var cancellationToken = context.RequestAborted;
            var levelQueryStr = context.Request.Query["level"].ToString();
            var sinceQuery = context.Request.Query["since"].ToString();
            var filterLevel = string.IsNullOrEmpty(levelQueryStr) ? null : levelQueryStr;

            var logFormatter = new Func<TelemetryLogEntry, object>(l => new
            {
                timestamp = l.Timestamp,
                level = l.Level,
                message = l.Message,
                traceId = l.TraceId,
                spanId = l.SpanId,
                properties = l.Properties
            });

            // Declare outside try/finally for proper cleanup
            CancellationTokenSource? subscriptionCts = null;
            CancellationTokenSource? heartbeatCts = null;

            try
            {
                var buffer = (IMemoryLogBuffer)context.RequestServices.GetRequiredService<IMemoryLogBuffer>();

                // 1. Catch-up: send logs since `since` parameter (if provided)
                if (!string.IsNullOrEmpty(sinceQuery))
                {
                    var sinceTime = DateTime.Parse(sinceQuery);
                    var catchUpLogs = await buffer.GetSinceAsync(sinceTime);

                    foreach (var entry in catchUpLogs)
                    {
                        if (filterLevel != null && !string.Equals(entry.Level, filterLevel, StringComparison.OrdinalIgnoreCase))
                            continue;

                        var payload = new { type = "log", data = logFormatter(entry) };
                        var dataBytes = System.Text.Encoding.UTF8.GetBytes(
                            $"event: log\ndata: {System.Text.Json.JsonSerializer.Serialize(payload)}\n\n");
                        await context.Response.BodyWriter.WriteAsync(dataBytes, cancellationToken);
                    }
                }

                // 2. Send initial connected event
                var connectedBytes = System.Text.Encoding.UTF8.GetBytes(
                    "event: connected\ndata: {\"type\":\"connected\"}\n\n");
                await context.Response.BodyWriter.WriteAsync(connectedBytes, cancellationToken);
                await context.Response.BodyWriter.FlushAsync(cancellationToken);

                // 3. Subscribe for real-time entries
                subscriptionCts = buffer.SubscribeAsync(async entry =>
                {
                    if (filterLevel != null && !string.Equals(entry.Level, filterLevel, StringComparison.OrdinalIgnoreCase))
                        return;

                    var payload = new { type = "log", data = logFormatter(entry) };
                    var dataBytes = System.Text.Encoding.UTF8.GetBytes(
                        $"event: log\ndata: {System.Text.Json.JsonSerializer.Serialize(payload)}\n\n");
                    try
                    {
                        await context.Response.BodyWriter.WriteAsync(dataBytes, cancellationToken);
                    }
                    catch
                    {
                        // Response already closed
                    }
                });

                // 4. Heartbeat every 15 seconds
                heartbeatCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _ = Task.Run(async () =>
                {
                    try
                    {
                        while (!heartbeatCts.Token.IsCancellationRequested)
                        {
                            await Task.Delay(15000, heartbeatCts.Token);
                            var heartbeatBytes = System.Text.Encoding.UTF8.GetBytes(
                                "event: heartbeat\ndata: {\"type\":\"heartbeat\"}\n\n");
                            await context.Response.BodyWriter.WriteAsync(heartbeatBytes, heartbeatCts.Token);
                            await context.Response.BodyWriter.FlushAsync(heartbeatCts.Token);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // Expected on cleanup
                    }
                });

                // 5. Wait for client disconnect
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when client disconnects
            }
            finally
            {
                // 6. Cleanup: cancel subscription and stop heartbeat
                subscriptionCts?.Cancel();
                subscriptionCts?.Dispose();
                heartbeatCts?.Cancel();
                heartbeatCts?.Dispose();
                await context.Response.CompleteAsync();
            }
        });
    }
}
