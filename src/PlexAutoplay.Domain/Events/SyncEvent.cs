namespace PlexAutoplay.Domain.Events;

public record SyncEvent(
    string EventId,
    SyncEventType Type,      // FullSync, LibrarySync, SeriesSync, EpisodeSync
    string? LibraryKey,
    string? SeriesKey,
    string? EpisodeKey,
    ScanForceMode? ScanForce,
    string Trigger,
    DateTime EnqueuedAt,
    int? RetryCount = null,
    string? JobId = null);   // Reference to the ScanJob PK for status updates.
                             // EventId is a trace/GUID; JobId maps to IScanJobRepository.GetByIdAsync.
