namespace PlexAutoplay.Application;

/// <summary>
/// Repository for password history to prevent reuse.
/// </summary>
public interface IPasswordHistoryRepository
{
    /// <summary>
    /// Adds a password hash to history for a user.
    /// </summary>
    Task AddAsync(string userId, string passwordHash);

    /// <summary>
    /// Gets the most recent password hashes for a user.
    /// </summary>
    Task<IReadOnlyList<string>> GetRecentHashesAsync(string userId, int count);
}