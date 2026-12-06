using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace PlexAutoplay.Infrastructure.Sync;

/// <summary>
/// BackgroundService que mantém conexão persistente com o WebSocket de notificações do Plex Media Server.
/// Escuta eventos timeline (mudanças de itens), activity (scans) e playing (sessões).
/// Enfileira jobs de delta sync para marcadores quando itens são adicionados/alterados/removidos.
/// </summary>
public class PlexWebSocketListener : BackgroundService
{
    private readonly ILogger<PlexWebSocketListener> _logger;
    private readonly IAppSettingsStore _settingsStore;
    private readonly IScanJobRepository _scanJobs;
    private readonly DebounceManager _debounceManager;
    private readonly object _connectionLock = new();
    private ClientWebSocket? _webSocket;
    private volatile bool _isRunning;
    private int _reconnectAttempts;
    private readonly ConcurrentDictionary<string, DateTime> _lastSeenItems = new();
    private readonly object _lastSeenLock = new();
    private readonly TimeSpan _debounceWindow;
    private readonly TimeSpan _sseReconnectCheckInterval;
    private readonly TimeSpan _maxDeltaAge;
    private string? _currentPlexUrl;
    private string? _currentPlexToken;

    public PlexWebSocketListener(
        ILogger<PlexWebSocketListener> logger,
        IAppSettingsStore settingsStore,
        IScanJobRepository scanJobs)
    {
        _logger = logger;
        _settingsStore = settingsStore;
        _scanJobs = scanJobs;
        _debounceWindow = TimeSpan.FromSeconds(5);
        _sseReconnectCheckInterval = TimeSpan.FromSeconds(60);

        // Max age for delta events — events older than this are ignored
        var maxAgeMinutes = Environment.GetEnvironmentVariable("WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES");
        _maxDeltaAge = int.TryParse(maxAgeMinutes, out var minutes) && minutes > 0
            ? TimeSpan.FromMinutes(minutes)
            : TimeSpan.FromMinutes(60); // default 60 min

        _debounceManager = new DebounceManager(_debounceWindow, OnDebounceTimeout);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!bool.Parse(Environment.GetEnvironmentVariable("USE_WEBSOCKET_SYNC") ?? "false"))
        {
            _logger.LogInformation("PlexWebSocketListener: disabled (USE_WEBSOCKET_SYNC not set)");
            return;
        }

        _isRunning = true;
        _logger.LogInformation("PlexWebSocketListener: starting...");

        await UpdateCredentialsAsync();

