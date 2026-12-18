using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Application;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoint de proxy de imagens do Plex (com cache).
/// </summary>
public static class ImageEndpoints
{
    public static void MapImageEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/images/{**imagePath}", async (string imagePath, [FromServices] IImageProxyService proxyService) =>
        {
            try
            {
                var imageBytes = await proxyService.GetImageAsync("/" + imagePath);
                return Results.File(imageBytes, "image/jpeg");
            }
            catch (Exception ex)
            {
                // M2: só mensagens autorizadas pelo dev (validação de input).
                // HttpRequestException do upstream expõe status text (ex.:
                // "404 (Not Found)") → mensagem genérica, sem detalhe interno.
                var detail = ex is ArgumentException or InvalidOperationException
                    ? ex.Message
                    : "Image fetch failed";
                return Results.Problem(detail, statusCode: 502);
            }
        });
    }
}
