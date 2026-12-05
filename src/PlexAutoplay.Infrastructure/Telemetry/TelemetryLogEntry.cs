namespace PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// DTO representing a structured telemetry log entry with OpenTelemetry enrichment.
/// </summary>
public sealed class TelemetryLogEntry
{
    /// <summary>
    /// The UTC timestamp when the log was recorded.
    /// </summary>
    public DateTime Timestamp { get; init; }

    /// <summary>
    /// The log level (Debug, Information, Warning, Error, Fatal).
    /// </summary>
    public string Level { get; init; } = string.Empty;

    /// <summary>
    /// The log message text.
    /// </summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// OpenTelemetry trace ID (hex string), or null if not available.
    /// </summary>
    public string? TraceId { get; init; }

    /// <summary>
    /// OpenTelemetry span ID (hex string), or null if not available.
    /// </summary>
    public string? SpanId { get; init; }

    /// <summary>
    /// Additional structured properties from Serilog / OTel enrichment.
    /// </summary>
    public Dictionary<string, object>? Properties { get; init; }

    /// <summary>
    /// Auto-increment sequence number for ordering within the ring buffer.
    /// </summary>
    public long Sequence { get; init; }
}
