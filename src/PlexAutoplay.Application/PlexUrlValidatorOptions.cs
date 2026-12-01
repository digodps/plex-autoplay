namespace PlexAutoplay.Application;

/// <summary>
/// Configuration options for Plex URL validation.
/// Section "PlexUrlValidator" -> env var PLEXURLVALIDATOR__ALLOWPRIVATENETWORKS.
/// The allowlist is set via PLEX_ALLOWED_HOSTS (comma-separated hosts, e.g.
/// "plex.lan,*.plex.direct") or via the configuration section.
/// </summary>
public class PlexUrlValidatorOptions
{
    public const string SectionName = "PlexUrlValidator";

    /// <summary>
    /// Comma-separated allowlist set in PLEX_ALLOWED_HOSTS. The env var is
    /// parsed explicitly because the configuration binder does not split a
    /// plain string value into a List&lt;string&gt;.
    /// </summary>
    public static string AllowedHostsEnvVar => "PLEX_ALLOWED_HOSTS";

    /// <summary>
    /// Allowed hosts for Plex URLs. Supports exact matches, wildcard subdomains
    /// (e.g., "*.plex.direct") and bare "*". Empty list = all hosts allowed
    /// (allowlist is an optional hardening, not a mandatory gate).
    /// </summary>
    public List<string> AllowedHosts { get; set; } = new();

    /// <summary>
    /// Allow URLs that resolve to private/internal IPs (RFC1918, loopback,
    /// link-local, ULA). Default true: this is a self-hosted app and the Plex
    /// server is normally on the LAN. Set to false (ideally together with an
    /// explicit AllowedHosts) to enforce SSRF protection in less-trusted
    /// deployments.
    /// </summary>
    public bool AllowPrivateNetworks { get; set; } = true;
}