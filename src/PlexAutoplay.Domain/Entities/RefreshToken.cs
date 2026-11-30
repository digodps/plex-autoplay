namespace PlexAutoplay.Domain.Entities;

/// <summary>
/// Represents a refresh token stored for rotation and revocation tracking.
/// </summary>
public record RefreshToken
{
    /// <summary>
    /// SHA-256 hash of the refresh token (primary key).
    /// </summary>
    public required string TokenHash { get; init; }

    /// <summary>
    /// User identifier (e.g., "admin").
    /// </summary>
    public required string UserId { get; init; }

    /// <summary>
    /// When this refresh token expires.
    /// </summary>
    public required DateTime ExpiresAt { get; init; }

    /// <summary>
    /// When this refresh token was created.
    /// </summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// When this refresh token was revoked (null if active).
    /// </summary>
    public DateTime? RevokedAt { get; init; }

    /// <summary>
    /// Hash of the token that replaced this one (for rotation chain).
    /// </summary>
    public string? ReplacedByTokenHash { get; init; }

    /// <summary>
    /// Family identifier for theft detection (all tokens in a rotation chain share this).
    /// </summary>
    public required string FamilyId { get; init; }

    /// <summary>
    /// Whether this token is currently valid (not expired, not revoked).
    /// </summary>
    public bool IsValid => RevokedAt == null && DateTime.UtcNow < ExpiresAt;
}