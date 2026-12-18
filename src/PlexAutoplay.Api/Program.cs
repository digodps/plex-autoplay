using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NetEscapades.AspNetCore.SecurityHeaders;
using PlexAutoplay.Api.Configuration;
using PlexAutoplay.Api.Endpoints;
using PlexAutoplay.Api.Middleware;
using PlexAutoplay.Infrastructure.Cache;
using PlexAutoplay.Infrastructure.Persistence;
using PlexAutoplay.Infrastructure.Persistence.Repositories;
using PlexAutoplay.Infrastructure.Telemetry;
using PlexAutoplay.Infrastructure.Notifications;
using Serilog;
using StackExchange.Redis;

// --- Logging bootstrap ---
var logLevelRaw = Environment.GetEnvironmentVariable("LOG_LEVEL") ?? "Information";
var logLevel = logLevelRaw switch
{
    "Debug" => Serilog.Events.LogEventLevel.Debug,
    "Verbose" => Serilog.Events.LogEventLevel.Verbose,
    "Warning" => Serilog.Events.LogEventLevel.Warning,
    "Warn" => Serilog.Events.LogEventLevel.Warning,
    "Error" => Serilog.Events.LogEventLevel.Error,
    "Fatal" => Serilog.Events.LogEventLevel.Fatal,
    _ => Serilog.Events.LogEventLevel.Information
};

// Create telemetry buffer early (before Build) so Serilog can reference it
var _telemetryBuffer = new MemoryLogBuffer();

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.ControlledBy(new Serilog.Core.LoggingLevelSwitch(logLevel))
    .WriteTo.Console(outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception:lj}")
    .WriteTo.Sink(new TelemetryLogSink(_telemetryBuffer))
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "plex-autoplay")
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// Ignore background service exceptions (don't crash host)
builder.Host.ConfigureServices(s => s.Configure<HostOptions>(o => o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore));

// HTTP only - TLS handled by infrastructure (reverse proxy, load balancer)
var webPort = Environment.GetEnvironmentVariable("WEB_PORT") ?? "80";
var urlsEnv = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? $"http://+:{webPort}";
builder.WebHost.UseUrls(urlsEnv);

// Register telemetry buffer in DI (before Build)
builder.Services.AddSingleton<IMemoryLogBuffer>(_telemetryBuffer);

// --- Services (DI) ---
Log.Information("Adicionando serviços de aplicação...");

builder.Services.AddOpenTelemetryTelemetry(builder.Configuration);

// --- Database schema initialization (MUST happen before builder.Build()) ---
// The JWT factory reads settings during Build(), so the database must be
// initialized and seeded BEFORE the host container is created.
Log.Information("Inicializando schema do banco...");
await DatabaseInitializer.InitializeAsync(DatabaseInitializer.DefaultConnectionString);
await AppSettingsSeeder.SeedAsync(DatabaseInitializer.DefaultConnectionString);
Log.Information("Schema criado e dados semeados.");

builder.AddApplicationServices();

// Allowlist de origens CORS/CSRF (fonte única: env CORS_ORIGINS). Registrado
// em DI para o OriginCheckMiddleware reusar a MESMA lista (coerência entre a
// política CORS e o check de Origin/CSRF).
var corsOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS")?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? Array.Empty<string>();
builder.Services.AddSingleton<IReadOnlyCollection<string>>(corsOrigins);

Log.Information("Serviços de aplicação adicionados.");

Log.Information("Chamando builder.Build()...");
WebApplication app;
try
{
    app = builder.Build();
    Log.Information("Aplicação construída.");
}
catch (Exception ex)
{
    Log.Fatal(ex, "Erro ao construir a aplicação!");
    throw;
}

// --- HTTP request pipeline ---
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Global exception handler - ensures JSON responses for API errors
app.UseMiddleware<GlobalExceptionMiddleware>();

// Telemetry enrichment - adds traceId/spanId from OpenTelemetry Activity to Serilog LogContext
app.UseMiddleware<TelemetryEnrichmentMiddleware>();

// Security Headers middleware (first in pipeline)
app.UseSecurityHeaders(policies =>
{
    policies.AddFrameOptionsDeny();
    policies.AddXssProtectionBlock();
    policies.AddContentTypeOptionsNoSniff();
    policies.AddReferrerPolicyStrictOriginWhenCrossOrigin();
    policies.AddStrictTransportSecurity(maxAgeInSeconds: 31536000, includeSubdomains: true, preload: false);
});

