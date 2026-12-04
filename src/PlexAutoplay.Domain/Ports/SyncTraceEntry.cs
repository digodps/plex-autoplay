namespace PlexAutoplay.Domain.Ports;

/// <summary>Entrada de trace de sincronização para timeline da UI.</summary>
public sealed record SyncTraceEntry(
    string JobId,
    string EventType,  // "series" | "episode" | "library" | "step"
    string? Title,
    string? Subtitle,
    string? Status,    // "processing" | "detected" | "skipped" | "error"
    string? LibraryKey,
    string? LibraryTitle,
    string? SeriesKey,
    string? SeriesTitle,
    string? EpisodeKey,
    string? SeasonNumber,
    string? EpisodeNumber,
    string? MarkerDetails,
    DateTime Timestamp
);
