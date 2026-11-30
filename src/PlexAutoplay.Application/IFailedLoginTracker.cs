namespace PlexAutoplay.Application;

/// <summary>
/// Tracks failed login attempts for account lockout protection.
/// </summary>
public interface IFailedLoginTracker
{
    /// <summary>
    /// Records a failed login attempt.
    /// </summary>
    /// <param name="username">The username/identifier attempted.</param>
    /// <param name="ipAddress">The client IP address.</param>
    void RecordFailure(string username, string ipAddress);

    /// <summary>
    /// Checks if the account is locked for the given username and IP.
    /// </summary>
    /// <param name="username">The username/identifier.</param>
    /// <param name="ipAddress">The client IP address.</param>
    /// <returns>True if locked, false otherwise.</returns>
    bool IsLocked(string username, string ipAddress);

    /// <summary>
    /// Resets the failed attempt counter for successful login.
    /// </summary>
    /// <param name="username">The username/identifier.</param>
    /// <param name="ipAddress">The client IP address.</param>
    void Reset(string username, string ipAddress);

    /// <summary>
    /// Gets the current failed attempt count for a username/IP combination.
    /// </summary>
    /// <param name="username">The username/identifier.</param>
    /// <param name="ipAddress">The client IP address.</param>
    /// <returns>The number of failed attempts in the current window.</returns>
    int GetFailedAttemptCount(string username, string ipAddress);
}