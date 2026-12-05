namespace PlexAutoplay.Api.Middleware;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using PlexAutoplay.Api.Configuration;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Middleware for Content Security Policy with per-request nonce generation.
/// </summary>
public class CspMiddleware
{
    private readonly RequestDelegate _next;
    private readonly CspOptions _options;
    private const string NonceKey = "CspNonce";

    // Paths that use server-sent events (streaming).
    // For these paths, skip body buffering — the response body must be written
    // directly to the real Response.Body so FlushAsync actually sends data to the client.
    private static readonly string[] StreamingPaths = [
        "/api/sync/trace/",
        "/api/telemetry/logs/stream",
    ];

    public CspMiddleware(RequestDelegate next, IOptions<CspOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Generate a secure random nonce for this request
        var nonceBytes = RandomNumberGenerator.GetBytes(32);
        var nonce = Convert.ToBase64String(nonceBytes);
        
        // Store nonce in HttpContext.Items for use by views/SPA
        context.Items[NonceKey] = nonce;

        // Build CSP header value with request context for dynamic host/port
        var cspHeader = BuildCspHeader(nonce, context);

        // Set the appropriate header based on environment
        var headerName = _options.ReportOnly ? "Content-Security-Policy-Report-Only" : "Content-Security-Policy";
        context.Response.Headers[headerName] = cspHeader;

        // Detect streaming paths and skip body buffering entirely —
        // buffering breaks SSE because the response never completes.
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? "";
        var isStreaming = StreamingPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        if (isStreaming)
        {
            await _next(context);
            return;
        }

        // Inject CSP nonce into any HTML response (including SPA fallback routes like /login)
        await InjectCspNonceIntoSpa(context, nonce);
    }

    private async Task InjectCspNonceIntoSpa(HttpContext context, string nonce)
    {
        // Buffer the response body to allow modification
        var originalBody = context.Response.Body;
        await using var memoryStream = new MemoryStream();
        context.Response.Body = memoryStream;

        try
        {
            // Call the next middleware to get the static file response
            await _next(context);

            // If it's HTML, inject nonce into placeholders and script tags
            if (context.Response.ContentType?.StartsWith("text/html") == true)
            {
                memoryStream.Position = 0;
                var body = await new StreamReader(memoryStream).ReadToEndAsync();

                // Replace nonce placeholders
                if (body.Contains("__CSP_NONCE_PLACEHOLDER__") || body.Contains("__DEV_CSP_NONCE_PLACEHOLDER__") || body.Contains("<%= cspNonce %>"))
                {
                    body = body
                        .Replace("__CSP_NONCE_PLACEHOLDER__", nonce)
                        .Replace("__DEV_CSP_NONCE_PLACEHOLDER__", nonce)
                        .Replace("<%= cspNonce %>", nonce);
                }

                // Inject nonce into script tags for CSP compliance
                // Match <script ...> tags without nonce and add it
                body = Regex.Replace(body, @"<script([^>]*)>", m => {
                    var attrs = m.Groups[1].Value;
                    if (attrs.Contains("nonce=")) return m.Value; // Already has nonce
                    return $"<script nonce=\"{nonce}\" {attrs.TrimStart()}>"; });

                var bytes = Encoding.UTF8.GetBytes(body);
                context.Response.ContentLength = bytes.Length;
                await originalBody.WriteAsync(bytes);
            }
            else
            {
                // Not HTML, copy original response
                memoryStream.Position = 0;
                await memoryStream.CopyToAsync(originalBody);
            }
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }

    private string BuildCspHeader(string nonce, HttpContext context)
    {
        var directives = new List<string>
        {
            "default-src 'self'",
            $"script-src 'nonce-{nonce}' 'strict-dynamic'",
            $"style-src 'nonce-{nonce}' 'self'",
            "img-src 'self' data: https:",
            "font-src 'self'",
            "connect-src 'self' https:",
            "frame-ancestors 'none'",
            "base-uri 'self'",
            "form-action 'self'"
        };

        // Add additional sources from configuration
        if (_options.ScriptSources.Count > 0)
        {
            var scriptSrc = directives.First(d => d.StartsWith("script-src"));
            var additional = string.Join(" ", _options.ScriptSources);
            directives[directives.IndexOf(scriptSrc)] = $"{scriptSrc} {additional}";
        }

        if (_options.StyleSources.Count > 0)
        {
            var styleSrc = directives.First(d => d.StartsWith("style-src"));
            var additional = string.Join(" ", _options.StyleSources);
            directives[directives.IndexOf(styleSrc)] = $"{styleSrc} {additional}";
        }

        if (_options.ImageSources.Count > 0)
        {
            var imgSrc = directives.First(d => d.StartsWith("img-src"));
            var additional = string.Join(" ", _options.ImageSources);
            directives[directives.IndexOf(imgSrc)] = $"{imgSrc} {additional}";
        }

        if (_options.FontSources.Count > 0)
        {
            var fontSrc = directives.First(d => d.StartsWith("font-src"));
            var additional = string.Join(" ", _options.FontSources);
            directives[directives.IndexOf(fontSrc)] = $"{fontSrc} {additional}";
        }

        if (_options.ConnectSources.Count > 0)
        {
            var connectSrc = directives.First(d => d.StartsWith("connect-src"));
            var additional = string.Join(" ", _options.ConnectSources);
            directives[directives.IndexOf(connectSrc)] = $"{connectSrc} {additional}";
        }

        if (_options.AllowedConnectHosts.Count > 0)
        {
            var connectSrc = directives.First(d => d.StartsWith("connect-src"));
            var additional = string.Join(" ", _options.AllowedConnectHosts);
            directives[directives.IndexOf(connectSrc)] = $"{connectSrc} {additional}";
        }

        // Automatically allow the host:port the request came from (for reverse proxy / different ports)
        // Priority: X-Forwarded-Host > Host header (reverse proxy should forward Host, but some don't)
        var forwardedHost = context.Request.Headers["X-Forwarded-Host"].FirstOrDefault();
        var forwardedPort = context.Request.Headers["X-Forwarded-Port"].FirstOrDefault();
        var requestHost = context.Request.Host.ToString(); // includes port if non-standard

        string effectiveHost;
        if (!string.IsNullOrEmpty(forwardedHost))
        {
            effectiveHost = string.IsNullOrWhiteSpace(forwardedPort) ? forwardedHost : $"{forwardedHost}:{forwardedPort}";
        }
        else
        {
            effectiveHost = requestHost;
        }

        if (!string.IsNullOrEmpty(effectiveHost) && effectiveHost != "localhost:80" && effectiveHost != "localhost:443")
        {
            var connectSrc = directives.First(d => d.StartsWith("connect-src"));
            directives[directives.IndexOf(connectSrc)] = $"{connectSrc} {effectiveHost}";
        }

        return string.Join("; ", directives);
    }
}

/// <summary>
/// Extension to access CSP nonce from HttpContext.
/// </summary>
public static class CspExtensions
{
    public static string? GetCspNonce(this HttpContext context)
    {
        return context.Items.TryGetValue("CspNonce", out var value) ? value as string : null;
    }
}