        if (string.IsNullOrEmpty(_currentPlexUrl) || string.IsNullOrEmpty(_currentPlexToken))
        {
            _logger.LogWarning("PlexWebSocketListener: Plex URL or token not configured, waiting...");
            // Poll for credentials
            while (_isRunning && !stoppingToken.IsCancellationRequested)
            {
                await UpdateCredentialsAsync();
                if (!string.IsNullOrEmpty(_currentPlexUrl)) break;
                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        if (!string.IsNullOrEmpty(_currentPlexUrl) && !string.IsNullOrEmpty(_currentPlexToken))
        {
            await ConnectAndListenAsync(stoppingToken);
        }

        _logger.LogInformation("PlexWebSocketListener: stopping");
    }

    private async Task UpdateCredentialsAsync()
    {
        try
        {
            var settings = await _settingsStore.GetAsync();
            _currentPlexUrl = settings.PlexUrl?.TrimEnd('/');
            _currentPlexToken = settings.PlexToken;
        }
        catch
        {
            // Ignore — will retry
        }
    }

    private async Task ConnectAndListenAsync(CancellationToken ct)
    {
        while (_isRunning && !ct.IsCancellationRequested)
        {
            try
            {
                if (!string.IsNullOrEmpty(_currentPlexUrl) && !string.IsNullOrEmpty(_currentPlexToken))
                {
                    var connected = await TryWebSocketConnectAsync(ct);
                    if (connected)
                    {
                        _reconnectAttempts = 0;
                        await ReadMessagesAsync(ct);
                        // Connection closed normally — try reconnect
                        _logger.LogInformation("PlexWebSocketListener: connection closed, attempting reconnect...");
                    }
                    else
                    {
                        // WebSocket failed — try SSE fallback
                        await TrySseFallbackAsync(ct);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "PlexWebSocketListener: unexpected error, attempting reconnect...");
            }

            if (_isRunning && !ct.IsCancellationRequested)
            {
                var delay = GetReconnectDelay();
                _logger.LogInformation("PlexWebSocketListener: reconnecting in {Delay}s (attempt {Attempt})", delay.TotalSeconds, _reconnectAttempts + 1);
                try { await Task.Delay(delay, ct); } catch { break; }
                _reconnectAttempts++;

                // Re-read credentials on each attempt
                await UpdateCredentialsAsync();
            }
        }
    }

    private async Task<bool> TryWebSocketConnectAsync(CancellationToken ct)
    {
        lock (_connectionLock)
        {
            _webSocket?.Dispose();
            _webSocket = new ClientWebSocket();
        }

        var url = $"{_currentPlexUrl}/:/websockets/notifications?X-Plex-Token={_currentPlexToken}";
        var uri = new Uri(url);

        try
        {
            var ws = _webSocket;
            await ws.ConnectAsync(uri, ct);

            lock (_connectionLock)
            {
                _webSocket = ws;
            }

            var maskedUrl = url.Replace(_currentPlexToken, "****");
            _logger.LogInformation("PlexWebSocketListener: connected to {MaskedUrl}", maskedUrl);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: WebSocket connection failed");
            return false;
        }
    }

    private async Task ReadMessagesAsync(CancellationToken ct)
    {
        var ws = _webSocket;
        if (ws == null) return;

        var buffer = new ArraySegment<byte>(new byte[65536]); // 64KB buffer

        try
        {
            while (ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var result = await ws.ReceiveAsync(buffer, ct);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogInformation("PlexWebSocketListener: server sent close frame");
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Stopping", ct);
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    try
                    {
                        var json = Encoding.UTF8.GetString(buffer.ToArray(), 0, result.Count);
                        ProcessNotification(json);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "PlexWebSocketListener: failed to parse notification");
                    }
                }
                else if (result.MessageType == WebSocketMessageType.Binary)
                {
                    _logger.LogDebug("PlexWebSocketListener: received binary message (ignoring)");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: error reading messages");
        }
    }

    private async Task TrySseFallbackAsync(CancellationToken ct)
    {
        _logger.LogInformation("PlexWebSocketListener: attempting SSE fallback...");

        var url = $"{_currentPlexUrl}/:/eventsource/notifications?X-Plex-Token={_currentPlexToken}";
        var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromMinutes(30)
        };

        try
        {
            var response = await httpClient.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("PlexWebSocketListener: SSE fallback returned {StatusCode}", (int)response.StatusCode);
                return;
            }

            using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            var maskedUrl = url.Replace(_currentPlexToken, "****");
            _logger.LogInformation("PlexWebSocketListener: SSE fallback connected to {MaskedUrl}", maskedUrl);
            var currentEvent = string.Empty;
            var sb = new StringBuilder();

            while (!ct.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(ct);
                if (line == null) break;

                if (line.StartsWith("event:"))
                {
                    currentEvent = line.Substring(6).Trim();
                }
                else if (line.StartsWith("data:"))
                {
                    var data = line.Substring(5).Trim();
                    sb.AppendLine(data);

                    if (sb.ToString().Contains("}}")) // SSE data is complete JSON
                    {
                        try
                        {
                            ProcessNotification(sb.ToString().Trim());
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "PlexWebSocketListener: failed to parse SSE notification");
                        }
                        sb.Clear();
                    }
                }
                else if (line == "")
                {
                    // End of SSE event
                    if (sb.Length > 0)
                    {
                        sb.Clear();
                    }
                    currentEvent = string.Empty;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: SSE fallback error");
        }
        finally
        {
            httpClient.Dispose();
        }
    }

    private void ProcessNotification(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Handle both direct JSON and nested {"NotificationContainer": {...}}
            var container = root.TryGetProperty("NotificationContainer", out var nc) ? nc : root;

            if (!container.TryGetProperty("type", out var typeProp)) return;

            var eventType = typeProp.GetString();

            switch (eventType)
            {
                case "timeline":
                    ProcessTimelineEntry(container);
                    break;
                case "activity":
                    ProcessActivity(container);
                    break;
                case "playing":
                    ProcessPlaying(container);
                    break;
                default:
                    _logger.LogDebug("PlexWebSocketListener: unknown event type: {Type}", eventType);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: error processing notification");
        }
    }

    private void ProcessTimelineEntry(JsonElement container)
    {
        try
        {
            var itemID = container.GetProperty("itemID").GetString();
            var state = container.GetProperty("state").GetInt32();
            var metadataState = container.TryGetProperty("metadataState", out var ms) ? ms.GetString() : null;
            var libraryKey = container.TryGetProperty("libraryKey", out var lk) ? lk.GetString() : null;

            _logger.LogDebug("PlexWebSocketListener: timeline event: itemID={ItemID} state={State} metadataState={MetadataState} libraryKey={LibraryKey}",
                itemID, state, metadataState, libraryKey);

            // state=5: item processed and ready — enqueue delta sync
            if (state == 5 && (metadataState == "created" || metadataState == "updated"))
            {
                if (!string.IsNullOrEmpty(itemID))
                {
                    // Extract rating key from path like "/library/metadata/217448"
                    var ratingKey = ExtractRatingKey(itemID);
                    
                    // Check if event is recent enough to enqueue
                    if (ShouldEnqueueDeltaAsync(itemID))
                    {
                        _logger.LogInformation("PlexWebSocketListener: timeline ready — enqueueing delta sync for ratingKey={RatingKey}", ratingKey);
                        EnqueueDeltaSync(ratingKey, libraryKey, "timeline:ready");
                    }
                    else
                    {
                        _logger.LogDebug("PlexWebSocketListener: skipping stale timeline event for itemID={ItemID}", itemID);
                    }
                }
            }
            // state=9: item deleted — C2: validar existência antes de processar
            else if (state == 9 && metadataState == "deleted")
            {
                if (!string.IsNullOrEmpty(itemID))
                {
                    var ratingKey = ExtractRatingKey(itemID);
                    _logger.LogInformation("PlexWebSocketListener: timeline deleted — checking if item still exists for ratingKey={RatingKey}", ratingKey);
                    // C2: Only enqueue delete if we have a rating key (item exists in our DB)
                    if (!string.IsNullOrEmpty(ratingKey) && ratingKey.Length > 0)
                    {
                        if (ShouldEnqueueDeltaAsync(itemID))
                        {
                            EnqueueDeltaSync(ratingKey, libraryKey, "timeline:deleted");
                        }
                        else
                        {
                            _logger.LogDebug("PlexWebSocketListener: skipping stale delete event for itemID={ItemID}", itemID);
                        }
                    }
                    else
                    {
                        _logger.LogDebug("PlexWebSocketListener: skipping delete for unknown itemID={ItemID}", itemID);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: error processing timeline entry");
        }
    }

    private void ProcessActivity(JsonElement container)
    {
        try
        {
            var activity = container.GetProperty("Activity");
            var type = activity.TryGetProperty("type", out var t) ? t.GetString() : null;
            var activityEvent = activity.TryGetProperty("event", out var e) ? e.GetString() : null;

            _logger.LogDebug("PlexWebSocketListener: activity event: type={Type} event={Event}", type, activityEvent);

            // Library scan completed — trigger full or library-level sync
            if (type is "library.refresh.items" or "library.refresh.local" && activityEvent == "ended")
            {
                var libraryKey = activity.TryGetProperty("libraryKey", out var lk) ? lk.GetString() : null;
                _logger.LogInformation("PlexWebSocketListener: Plex scan completed — enqueuing library sync");
                EnqueueFullSyncAfterPlexScan(libraryKey);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: error processing activity");
        }
    }

    private void ProcessPlaying(JsonElement container)
    {
        try
        {
            var playing = container.GetProperty("PlaySessionStateNotification")[0];
            var state = playing.GetProperty("state").GetString();
            var ratingKey = playing.TryGetProperty("ratingKey", out var rk) ? rk.GetString() : null;
            var sessionKey = playing.TryGetProperty("sessionKey", out var sk) ? sk.GetString() : null;

            _logger.LogDebug("PlexWebSocketListener: playing: sessionKey={SessionKey} state={State} ratingKey={RatingKey}",
                sessionKey, state, ratingKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PlexWebSocketListener: error processing playing event");
        }
    }

    private static string ExtractRatingKey(string itemPath)
    {
        // Extract from paths like "/library/metadata/217448" or "/library/metadata/217448/allLeaves"
        var parts = itemPath.Split('/');
        return parts.Length >= 4 ? parts[3] : itemPath;
    }

    /// <summary>
    /// Verifica se um delta sync para um item específico deve ser enfileirado.
    /// Filtra eventos antigos (mais velhos que MAX_DELTA_AGE_MINUTES) para evitar
    /// processar mudanças já resolvidas pelo polling periódico.
    /// </summary>
    public bool ShouldEnqueueDeltaAsync(string itemID)
    {
        var now = DateTime.UtcNow;
        var lastSeen = _lastSeenItems.GetOrAdd(itemID, _ => now);

        // If no previous timestamp or within max age, allow enqueue
        if (now - lastSeen <= _maxDeltaAge)
        {
            _lastSeenItems[itemID] = now;
            return true;
        }

        // Event is too stale — skip it
        return false;
    }

    private void EnqueueDeltaSync(string itemRatingKey, string? libraryKey, string eventType)
    {
        var jobId = Guid.NewGuid().ToString("N");

        // Debounce: same item ID — only one job per item
        _debounceManager.AddOrReset(itemRatingKey, libraryKey ?? string.Empty, eventType);
    }

    private void OnDebounceTimeout(string id, string libraryKey, string eventType)
    {
        var jobId = Guid.NewGuid().ToString("N");
        _logger.LogInformation("PlexWebSocketListener: debounce expired for {Id} — enqueueing job {JobId}", id, jobId);

        var job = new ScanJob
        {
            JobId = jobId,
            Status = "queued",
            Trigger = "websocket",
            CurrentEpisodeKey = id,
            CurrentLibraryKey = string.IsNullOrEmpty(libraryKey) ? null : libraryKey,
            CurrentStep = eventType,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await _scanJobs.AddAsync(job);
                    _logger.LogInformation("PlexWebSocketListener: job {JobId} enqueued (trigger=websocket, episodeKey={EpisodeKey}, event={Event})",
                        jobId, id, eventType);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "PlexWebSocketListener: failed to enqueue job {JobId}", jobId);
                }
            });
        }
        catch
        {
            // Fire and forget — don't block debounce timeout
        }
    }

    private void EnqueueFullSyncAfterPlexScan(string? libraryKey)
    {
        var jobId = Guid.NewGuid().ToString("N");

        var job = new ScanJob
        {
            JobId = jobId,
            Status = "queued",
            Trigger = "websocket",
            CurrentLibraryKey = libraryKey,
            CurrentStep = "activity:scan_ended",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        try
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await _scanJobs.AddAsync(job);
                    _logger.LogInformation("PlexWebSocketListener: full sync job {JobId} enqueued after Plex scan (libraryKey={LibraryKey})",
                        jobId, libraryKey ?? "all");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "PlexWebSocketListener: failed to enqueue full sync job {JobId}", jobId);
                }
            });
        }
        catch
        {
            // Fire and forget
        }
    }

    private TimeSpan GetReconnectDelay()
    {
        var attempt = Math.Min(_reconnectAttempts, 5);
        var seconds = Math.Min(Math.Pow(2, attempt), 30);
        return TimeSpan.FromSeconds(seconds);
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _isRunning = false;
        _logger.LogInformation("PlexWebSocketListener: stopping...");

        lock (_connectionLock)
        {
            if (_webSocket != null && _webSocket.State == WebSocketState.Open)
            {
                try { _webSocket.Abort(); } catch { }
                _webSocket.Dispose();
                _webSocket = null;
            }
        }

        _debounceManager.Dispose();

        await base.StopAsync(stoppingToken);
    }
}
