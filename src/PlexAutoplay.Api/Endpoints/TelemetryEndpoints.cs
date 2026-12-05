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

            // Normalize filter: map frontend aliases to Serilog level names
            string? normalizedLevel = level?.ToLowerInvariant() switch
            {
                "info" or "information" => "INFORMATION",
                "warn" or "warning" => "WARNING",
                "debug" => "DEBUG",
                "error" => "ERROR",
                "fatal" => "FATAL",
                _ => level?.ToUpperInvariant()
            };

            var logs = await buffer.GetRecentAsync(page, pageSize);

            var filtered = logs
                .Where(l =>
                    (normalizedLevel == null || string.Equals(l.Level, normalizedLevel, StringComparison.Ordinal))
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
            var traceIdQuery = context.Request.Query["traceId"].ToString();
            var textQuery = context.Request.Query["text"].ToString();
            var filterLevel = string.IsNullOrEmpty(levelQueryStr) ? null : levelQueryStr;

            // Normalize filter: map frontend aliases to Serilog level names
            string? normalizedLevel = filterLevel?.ToLowerInvariant() switch
            {
                "info" or "information" => "INFORMATION",
                "warn" or "warning" => "WARNING",
                "debug" => "DEBUG",
                "error" => "ERROR",
                "fatal" => "FATAL",
                _ => filterLevel?.ToUpperInvariant()
            };

            // Filter helpers
            bool MatchesFilterLevel(TelemetryLogEntry e) =>
                normalizedLevel == null || string.Equals(e.Level, normalizedLevel, StringComparison.Ordinal);

            bool MatchesFilterTraceId(TelemetryLogEntry e) =>
                traceIdQuery == null || e.TraceId != null && e.TraceId.StartsWith(traceIdQuery, StringComparison.OrdinalIgnoreCase);

            bool MatchesFilterText(TelemetryLogEntry e) =>
                textQuery == null || e.Message.Contains(textQuery, StringComparison.OrdinalIgnoreCase);

            bool MatchesAllFilters(TelemetryLogEntry e) =>
                MatchesFilterLevel(e) && MatchesFilterTraceId(e) && MatchesFilterText(e);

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

                // 1. Catch-up: send last logs from buffer (always) + logs since `since` parameter (if provided)
                {
                    // Always send last 50 logs from buffer, filtered
                    var lastLogs = await buffer.GetRecentAsync(1, 50);

                    foreach (var entry in lastLogs)
                    {
                        // If `since` is provided, only include logs AFTER since time
                        if (!string.IsNullOrEmpty(sinceQuery))
                        {
                            try
                            {
                                var sinceTime = DateTime.Parse(sinceQuery);
                                if (entry.Timestamp <= sinceTime)
                                    continue;
                            }
                            catch
                            {
                                // Invalid since format, skip the time filter
                            }
                        }

                        if (!MatchesAllFilters(entry))
                            continue;

                        var payload = new { type = "log", data = logFormatter(entry) };
                        var dataBytes = System.Text.Encoding.UTF8.GetBytes(
                            $"event: log\ndata: {System.Text.Json.JsonSerializer.Serialize(payload)}\n\n");
                        await context.Response.BodyWriter.WriteAsync(dataBytes, cancellationToken);
                    }

                    // If `since` is provided, also send logs from the ring buffer since that time
                    if (!string.IsNullOrEmpty(sinceQuery))
                    {
                        DateTime sinceTime;
                        try
                        {
                            sinceTime = DateTime.Parse(sinceQuery);
                        }
                        catch
                        {
                            sinceTime = DateTime.MinValue;
                        }

                        var catchUpLogs = await buffer.GetSinceAsync(sinceTime);

                        foreach (var entry in catchUpLogs)
                        {
                            if (entry.Timestamp <= sinceTime)
                                continue;

                            if (!MatchesAllFilters(entry))
                                continue;

                            var payload = new { type = "log", data = logFormatter(entry) };
                            var dataBytes = System.Text.Encoding.UTF8.GetBytes(
                                $"event: log\ndata: {System.Text.Json.JsonSerializer.Serialize(payload)}\n\n");
                            await context.Response.BodyWriter.WriteAsync(dataBytes, cancellationToken);
                        }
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
                    // Apply since filter to real-time entries
                    if (!string.IsNullOrEmpty(sinceQuery))
                    {
                        try
                        {
                            var sinceTime = DateTime.Parse(sinceQuery);
                            if (entry.Timestamp <= sinceTime)
                                return;
                        }
                        catch
                        {
                            // Invalid since format, skip the filter
                        }
                    }

                    if (!MatchesAllFilters(entry))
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
