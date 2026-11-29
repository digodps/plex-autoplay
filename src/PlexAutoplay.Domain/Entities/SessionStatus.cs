namespace PlexAutoplay.Domain.Entities;

/// <summary>Alvo de skip de uma sessão (próximo marcador de intro/créditos).</summary>
public sealed record MarkerTarget(
    string Kind,
    long StartMs,
    long EndMs,
    long MsUntilSkip);

/// <summary>Snapshot de uma sessão ativa no Plex.</summary>
public sealed record SessionStatus(
    string MachineIdentifier,
    string Product,
    string Platform,
    int RatingKey,
    long PositionMs,
    long DurationMs,
    string State,
    MarkerTarget? NextMarker,

    // Metadados diretos do Plex /status/sessions (Video element)
    string? GrandparentTitle,      // Show title
    string? ParentTitle,           // Season title
    string? Title,                 // Episode title
    int ParentIndex,               // Season number
    int Index,                     // Episode number
    string? GrandparentRatingKey,  // Show ratingKey
    string? ParentRatingKey,       // Season ratingKey
    string Type);                  // "episode" or "movie"
