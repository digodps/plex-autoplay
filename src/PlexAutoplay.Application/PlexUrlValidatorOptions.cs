namespace PlexAutoplay.Application;

/// <summary>
/// Configuration options for Plex URL validation.
/// </summary>
public class PlexUrlValidatorOptions
{
    public const string SectionName = "PlexUrlValidator";

    /// <summary>
    /// Allowed hosts for Plex URLs. Supports exact matches and wildcard subdomains (e.g., "*.plex.direct").
    /// Set via PLEX_ALLOWED_HOSTS environment variable (comma-separated).
    /// </summary>
    public List<string> AllowedHosts { get; init; } = new();
}