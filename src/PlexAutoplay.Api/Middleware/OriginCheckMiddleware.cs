namespace PlexAutoplay.Api.Middleware;

using Microsoft.AspNetCore.Http;
using PlexAutoplay.Application.Events;
using System.Threading.Tasks;

public class OriginCheckMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ISecurityEventLogger _securityEventLogger;
    private readonly IReadOnlyCollection<string> _allowedOrigins;

    // HttpMethods.Post etc. são strings LOWERCASE; Request.Method chega
    // UPPERCASE. Comparação SEMPRE case-insensitive.
    private static readonly string[] StateChangingMethods =
        [HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete, HttpMethods.Patch];

    public OriginCheckMiddleware(
        RequestDelegate next,
        ISecurityEventLogger securityEventLogger,
        IReadOnlyCollection<string> allowedOrigins)
    {
        _next = next;
        _securityEventLogger = securityEventLogger;
        _allowedOrigins = allowedOrigins ?? Array.Empty<string>();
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

                var originAuthority = originUri.GetLeftPart(UriPartial.Authority).ToLowerInvariant();

                // Same-origin (scheme+host+porta iguais) → permite.
                var requestAuthority = $"{context.Request.Scheme}://{context.Request.Host}".ToLowerInvariant();
                var isSameOrigin = originAuthority == requestAuthority;

                // Cross-origin listado em CORS_ORIGINS (ex.: Vite dev server) →
                // permite. O CORS já autoriza essas origens para o API; o check
                // de Origin deve ser coerente com a política CORS (senão a
                // política CORS aceita e o OriginCheck bloqueia o mesmo cliente
                // legítimo). Falta de CORS_ORIGINS (produção) → só same-origin.
                var isAllowedOrigin = !isSameOrigin && IsAllowedOrigin(originAuthority);

                if (!isSameOrigin && !isAllowedOrigin)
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

    private bool IsAllowedOrigin(string originAuthority)
    {
        foreach (var allowed in _allowedOrigins)
        {
            var trimmed = allowed.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                continue;
            }

            // Normaliza p/ autoridade (scheme+host+porta), ignorando barra
            // final ou path que possa ter entrado na config.
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var allowedUri)
                && allowedUri.GetLeftPart(UriPartial.Authority).ToLowerInvariant() == originAuthority)
            {
                return true;
            }
        }

        return false;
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
