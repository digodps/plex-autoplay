namespace PlexAutoplay.Api.Middleware;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using PlexAutoplay.Application;
using PlexAutoplay.Application.Events;
using System.Threading.Tasks;

public class JwtAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ITokenService _tokenService;

    public JwtAuthenticationMiddleware(RequestDelegate next, ITokenService tokenService)
    {
        _next = next;
        _tokenService = tokenService;
    }

    public async Task InvokeAsync(HttpContext context, IAuthCredentialStore credentials, ISecurityEventLogger securityEventLogger)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";

        // Allow WebSocket upgrade requests
        if (context.WebSockets.IsWebSocketRequest)
        {
            await _next(context);
            return;
        }

        // Allow non-API paths (SPA routes, static files fallback)
        if (!path.StartsWith("/api/"))
        {
            await _next(context);
            return;
        }

        // Public auth endpoints (always allowed without auth)
        if (path is "/api/auth/login" or "/api/auth/setup" or "/api/auth/setup/status" or "/api/auth/setup/password" or "/api/auth/refresh" or "/api/auth/logout")
        {
            await _next(context);
            return;
        }

        // Allow health check
        if (path is "/health" or "/api/health")
        {
            await _next(context);
            return;
        }

        // /api/images/* (proxy de posters) exige sessão: sem isso, qualquer
        // um na rede faria o app buscar caminhos arbitrários no Plex com o
        // token do app (rota antes era pública).
        //
        // Allow GET /api/theme for initial load (no auth required)
        if (path == "/api/theme" && context.Request.Method == "GET")
        {
            await _next(context);
            return;
        }

        // Check for bearer token on API routes
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        if (authHeader != null && authHeader.StartsWith("Bearer "))
        {
            var token = authHeader.Substring("Bearer ".Length);
            if (_tokenService.ValidateToken(token))
            {
                await _next(context);
                return;
            }
            else
            {
                await LogTokenValidationFailureAsync(securityEventLogger, context, "invalid_signature_or_expired");
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }
        }

        // Also accept token from auth cookie (needed for EventSource/SSE)
        var cookieToken = context.Request.Cookies["auth_token"];
        if (!string.IsNullOrEmpty(cookieToken) && _tokenService.ValidateToken(cookieToken))
        {
            await _next(context);
            return;
        }
        else if (!string.IsNullOrEmpty(cookieToken))
        {
            await LogTokenValidationFailureAsync(securityEventLogger, context, "invalid_cookie_token");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        // No token provided
        await LogTokenValidationFailureAsync(securityEventLogger, context, "missing_token");
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }

    private async Task LogTokenValidationFailureAsync(ISecurityEventLogger logger, HttpContext context, string reason)
    {
        var correlationId = context.Items["X-Correlation-ID"]?.ToString() ?? "unknown";
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        
        var details = new Dictionary<string, object?>
        {
            ["reason"] = reason
        };

        await logger.LogAsync(new SecurityEvent
        {
            EventType = "auth.token.validation_failed",
            UserId = "anonymous",
            IpAddress = ipAddress,
            CorrelationId = correlationId,
            Outcome = "failure",
            Details = details,
            Timestamp = DateTime.UtcNow
        });
    }
}