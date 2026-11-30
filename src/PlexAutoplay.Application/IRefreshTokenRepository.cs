namespace PlexAutoplay.Application;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Repository for refresh token persistence.
/// </summary>
public interface IRefreshTokenRepository
{
    /// <summary>
    /// Creates a new refresh token record.
    /// </summary>
    Task CreateAsync(RefreshToken refreshToken);

    /// <summary>
    /// Gets a refresh token by its hash.
    /// </summary>
    Task<RefreshToken?> GetByHashAsync(string tokenHash);

    /// <summary>
    /// Marks a refresh token as revoked.
    /// </summary>
    Task RevokeAsync(string tokenHash, string? replacedByTokenHash = null);

    /// <summary>
    /// Revokes all tokens in a family (identified by FamilyId).
    /// </summary>
    Task RevokeFamilyAsync(string familyId);

    /// <summary>
    /// Revokes all refresh tokens for a user.
    /// </summary>
    Task RevokeAllForUserAsync(string userId);

    /// <summary>
    /// Removes expired refresh tokens from storage.
    /// </summary>
    Task CleanupExpiredAsync();
}