namespace PlexAutoplay.Application;

/// <summary>
/// Represents a rate limit policy configuration.
/// </summary>
public record RateLimitPolicy
{
    /// <summary>
    /// Maximum number of requests permitted in the window.
    /// </summary>
    public required int PermitLimit { get; init; }

    /// <summary>
    /// Time window for the rate limit.
    /// </summary>
    public required TimeSpan Window { get; init; }

    /// <summary>
    /// Maximum number of requests that can be queued when limit is reached.
    /// </summary>
    public int QueueLimit { get; init; } = 0;

    /// <summary>
    /// Whether this endpoint is exempt from rate limiting.
    /// </summary>
    public bool IsExempt { get; init; } = false;
}

/// <summary>
/// Configuration options for rate limiting.
/// </summary>
public class RateLimitOptions
{
    public const string SectionName = "RateLimit";

    /// <summary>
    /// Per-endpoint policies keyed by path pattern.
    /// </summary>
    public Dictionary<string, RateLimitPolicy> Policies { get; init; } = new();

    /// <summary>
    /// Default policy for endpoints without specific configuration.
    /// </summary>
    public RateLimitPolicy DefaultPolicy { get; init; } = new()
    {
        PermitLimit = 100,
        Window = TimeSpan.FromMinutes(1)
    };
}