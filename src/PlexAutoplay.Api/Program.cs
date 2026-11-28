using Microsoft.AspNetCore.Mvc;
using NetEscapades.AspNetCore.SecurityHeaders;
using PlexAutoplay.Api.Configuration;
using PlexAutoplay.Api.Endpoints;
using PlexAutoplay.Api.Middleware;
using PlexAutoplay.Infrastructure.Persistence;
using PlexAutoplay.Infrastructure.Persistence.Repositories;
using PlexAutoplay.Infrastructure.Telemetry;
using Serilog;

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

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.ControlledBy(new Serilog.Core.LoggingLevelSwitch(logLevel))
    .WriteTo.Console(outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception:lj}")
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Service", "plex-autoplay")
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog();

// Ignore background service exceptions (don't crash host)
builder.Host.ConfigureServices(s => s.Configure<HostOptions>(o => o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore));

// HTTP only - TLS handled by infrastructure (reverse proxy, load balancer)
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://+:80");

// --- Services (DI) ---
Log.Information("Adicionando serviços de aplicação...");

builder.Services.AddOpenTelemetryTelemetry(builder.Configuration);

builder.AddApplicationServices();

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

// Security Headers middleware (first in pipeline)
app.UseSecurityHeaders(policies =>
{
    policies.AddFrameOptionsDeny();
    policies.AddXssProtectionBlock();
    policies.AddContentTypeOptionsNoSniff();
    policies.AddReferrerPolicyStrictOriginWhenCrossOrigin();
});

// Correlation ID middleware
app.UseMiddleware<CorrelationIdMiddleware>();

// CORS
var corsOrigins = Environment.GetEnvironmentVariable("CORS_ORIGINS")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? ["http://localhost:5173"];
app.UseCors(policy => policy
    .WithOrigins(corsOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials());

// Static files (for SPA in production) - BEFORE auth so assets work without token
app.UseStaticFiles();

// JWT Authentication middleware (before routing)
app.UseMiddleware<JwtAuthenticationMiddleware>();

// --- Endpoints ---
app.MapAuthEndpoints();
app.MapPlexEndpoints();
app.MapMarkerEndpoints();
app.MapSeriesEndpoints();
app.MapSessionEndpoints();
app.MapDashboardEndpoints();
app.MapSettingsEndpoints();
app.MapThemeEndpoints();
app.MapLogEndpoints();
app.MapImageEndpoints();
app.MapFileSystemEndpoints();
app.MapPlexIdentityEndpoint();

// Health check
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithName("HealthCheck")
    .WithTags("Health")
    .AllowAnonymous();

// SPA fallback (for production - serves index.html for non-API routes)
app.MapFallbackToFile("index.html").AllowAnonymous();

// --- Database schema initialization (composition root, before serving) ---
Log.Information("Inicializando schema do banco...");
await DatabaseInitializer.InitializeAsync(DatabaseInitializer.DefaultConnectionString);
await AppSettingsSeeder.SeedAsync(DatabaseInitializer.DefaultConnectionString);
Log.Information("Schema do banco inicializado e configurações semeadas.");

app.Run();
