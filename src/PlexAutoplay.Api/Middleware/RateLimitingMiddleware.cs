using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using PlexAutoplay.Application;
using PlexAutoplay.Application.Events;
using System.Threading.RateLimiting;

namespace PlexAutoplay.Api.Middleware;

/// <summary>
/// Middleware for rate limiting requests based on endpoint policies.
/// </summary>
public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IRateLimitPolicyProvider _policyProvider;
    private readonly RateLimitOptions _options;
    private readonly Dictionary<string, RateLimiter> _limiters = new();
    private readonly object _lock = new();

    public RateLimitingMiddleware(RequestDelegate next, IRateLimitPolicyProvider policyProvider, IOptions<RateLimitOptions> options)
    {
        _next = next;
        _policyProvider = policyProvider;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context, ISecurityEventLogger securityEventLogger)
    {
        var path = context.Request.Path.Value?.TrimEnd('/').ToLowerInvariant() ?? "";
        
        // Check if endpoint is exempt
        var policy = _policyProvider.GetPolicy(path);
        if (policy?.IsExempt == true)
        {
            await _next(context);
            return;
        }

        // Use default policy if none specified
        policy ??= _policyProvider.GetDefaultPolicy();

        // Determine rate limit key (user ID if authenticated, else IP)
        string key;
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            key = $"user:{context.User.Identity.Name}";
        }
        else
        {
            key = $"ip:{context.Connection.RemoteIpAddress?.ToString() ?? "unknown"}";
        }

        // Get or create limiter for this policy + key combination
        var limiterKey = $"{policy.PermitLimit}:{policy.Window.TotalSeconds}:{key}";
        RateLimiter limiter;
        lock (_lock)
        {
            if (!_limiters.TryGetValue(limiterKey, out limiter!))
            {
                limiter = CreateLimiter(policy);
                _limiters[limiterKey] = limiter;
            }
        }

        using var lease = await limiter.AcquireAsync(1, context.RequestAborted);
        
        if (lease.IsAcquired)
        {
            // Add rate limit headers
            context.Response.Headers["X-RateLimit-Limit"] = policy.PermitLimit.ToString();
            context.Response.Headers["X-RateLimit-Remaining"] = Math.Max(0, policy.PermitLimit - 1).ToString();
            context.Response.Headers["X-RateLimit-Reset"] = DateTimeOffset.UtcNow.Add(policy.Window).ToUnixTimeSeconds().ToString();
            
            await _next(context);
        }
        else
        {
            // Rate limit exceeded - log security event
            await LogRateLimitExceededAsync(securityEventLogger, context, path, key, policy);
            
            // Rate limit exceeded
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = policy.Window.TotalSeconds.ToString("F0");
            context.Response.Headers["X-RateLimit-Limit"] = policy.PermitLimit.ToString();
            context.Response.Headers["X-RateLimit-Remaining"] = "0";
            context.Response.Headers["X-RateLimit-Reset"] = DateTimeOffset.UtcNow.Add(policy.Window).ToUnixTimeSeconds().ToString();
            
            await context.Response.WriteAsJsonAsync(new { message = "Rate limit exceeded. Please try again later." }, context.RequestAborted);
        }
    }

    private RateLimiter CreateLimiter(RateLimitPolicy policy)
    {
        return new SlidingWindowRateLimiter(new SlidingWindowRateLimiterOptions
        {
            PermitLimit = policy.PermitLimit,
            Window = policy.Window,
            SegmentsPerWindow = Math.Max(1, (int)(policy.Window.TotalSeconds / 10)), // 10-second segments
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = policy.QueueLimit
        });
    }

    private async Task LogRateLimitExceededAsync(ISecurityEventLogger logger, HttpContext context, string path, string key, RateLimitPolicy policy)
    {
        var correlationId = context.Items["X-Correlation-ID"]?.ToString() ?? "unknown";
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        
        var details = new Dictionary<string, object?>
        {
            ["endpoint"] = path,
            ["client_id"] = key,
            ["limit"] = policy.PermitLimit,
            ["window_seconds"] = policy.Window.TotalSeconds
        };

        await logger.LogAsync(new SecurityEvent
        {
            EventType = "security.rate_limit.exceeded",
            UserId = context.User?.Identity?.Name ?? "anonymous",
            IpAddress = ipAddress,
            CorrelationId = correlationId,
            Outcome = "blocked",
            Details = details,
            Timestamp = DateTime.UtcNow
        });
    }
}