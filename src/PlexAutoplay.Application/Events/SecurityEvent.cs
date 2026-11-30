namespace PlexAutoplay.Application.Events;

/// <summary>
/// Structured security event for audit logging.
/// </summary>
public record SecurityEvent
{
    /// <summary>
    /// Type of security event (e.g., "auth.login.success", "security.ssrf.blocked").
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// User identifier (or "anonymous" for unauthenticated events).
    /// </summary>
    public required string UserId { get; init; }

    /// <summary>
    /// Client IP address.
    /// </summary>
    public required string IpAddress { get; init; }

    /// <summary>
    /// Correlation ID for request tracing.
    /// </summary>
    public required string CorrelationId { get; init; }

    /// <summary>
    /// Outcome of the event: "success" or "failure".
    /// </summary>
    public required string Outcome { get; init; }

    /// <summary>
    /// Additional event details (sanitized, no secrets).
    /// </summary>
    public required IReadOnlyDictionary<string, object?> Details { get; init; }

    /// <summary>
    /// Event timestamp (UTC).
    /// </summary>
    public required DateTime Timestamp { get; init; }

    /// <summary>
    /// Creates a success security event.
    /// </summary>
    public static SecurityEvent Success(
        string eventType,
        string userId,
        string ipAddress,
        string correlationId,
        IReadOnlyDictionary<string, object?> details) =>
        new()
        {
            EventType = eventType,
            UserId = userId,
            IpAddress = ipAddress,
            CorrelationId = correlationId,
            Outcome = "success",
            Details = details,
            Timestamp = DateTime.UtcNow
        };

    /// <summary>
    /// Creates a failure security event.
    /// </summary>
    public static SecurityEvent Failure(
        string eventType,
        string userId,
        string ipAddress,
        string correlationId,
        IReadOnlyDictionary<string, object?> details) =>
        new()
        {
            EventType = eventType,
            UserId = userId,
            IpAddress = ipAddress,
            CorrelationId = correlationId,
            Outcome = "failure",
            Details = details,
            Timestamp = DateTime.UtcNow
        };
}