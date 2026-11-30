namespace PlexAutoplay.Api.Configuration;

/// <summary>
/// Configuration options for Content Security Policy.
/// </summary>
public sealed class CspOptions
{
    public const string SectionName = "Csp";

    /// <summary>
    /// Whether to use Report-Only mode (for development/testing).
    /// </summary>
    public bool ReportOnly { get; set; } = false;

    /// <summary>
    /// Additional script sources (e.g., CDN domains).
    /// </summary>
    public List<string> ScriptSources { get; init; } = new();

    /// <summary>
    /// Additional style sources.
    /// </summary>
    public List<string> StyleSources { get; init; } = new();

    /// <summary>
    /// Additional image sources.
    /// </summary>
    public List<string> ImageSources { get; init; } = new();

    /// <summary>
    /// Additional font sources.
    /// </summary>
    public List<string> FontSources { get; init; } = new();

    /// <summary>
    /// Additional connect sources (for API calls, WebSockets, etc.).
    /// </summary>
    public List<string> ConnectSources { get; init; } = new();

    /// <summary>
    /// Additional allowed hosts for connect-src (e.g., "example.com:8081", "192.168.1.100").
    /// Supports host:port format. Use '*' for any port on a host.
    /// </summary>
    public List<string> AllowedConnectHosts { get; init; } = new();
}