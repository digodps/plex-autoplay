namespace PlexAutoplay.Application;

/// <summary>
/// Service for managing refresh token lifecycle: generation, rotation, revocation, and theft detection.
/// </summary>
public interface IRefreshTokenService
{
    /// <summary>
    /// Generates a new refresh token for the user, stores its hash, and returns the plain token.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The plain refresh token (only returned once).</returns>
    Task<string> GenerateRefreshTokenAsync(string userId);

    /// <summary>
    /// Rotates a refresh token: validates the presented token, revokes it, creates a new one.
    /// </summary>
    /// <param name="presentedTokenHash">SHA-256 hash of the presented refresh token.</param>
    /// <returns>The new plain refresh token, or null if rotation failed (invalid/expired/theft).</returns>
    Task<string?> RotateAsync(string presentedTokenHash);

    /// <summary>
    /// Detects token theft: if a revoked token with a replacement is presented, revoke the entire family.
    /// </summary>
    /// <param name="presentedTokenHash">SHA-256 hash of the presented refresh token.</param>
    /// <returns>True if theft was detected and family revoked.</returns>
    Task<bool> DetectTheftAsync(string presentedTokenHash);

    /// <summary>
    /// Revokes all refresh tokens for a user (e.g., on password change or logout).
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    Task RevokeAllForUserAsync(string userId);

    /// <summary>
    /// Cleans up expired refresh tokens from storage.
    /// </summary>
    Task CleanupExpiredAsync();
}