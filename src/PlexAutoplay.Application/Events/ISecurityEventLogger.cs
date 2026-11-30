namespace PlexAutoplay.Application.Events;

/// <summary>
/// Interface for logging structured security events.
/// </summary>
public interface ISecurityEventLogger
{
    /// <summary>
    /// Logs a security event asynchronously.
    /// </summary>
    /// <param name="securityEvent">The security event to log.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task LogAsync(SecurityEvent securityEvent, CancellationToken cancellationToken = default);
}