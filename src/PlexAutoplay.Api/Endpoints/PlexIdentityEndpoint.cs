using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using PlexAutoplay.Application;
using PlexAutoplay.Application.Events;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoint para validar token/URL do Plex chamando /identity do servidor Plex.
/// Usado pelo frontend para testar a conexão antes de salvar.
/// </summary>
public static class PlexIdentityEndpoint
{
    public static void MapPlexIdentityEndpoint(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/plex/identity", async (
            [FromBody] PlexIdentityRequest request,
            [FromServices] IPlexApiClient plexClient,
            [FromServices] IPlexUrlValidator plexUrlValidator,
            [FromServices] ISecurityEventLogger securityEventLogger,
            [FromServices] ILoggerFactory loggerFactory) =>
        {
            try
            {
                if (string.IsNullOrWhiteSpace(request.PlexUrl))
                {
                    return Results.BadRequest("URL do Plex é obrigatória");
                }

                var (plexUrl, plexUrlError) = PlexUrlRules.Normalize(request.PlexUrl);
                if (plexUrlError is not null)
                {
                    return Results.BadRequest("URL do Plex deve começar com http:// ou https://");
                }

                // Validate URL against SSRF protection
                var validation = await plexUrlValidator.ValidateAsync(plexUrl);
                if (!validation.IsValid)
                {
                    var logger = loggerFactory.CreateLogger("PlexIdentityEndpoint");
                    logger.LogWarning("SSRF validation failed for Plex URL: {Url}, Error: {Error}", plexUrl, validation.ErrorMessage);
                    
                    await securityEventLogger.LogAsync(new SecurityEvent
                    {
                        EventType = "security.ssrf.blocked",
                        UserId = "anonymous",
                        IpAddress = "unknown",
                        CorrelationId = "unknown",
                        Outcome = "blocked",
                        Details = new Dictionary<string, object?>
                        {
                            ["rejected_url"] = plexUrl,
                            ["resolved_ips"] = validation.ResolvedIps,
                            ["error"] = validation.ErrorMessage
                        },
                        Timestamp = DateTime.UtcNow
                    });

                    return Results.BadRequest(new { success = false, message = validation.ErrorMessage });
                }

                var result = await plexClient.GetIdentityAsync(validation.ValidatedUrl!, request.PlexToken ?? "");

                var log = loggerFactory.CreateLogger("PlexIdentityEndpoint");
                log.LogInformation("Plex identity check: URL={Url}, Success={Success}", request.PlexUrl, !result.Failed);

                if (result.Failed)
                {
                    return Results.Ok(new
                    {
                        success = false,
                        message = result.ErrorMessage,
                        machineIdentifier = result.MachineIdentifier,
                        friendlyName = result.FriendlyName,
                        version = result.Version
                    });
                }

                return Results.Ok(new
                {
                    success = true,
                    message = "Conexão com Plex validada com sucesso",
                    machineIdentifier = result.MachineIdentifier,
                    friendlyName = result.FriendlyName,
                    version = result.Version
                });
            }
            catch (Exception ex)
            {
                var log = loggerFactory.CreateLogger("PlexIdentityEndpoint");
                log.LogError(ex, "Erro ao validar identidade do Plex");
                return Results.Problem($"Erro interno: {ex.Message}", statusCode: 500);
            }
        })
        .AllowAnonymous();
    }

    /// <summary>
    /// Request model for Plex identity validation
    /// </summary>
    public class PlexIdentityRequest
    {
        [JsonPropertyName("plexUrl")]
        public string PlexUrl { get; set; } = "";

        [JsonPropertyName("plexToken")]
        public string PlexToken { get; set; } = "";
    }
}