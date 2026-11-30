namespace PlexAutoplay.Application;

/// <summary>
/// Authorizes filesystem access requests against configured media roots.
/// </summary>
public interface IFileSystemAuthorizationService
{
    /// <summary>
    /// Authorizes a requested path against configured media roots.
    /// </summary>
    /// <param name="requestedPath">The path requested by the client.</param>
    /// <returns>Authorization result.</returns>
    Task<FileSystemAuthorizationResult> AuthorizePathAsync(string requestedPath);
}

/// <summary>
/// Result of filesystem path authorization.
/// </summary>
public record FileSystemAuthorizationResult
{
    /// <summary>
    /// Whether access is allowed.
    /// </summary>
    public required bool IsAllowed { get; init; }

    /// <summary>
    /// The normalized/canonical path (if allowed).
    /// </summary>
    public string? NormalizedPath { get; init; }

    /// <summary>
    /// Error message if access is denied.
    /// </summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Whether no media roots are configured (requires setup).
    /// </summary>
    public bool MediaRootsNotConfigured { get; init; } = false;

    /// <summary>
    /// Creates an allowed result.
    /// </summary>
    public static FileSystemAuthorizationResult Allowed(string normalizedPath) =>
        new() { IsAllowed = true, NormalizedPath = normalizedPath };

    /// <summary>
    /// Creates a denied result.
    /// </summary>
    public static FileSystemAuthorizationResult Denied(string errorMessage) =>
        new() { IsAllowed = false, ErrorMessage = errorMessage };

    /// <summary>
    /// Creates a result indicating media roots are not configured.
    /// </summary>
    public static FileSystemAuthorizationResult NotConfigured() =>
        new() { IsAllowed = false, MediaRootsNotConfigured = true, ErrorMessage = "Media roots not configured. Please configure media roots in settings first." };
}