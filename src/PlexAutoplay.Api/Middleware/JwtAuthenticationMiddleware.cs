namespace PlexAutoplay.Api.Middleware;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using PlexAutoplay.Application;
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

    public async Task InvokeAsync(HttpContext context, IAuthCredentialStore credentials)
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
        if (path is "/api/auth/login" or "/api/auth/setup" or "/api/auth/setup/status" or "/api/auth/setup/password")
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

        // Allow image proxy requests (public content)
        if (path.StartsWith("/api/images/"))
        {
            await _next(context);
            return;
        }

        // Allow GET /api/theme for initial load (no auth required)
        if (path == "/api/theme" && context.Request.Method == "GET")
        {
            await _next(context);
            return;
        }

        // Allow sync trigger (fire-and-forget job creation)
        if (path == "/api/sync/run" && context.Request.Method == "POST")
        {
            await _next(context);
            return;
        }

        // Allow job status polling (no auth required for own job status)
        if (path.StartsWith("/api/sync/jobs/") && context.Request.Method == "GET")
        {
            await _next(context);
            return;
        }

        // Allow trace endpoints (real-time sync progress)
        if (path.StartsWith("/api/sync/trace/") && context.Request.Method == "GET")
        {
            await _next(context);
            return;
        }

        // Conditional: allow filesystem & Plex identity only while not configured
        // (for initial setup wizard)
        if ((path is "/api/filesystem/directories" or "/api/plex/identity") &&
            !await credentials.IsConfiguredAsync())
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
        }

        // Also accept token from auth cookie (needed for EventSource/SSE)
        var cookieToken = context.Request.Cookies["auth_token"];
        if (!string.IsNullOrEmpty(cookieToken) && _tokenService.ValidateToken(cookieToken))
        {
            await _next(context);
            return;
        }

        // Also accept token from query string (for EventSource which can't send headers/cookies cross-origin)
        var queryToken = context.Request.Query["access_token"].FirstOrDefault();
        if (!string.IsNullOrEmpty(queryToken) && _tokenService.ValidateToken(queryToken))
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    }
}