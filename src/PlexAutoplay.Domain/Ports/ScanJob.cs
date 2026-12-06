namespace PlexAutoplay.Domain.Ports;

/// <summary>Linha de log de varredura.</summary>
public sealed record ScanLogEntry(
    DateTime Timestamp,
    string Message,
    string Level,
    string? Suggestion,
    string? JobId = null,
    string? JobStatus = null);

/// <summary>Representa job de varredura.</summary>
public class ScanJob
{
    public string JobId { get; set; } = "";
    public string Status { get; set; } = "queued";
    public string Trigger { get; set; } = "scheduled"; // "scheduled" | "manual"
    public int Processed { get; set; }
    public int Skipped { get; set; }
    public int Errors { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public long DurationSeconds { get; set; }
    public List<ScanLogEntry> Logs { get; } = [];

    // Trace fields
    public string? CurrentStep { get; set; }
    public string? CurrentLibraryKey { get; set; }
    public string? CurrentLibraryTitle { get; set; }
    public string? CurrentSeriesKey { get; set; }
    public string? CurrentSeriesTitle { get; set; }
    public string? CurrentEpisodeKey { get; set; }
    public string? CurrentEpisodeTitle { get; set; }
    public int? CurrentSeasonNumber { get; set; }
    public int? CurrentEpisodeNumber { get; set; }
    public DateTime? StepStartedAt { get; set; }
    public string? CurrentMarkerStatus { get; set; }
    public string? CurrentMarkerDetails { get; set; }
    public string? CurrentMarkerError { get; set; }

    // Scan force mode (passed from API request to background service)
    public string? ScanMode { get; set; }
}