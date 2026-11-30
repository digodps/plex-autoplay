namespace PlexAutoplay.Infrastructure.Auth;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Entities;
using System.Security.Cryptography;

/// <summary>
/// Implementation of refresh token service with rotation and theft detection.
/// </summary>
public class RefreshTokenService : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _repository;
    private readonly ILogger<RefreshTokenService> _logger;
    private const int RefreshTokenBytes = 32;
    private const int RefreshTokenExpiryDays = 30;

    public RefreshTokenService(IRefreshTokenRepository repository, ILogger<RefreshTokenService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<string> GenerateRefreshTokenAsync(string userId)
    {
        var tokenBytes = RandomNumberGenerator.GetBytes(RefreshTokenBytes);
        var plainToken = Convert.ToBase64String(tokenBytes);
        var tokenHash = HashToken(plainToken);
        var familyId = Guid.NewGuid().ToString("N");

        var refreshToken = new RefreshToken
        {
            TokenHash = tokenHash,
            UserId = userId,
            ExpiresAt = DateTime.UtcNow.AddDays(RefreshTokenExpiryDays),
            CreatedAt = DateTime.UtcNow,
            RevokedAt = null,
            ReplacedByTokenHash = null,
            FamilyId = familyId
        };

        await _repository.CreateAsync(refreshToken);
        _logger.LogDebug("Generated refresh token for user {UserId}, family {FamilyId}", userId, familyId);

        return plainToken;
    }

    public async Task<string?> RotateAsync(string presentedTokenHash)
    {
        var existingToken = await _repository.GetByHashAsync(presentedTokenHash);

        if (existingToken == null)
        {
            _logger.LogWarning("Refresh token rotation attempted with unknown token hash");
            return null;
        }

        if (!existingToken.IsValid)
        {
            // Check for theft: token was revoked but has a replacement
            if (existingToken.RevokedAt != null && existingToken.ReplacedByTokenHash != null)
            {
                await DetectTheftAsync(presentedTokenHash);
            }
            _logger.LogWarning("Refresh token rotation attempted with invalid token (expired or revoked)");
            return null;
        }

        // Generate new token in same family
        var newTokenBytes = RandomNumberGenerator.GetBytes(RefreshTokenBytes);
        var newPlainToken = Convert.ToBase64String(newTokenBytes);
        var newTokenHash = HashToken(newPlainToken);

        // Revoke old token, link to new one
        await _repository.RevokeAsync(presentedTokenHash, newTokenHash);

        var newRefreshToken = new RefreshToken
        {
            TokenHash = newTokenHash,
            UserId = existingToken.UserId,
            ExpiresAt = DateTime.UtcNow.AddDays(RefreshTokenExpiryDays),
            CreatedAt = DateTime.UtcNow,
            RevokedAt = null,
            ReplacedByTokenHash = null,
            FamilyId = existingToken.FamilyId
        };

        await _repository.CreateAsync(newRefreshToken);
        _logger.LogDebug("Rotated refresh token for user {UserId}, family {FamilyId}", existingToken.UserId, existingToken.FamilyId);

        return newPlainToken;
    }

    public async Task<bool> DetectTheftAsync(string presentedTokenHash)
    {
        var existingToken = await _repository.GetByHashAsync(presentedTokenHash);

        if (existingToken != null && existingToken.RevokedAt != null && existingToken.ReplacedByTokenHash != null)
        {
            // Token was already used (rotated) - this is theft!
            _logger.LogCritical("REFRESH TOKEN THEFT DETECTED for user {UserId}, family {FamilyId}. Revoking entire family.",
                existingToken.UserId, existingToken.FamilyId);
            await _repository.RevokeFamilyAsync(existingToken.FamilyId);
            return true;
        }

        return false;
    }

    public async Task RevokeAllForUserAsync(string userId)
    {
        await _repository.RevokeAllForUserAsync(userId);
        _logger.LogInformation("Revoked all refresh tokens for user {UserId}", userId);
    }

    public async Task CleanupExpiredAsync()
    {
        await _repository.CleanupExpiredAsync();
        _logger.LogDebug("Cleaned up expired refresh tokens");
    }

    private static string HashToken(string token)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(token);
        var hash = SHA256.HashData(bytes);
        return Convert.ToBase64String(hash);
    }
}