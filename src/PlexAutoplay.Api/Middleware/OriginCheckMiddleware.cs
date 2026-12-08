namespace PlexAutoplay.Api.Middleware;

using Microsoft.AspNetCore.Http;
using PlexAutoplay.Application.Events;
using System.Threading.Tasks;

public class OriginCheckMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ISecurityEventLogger _securityEventLogger;

    // HttpMethods.Post etc. são strings LOWERCASE; Request.Method chega
    // UPPERCASE. Comparação SEMPRE case-insensitive.
    private static readonly string[] StateChangingMethods =
        [HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete, HttpMethods.Patch];

    public OriginCheckMiddleware(RequestDelegate next, ISecurityEventLogger securityEventLogger)
    {
        _next = next;
        _securityEventLogger = securityEventLogger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        var isApi = path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase);
        var isStateChanging = StateChangingMethods.Contains(
            context.Request.Method, StringComparer.OrdinalIgnoreCase);

        if (isApi && isStateChanging)
        {
            var origin = context.Request.Headers.Origin.ToString();
            if (!string.IsNullOrEmpty(origin))
            {
                // Fail-closed: Origin presente mas inválido ("null" = origem
                // opaca de iframe sandboxed, ou malformed) → bloquear.
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var originUri))
                {
                    await LogAndBlockAsync(context, origin, "invalid_origin");
                    return;
                }

                // Origin válida: deve ser same-origin (scheme+host+porta iguais)
                var requestAuthority = $"{context.Request.Scheme}://{context.Request.Host}";
                if (!string.Equals(originUri.GetLeftPart(UriPartial.Authority).ToLowerInvariant(),
                                    requestAuthority.ToLowerInvariant(),
                                    StringComparison.Ordinal))
                {
                    await LogAndBlockAsync(context, origin, "origin_mismatch");
                    return;
                }
            }
            // Sem Origin (curl, Playwright, apps nativos): permite —
            // navegadores SEMPRE enviam Origin em XHR/fetch (mesmo same-origin).
            // Ausência de Origin ⇒ não-navegador.
        }
        await _next(context);
    }

    private async Task LogAndBlockAsync(HttpContext context, string origin, string reason)
    {
        await _securityEventLogger.LogAsync(new SecurityEvent
        {
            EventType = "security.csrf.origin_rejected",
            UserId = "anonymous",
            IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            CorrelationId = context.Items["X-Correlation-ID"]?.ToString() ?? "unknown",
            Outcome = "blocked",
            Details = new Dictionary<string, object?>
            {
                ["origin"] = origin,
                ["path"] = context.Request.Path.Value,
                ["reason"] = reason,
            },
            Timestamp = DateTime.UtcNow
        });

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { errors = new[] { "forbiddenOrigin" } });
    }
}
