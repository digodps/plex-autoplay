using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Context;

namespace PlexAutoplay.Api.Middleware;

/// <summary>
/// Middleware that enriches Serilog log context with OpenTelemetry trace and span IDs.
/// </summary>
public class TelemetryEnrichmentMiddleware
{
    private readonly RequestDelegate _next;

    public TelemetryEnrichmentMiddleware(RequestDelegate next)
        => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        var activity = Activity.Current;
        var traceId = (activity?.TraceId.ToString()) ?? string.Empty;
        var spanId = (activity?.SpanId.ToString()) ?? string.Empty;

        using (LogContext.PushProperty("TraceId", traceId))
        using (LogContext.PushProperty("SpanId", spanId))
        {
            await _next(context);
        }
    }
}