// CSP middleware (with per-request nonce)
app.UseMiddleware<CspMiddleware>();

// Correlation ID middleware
app.UseMiddleware<CorrelationIdMiddleware>();

// Rate Limiting middleware (early in pipeline) — env-gated:
// DISABLE_RATE_LIMITING=true só é respeitado fora de Production. Em
// Production o flag é ignorado (Log.Fatal) e o rate limiting fica ATIVO.
var disableRateLimiting = Environment.GetEnvironmentVariable("DISABLE_RATE_LIMITING") == "true";
var isProduction = app.Environment.IsProduction();

if (disableRateLimiting && isProduction)
{
    Log.Fatal("DISABLE_RATE_LIMITING=true é ignorado em Production. Rate limiting permanece ATIVO.");
}

if (!disableRateLimiting || isProduction)
{
    Log.Information("Rate limiting: ENABLED");
    app.UseMiddleware<RateLimitingMiddleware>();
}
else
{
    Log.Warning("Rate limiting: DISABLED (não-Production)");
}

// CORS - restrito por origem (env CORS_ORIGINS, comma-separated).
// Sem a var: zero CORS (same-origin apenas — caso normal: SPA servida pelo
// próprio Kestrel). Requests same-origin não passam pelo CORS; cross-origin
// sem AllowOrigins é bloqueado pelo browser.
// Com a var: origens listadas + AllowCredentials (ex.: Vite dev server).
app.UseCors(policy => {
    if (corsOrigins.Length > 0)
    {
        policy.WithOrigins(corsOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    }
});

// CSP: additional allowed connect hosts from env (beyond auto-detected request host)
var cspAllowedConnectHosts = Environment.GetEnvironmentVariable("CSP_ALLOWED_CONNECT_HOSTS")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? Array.Empty<string>();
if (cspAllowedConnectHosts.Length > 0)
{
    using var scope = app.Services.CreateScope();
    var options = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<CspOptions>>();
    options.CurrentValue.AllowedConnectHosts.AddRange(cspAllowedConnectHosts);
}

// Static files (for SPA in production) - BEFORE auth so assets work without token
// Cache strategy:
// - HTML/ícones/manifest: no-store -> nunca cacheia, evita servir HTML antigo
//   com hashes de assets que já não existem (causando 404s e MIME type erros).
// - /assets/*: bundles com hash de conteúdo no nome -> seguros para cache imutável.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var path = ctx.Context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/assets/", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        }
        else
        {
            ctx.Context.Response.Headers.CacheControl = "no-store";
        }
    }
});

// CSRF origin check (ANTES do JWT auth — login precisa de cobertura CSRF).
// Bloqueia state-changing requests em /api/* com Origin foraneia ou inválida.
app.UseMiddleware<OriginCheckMiddleware>();

// JWT Authentication middleware (before routing)
app.UseMiddleware<JwtAuthenticationMiddleware>();

// --- Endpoints ---
app.MapAuthEndpoints();
app.MapPlexEndpoints();
app.MapWatcherEndpoints();
app.MapMarkerEndpoints();
app.MapSeriesEndpoints();
app.MapSessionEndpoints();
app.MapDashboardEndpoints();
app.MapSettingsEndpoints();
app.MapThemeEndpoints();
app.MapImageEndpoints();
app.MapFileSystemEndpoints();
app.MapPlexIdentityEndpoint();
app.MapTraceEndpoints();
app.MapTelemetryEndpoints();
app.MapNotificationsEndpoints();

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithName("HealthCheck")
    .WithTags("Health")
    .AllowAnonymous();

app.MapGet("/api/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithName("HealthCheckApi")
    .WithTags("Health")
    .AllowAnonymous();

// SPA fallback (for production - serves index.html for non-API routes)
// no-cache garante que o HTML de entrada seja sempre revalidado: após deploy
// de uma nova imagem, um reload normal já carrega o index.html novo (com os
// bundles novos referenciados) - sem necessidade de hard refresh.
app.MapFallback(async context =>
{
    var fileProvider = context.RequestServices.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider;
    var fileInfo = fileProvider.GetFileInfo("index.html");
    if (!fileInfo.Exists)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.Headers.CacheControl = "no-cache";
    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.Headers["Last-Modified"] = fileInfo.LastModified.ToString("R");

    await context.Response.SendFileAsync(fileInfo);
}).AllowAnonymous();

app.Run();
