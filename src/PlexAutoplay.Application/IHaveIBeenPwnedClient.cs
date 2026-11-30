namespace PlexAutoplay.Application;

/// <summary>
/// Client for checking passwords against the HaveIBeenPwned API (k-anonymity model).
/// </summary>
public interface IHaveIBeenPwnedClient
{
    /// <summary>
    /// Checks if a password has been compromised in known data breaches.
    /// </summary>
    /// <param name="password">The password to check.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the password was found in breaches, false otherwise (or on error - fail-open).</returns>
    Task<bool> IsBreachedAsync(string password, CancellationToken cancellationToken = default);
}