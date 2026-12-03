using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Infrastructure.Media;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints para gerenciamento do FileSystemWatcher.
/// </summary>
public static class WatcherEndpoints
{
    public static void MapWatcherEndpoints(this IEndpointRouteBuilder app)
    {
        // Recarrega os watchers com os MediaRoots atuais
        app.MapPost("/api/sync/watcher/reload", async (
            [FromServices] MediaFileWatcherService watcherService) =>
        {
            await watcherService.ReloadAsync();
            return Results.Ok(new { message = "Watchers recarregados com sucesso" });
        });

        // Status dos watchers
        app.MapGet("/api/sync/watcher/status", async (
            [FromServices] MediaFileWatcherService watcherService) =>
        {
            return Results.Ok(new
            {
                enabled = true,
                message = "FileSystemWatcher ativo"
            });
        });
    }
}
