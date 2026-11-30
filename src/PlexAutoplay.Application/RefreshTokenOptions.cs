namespace PlexAutoplay.Application;

/// <summary>
/// Configuration options for refresh tokens.
/// </summary>
public sealed class RefreshTokenOptions
{
    public const string SectionName = "RefreshToken";

    /// <summary>
    /// Refresh token expiry in days (sliding window).
    /// </summary>
    public int ExpiryDays { get; set; } = 30;

    /// <summary>
    /// Access token expiry in minutes.
    /// </summary>
    public int AccessTokenExpiryMinutes { get; set; } = 15;
}