namespace PlexAutoplay.Application.UseCases;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;

public class SyncTriggerGateway
{
    private readonly ISyncEventStore _eventStore;
    private readonly ILogger<SyncTriggerGateway> _logger;

    public SyncTriggerGateway(ISyncEventStore eventStore, ILogger<SyncTriggerGateway> logger)
    {
        _eventStore = eventStore;
        _logger = logger;
    }

    /// <summary>
    /// FIX (Clean Code #2): Accepts optional JobId to link event to ScanJob.
    /// FIX: Returns `EnqueueResult` (not fire-and-forget).
    /// </summary>
    public async Task<EnqueueResult> TriggerAsync(SyncEventType type, string? libraryKey = null,
        string? seriesKey = null, string? episodeKey = null,
        ScanForceMode? scanForce = null, string trigger = "manual",
        string? jobId = null)
    {
        var @event = new SyncEvent(
            Guid.NewGuid().ToString("N"),
            type, libraryKey, seriesKey, episodeKey,
            scanForce, trigger, DateTime.UtcNow,
            JobId: jobId);

        try
        {
            await _eventStore.PushAsync(@event);
            _logger.LogDebug("Evento de sincronização enfileirado: {EventId} (JobId: {JobId})",
                @event.EventId, @event.JobId);
            return EnqueueResult.Ok(@event.EventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enfileirar evento de sincronização: {EventId}", @event.EventId);
            return EnqueueResult.Failure(@event.EventId, ex.Message);
        }
    }
}
