namespace PlexAutoplay.Domain.Events;

/// <summary>
/// Controls marker skip behavior during synchronization.
/// SyncMode controls scope; ScanForceMode controls skip behavior.
/// </summary>
public enum ScanForceMode
{
    /// <summary>Skip if has both intro AND credits (default behavior).</summary>
    Default,
    /// <summary>Never skip — full rescan on all episodes.</summary>
    ForceAll,
    /// <summary>Only process episodes without any markers.</summary>
    DeltaOnly,
    /// <summary>Only process episodes with partial markers (intro without credits OR credits without intro).</summary>
    PartialOnly
}
