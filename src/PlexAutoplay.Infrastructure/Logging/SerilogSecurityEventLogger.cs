namespace PlexAutoplay.Infrastructure.Logging;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Application.Events;
using Serilog;

/// <summary>
/// Serilog implementation of security event logger.
/// </summary>
public class SerilogSecurityEventLogger : ISecurityEventLogger
{
    private readonly ILogger<SerilogSecurityEventLogger> _logger;

    public SerilogSecurityEventLogger(ILogger<SerilogSecurityEventLogger> logger)
    {
        _logger = logger;
    }

    public Task LogAsync(SecurityEvent securityEvent, CancellationToken cancellationToken = default)
    {
        // Use Serilog's ForContext to attach the security event as a structured property
        Log.ForContext("SecurityEvent", securityEvent, destructureObjects: true)
           .Information("Security event: {EventType} - {Outcome} - User: {UserId} - IP: {IpAddress} - CorrelationId: {CorrelationId}",
               securityEvent.EventType,
               securityEvent.Outcome,
               securityEvent.UserId,
               securityEvent.IpAddress,
               securityEvent.CorrelationId);

        return Task.CompletedTask;
    }
}