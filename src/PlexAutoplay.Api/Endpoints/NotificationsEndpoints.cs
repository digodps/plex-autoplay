using Microsoft.AspNetCore.Mvc;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Telemetry;

namespace PlexAutoplay.Api.Endpoints;

/// <summary>
/// Endpoints de avisos/notificações do sistema: jobs falhados, warnings de telemetria e alertas de configuração.
/// </summary>
public static class NotificationsEndpoints
{
    public static void MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        // GET /api/notifications — lista todos os avisos do sistema
        app.MapGet("/api/notifications", async (
            [FromServices] IScanJobRepository scanJobs,
            [FromServices] IMemoryLogBuffer telemetryBuffer,
            [FromServices] IAppSettingsStore settingsStore) =>
        {
            var notifications = new List<object>();

            // 1. Jobs de sincronização com falha recente (últimos 7 dias)
            try
            {
                var allJobs = (await scanJobs.GetAllAsync()).ToList();
                var failedJobs = allJobs
                    .Where(j => j.Status == "failed")
                    .Where(j => (DateTime.UtcNow - j.CreatedAt).TotalDays <= 7)
                    .OrderByDescending(j => j.CreatedAt)
                    .Take(10);

                foreach (var job in failedJobs)
                {
                    notifications.Add(new
                    {
                        id = $"job-{job.JobId}",
                        type = "error",
                        title = "Sincronização falhou",
                        message = job.ErrorMessage ?? "Erro desconhecido durante a sincronização",
                        severity = "high",
                        source = "sync",
                        context = new
                        {
                            jobId = job.JobId,
                            trigger = job.Trigger,
                            status = job.Status,
                            processed = job.Processed,
                            errors = job.Errors,
                            createdAt = job.CreatedAt.ToString("o"),
                            finishedAt = job.UpdatedAt.ToString("o")
                        },
                        createdAt = job.CreatedAt.ToString("o"),
                        read = false
                    });
                }
            }
            catch
            {
                // Fail-safe: se o repositório de jobs falhar, ignora silenciosamente
            }

            // 2. Warnings de telemetria recentes (últimas 24h, nível Warning)
            try
            {
                var allLogs = await telemetryBuffer.GetRecentAsync(page: 1, pageSize: 200);
                var warnings = allLogs
                    .Where(l => l.Level == "WARNING" || l.Level == "WARN")
                    .Where(l => (DateTime.UtcNow - l.Timestamp).TotalHours <= 24)
                    .Take(10)
                    .Select(l => new
                    {
                        id = $"log-{l.SpanId ?? l.TraceId ?? Guid.NewGuid().ToString("N")}",
                        type = "warning",
                        title = l.Level == "WARNING" ? "Aviso do sistema" : "Alerta",
                        message = l.Message,
                        severity = l.Level == "WARNING" ? "medium" : "high",
                        source = "telemetry",
                        context = new
                        {
                            traceId = l.TraceId,
                            spanId = l.SpanId,
                            properties = l.Properties
                        },
                        createdAt = l.Timestamp.ToString("o"),
                        read = false
                    });

                foreach (var w in warnings)
                {
                    // Evita duplicatas por mensagem
                    var duplicate = notifications.FirstOrDefault(n =>
                        n.GetType() == w.GetType() &&
                        GetJsonValue(n, "message")?.ToString() == w.message?.ToString()
                    );
                    if (duplicate == null)
                    {
                        notifications.Add(w);
                    }
                }
            }
            catch
            {
                // Fail-safe
            }

            // 3. Alertas de configuração (Plex URL inválida, media roots ausentes, etc.)
            try
            {
                var settings = await settingsStore.GetAsync();

                if (string.IsNullOrEmpty(settings.PlexUrl))
                {
                    notifications.Add(new
                    {
                        id = "config-plex-url",
                        type = "warning",
                        title = "Plex URL não configurada",
                        message = "A URL do Plex não está configurada. A sincronização automática não funcionará.",
                        severity = "high",
                        source = "configuration",
                        context = (object?)new { field = "plex_url" },
                        createdAt = DateTime.UtcNow.ToString("o"),
                        read = false
                    });
                }

                if (string.IsNullOrEmpty(settings.PlexToken))
                {
                    notifications.Add(new
                    {
                        id = "config-plex-token",
                        type = "warning",
                        title = "Plex Token não configurado",
                        message = "O token de acesso do Plex não está configurado.",
                        severity = "high",
                        source = "configuration",
                        context = (object?)new { field = "plex_token" },
                        createdAt = DateTime.UtcNow.ToString("o"),
                        read = false
                    });
                }

                if (settings.MediaRoots == null || settings.MediaRoots.Count == 0)
                {
                    notifications.Add(new
                    {
                        id = "config-media-roots",
                        type = "warning",
                        title = "Pastas de mídia não configuradas",
                        message = "Nenhuma pasta de mídia foi configurada. Os marcadores não serão escaneados.",
                        severity = "high",
                        source = "configuration",
                        context = (object?)new { field = "media_roots" },
                        createdAt = DateTime.UtcNow.ToString("o"),
                        read = false
                    });
                }
            }
            catch
            {
                // Fail-safe
            }

            // Ordenar por data (mais recente primeiro) e limitar
            var result = notifications
                .OrderByDescending(n => GetJsonValue(n, "createdAt")?.ToString())
                .Take(20)
                .ToList();

            return Results.Ok(new
            {
                total = result.Count,
                unread = result.Count,
                notifications = result
            });
        });

        // POST /api/notifications/read — marca um ou mais avisos como lidos
        app.MapPost("/api/notifications/read", async (
            [FromBody] NotificationIdsRequest request,
            [FromServices] INotificationStore notificationStore) =>
        {
            if (request?.Ids == null || request.Ids.Count == 0)
            {
                return Results.BadRequest(new { error = "IDs são obrigatórios" });
            }

            var updated = await notificationStore.MarkAsReadAsync(request.Ids);

            return Results.Ok(new
            {
                acknowledged = updated,
                message = $"{updated} aviso(s) marcado(s) como lido(s)"
            });
        });

        // POST /api/notifications/read-all — marca todos como lidos
        app.MapPost("/api/notifications/read-all", async (
            [FromServices] INotificationStore notificationStore) =>
        {
            var updated = await notificationStore.MarkAllAsReadAsync();

            return Results.Ok(new
            {
                acknowledged = updated,
                message = $"{updated} aviso(s) marcado(s) como lido(s)"
            });
        });

        // DELETE /api/notifications/{id} — remove um aviso
        app.MapDelete("/api/notifications/{id}", async (
            string id,
            [FromServices] INotificationStore notificationStore) =>
        {
            var deleted = await notificationStore.DeleteAsync(id);

            if (!deleted)
            {
                return Results.NotFound(new { error = "Aviso não encontrado" });
            }

            return Results.Ok(new { message = "Aviso removido" });
        });

        // DELETE /api/notifications — limpa todos os avisos
        app.MapDelete("/api/notifications", async (
            [FromServices] INotificationStore notificationStore) =>
        {
            var deleted = await notificationStore.ClearAsync();

            return Results.Ok(new
            {
                deleted,
                message = $"{deleted} aviso(s) removido(s)"
            });
        });
    }

    private static object? GetJsonValue(object obj, string key)
    {
        var type = obj.GetType();
        var prop = type.GetProperty(key);
        return prop?.GetValue(obj);
    }
}

internal record NotificationIdsRequest(List<string> Ids);
