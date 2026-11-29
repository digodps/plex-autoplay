using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de status de sessões ativas e histórico de skips.
/// Sessões ativas lêem snapshot do ISkipMonitor (atualizado a cada 2s pelo background service).
/// Metadados de série/episódio/filme vêm DIRETO do XML /status/sessions do Plex (sem DB lookup).
/// Histórico de skips é lido do banco de dados via ISkipHistoryRepository (persistido pelo auto-skip).
/// </summary>
public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/sessions/skip-status",
            async ([FromServices] ISkipMonitor monitor,
                   [FromServices] ISkipHistoryRepository skipHistory) =>
            {
                var sessions = monitor.Sessions;

                return Results.Ok(new
                {
                    activeSessions = sessions.Select(BuildSessionDto),
                    recentSkips = (await skipHistory.GetRecentAsync(50)).Select(s => new
                    {
                        s.Timestamp,
                        s.MachineIdentifier,
                        s.Product,
                        s.Platform,
                        s.RatingKey,
                        markerKind = s.MarkerKind,
                        skippedFromMs = s.SkippedFromMs,
                        skippedToMs = s.SkippedToMs
                    })
                });
            });

        // SSE endpoint para atualizações em tempo real das sessões
        app.MapGet("/api/sessions/stream",
            async (HttpContext ctx,
                   [FromServices] ISkipMonitor monitor,
                   [FromServices] ISkipHistoryRepository skipHistory) =>
            {
                ctx.Response.Headers["Content-Type"] = "text/event-stream";
                ctx.Response.Headers["Cache-Control"] = "no-cache";
                ctx.Response.Headers["Connection"] = "keep-alive";

                var ct = ctx.RequestAborted;

                async Task SendSnapshot()
                {
                    var sessions = monitor.Sessions;

                    var payload = new
                    {
                        activeSessions = sessions.Select(BuildSessionDto),
                        recentSkips = (await skipHistory.GetRecentAsync(50)).Select(s => new
                        {
                            s.Timestamp,
                            s.MachineIdentifier,
                            s.Product,
                            s.Platform,
                            s.RatingKey,
                            markerKind = s.MarkerKind,
                            skippedFromMs = s.SkippedFromMs,
                            skippedToMs = s.SkippedToMs
                        })
                    };

                    var json = System.Text.Json.JsonSerializer.Serialize(payload);
                    await ctx.Response.WriteAsync($"data: {json}\n\n");
                    await ctx.Response.Body.FlushAsync(ct);
                }

                // Envia snapshot inicial
                await SendSnapshot();

                // Subscreve a eventos de mudança
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                var registration = cts.Token.Register(() => monitor.SessionsUpdated -= OnUpdate);

                void OnUpdate() => _ = SendSnapshot();

                monitor.SessionsUpdated += OnUpdate;

                try
                {
                    // Mantém conexão aberta com heartbeat a cada 30s
                    while (!ct.IsCancellationRequested)
                    {
                        await Task.Delay(30000, ct);
                        await ctx.Response.WriteAsync(": heartbeat\n\n");
                        await ctx.Response.Body.FlushAsync(ct);
                    }
                }
                catch (OperationCanceledException) { }
                finally
                {
                    monitor.SessionsUpdated -= OnUpdate;
                }
            });

        // Helper local — usa metadados DIRETOS do Plex (SessionStatus já tem os campos)
        static object BuildSessionDto(SessionStatus s)
        {
            var isMovie = string.Equals(s.Type, "movie", StringComparison.OrdinalIgnoreCase);
            var isEpisode = string.Equals(s.Type, "episode", StringComparison.OrdinalIgnoreCase);

            if (isMovie)
            {
                return new
                {
                    s.MachineIdentifier,
                    s.Product,
                    s.Platform,
                    s.RatingKey,
                    positionMs = s.PositionMs,
                    durationMs = s.DurationMs,
                    state = s.State,
                    isMovie = true,
                    movieTitle = s.Title ?? "Desconhecido",
                    seriesTitle = (string?)null,
                    seasonNumber = 0,
                    episodeNumber = 0,
                    episodeTitle = (string?)null,
                    nextMarker = s.NextMarker is null ? null : new
                    {
                        s.NextMarker.Kind,
                        s.NextMarker.StartMs,
                        s.NextMarker.EndMs,
                        msUntilSkip = s.NextMarker.MsUntilSkip
                    }
                };
            }

            // Episode (série)
            return new
            {
                s.MachineIdentifier,
                s.Product,
                s.Platform,
                s.RatingKey,
                positionMs = s.PositionMs,
                durationMs = s.DurationMs,
                state = s.State,
                isMovie = false,
                movieTitle = (string?)null,
                seriesTitle = s.GrandparentTitle ?? "Desconhecido",
                seasonNumber = s.ParentIndex,
                episodeNumber = s.Index,
                episodeTitle = s.Title ?? "Episódio desconhecido",
                nextMarker = s.NextMarker is null ? null : new
                {
                    s.NextMarker.Kind,
                    s.NextMarker.StartMs,
                    s.NextMarker.EndMs,
                    msUntilSkip = s.NextMarker.MsUntilSkip
                }
            };
        }
    }
}