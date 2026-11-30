namespace PlexAutoplay.Application;

/// <summary>
/// Validates Plex URLs against allowlist and blocks private IP ranges to prevent SSRF.
/// </summary>
public interface IPlexUrlValidator
{
    /// <summary>
    /// Validates a Plex URL.
    /// </summary>
    /// <param name="url">The Plex URL to validate.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Validation result with success status and details.</returns>
    Task<PlexUrlValidationResult> ValidateAsync(string url, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result of Plex URL validation.
/// </summary>
public record PlexUrlValidationResult
{
    /// <summary>
    /// Whether the URL is valid and allowed.
    /// </summary>
    public required bool IsValid { get; init; }

    /// <summary>
    /// Error message if validation failed.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// The normalized/validated URL (if valid).
    /// </summary>
    public string? ValidatedUrl { get; init; }

    /// <summary>
    /// The resolved IP addresses (for logging).
    /// </summary>
    public IReadOnlyList<string> ResolvedIps { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Creates a successful validation result.
    /// </summary>
    public static PlexUrlValidationResult Success(string validatedUrl, IEnumerable<string> resolvedIps) =>
        new() { IsValid = true, ValidatedUrl = validatedUrl, ResolvedIps = resolvedIps.ToList() };

    /// <summary>
    /// Creates a failed validation result.
    /// </summary>
    public static PlexUrlValidationResult Failure(string errorMessage) =>
        new() { IsValid = false, ErrorMessage = errorMessage };
}