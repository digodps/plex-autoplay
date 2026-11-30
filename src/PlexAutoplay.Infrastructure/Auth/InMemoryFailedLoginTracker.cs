namespace PlexAutoplay.Infrastructure.Auth;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using System.Collections.Concurrent;

/// <summary>
/// In-memory implementation of failed login tracker with sliding window.
/// </summary>
public class InMemoryFailedLoginTracker : IFailedLoginTracker
{
    private readonly ILogger<InMemoryFailedLoginTracker> _logger;
    private readonly ConcurrentDictionary<string, FailedAttemptInfo> _attempts = new();
    private const int MaxAttempts = 5;
    private const int LockoutMinutes = 15;
    private readonly TimeSpan _window = TimeSpan.FromMinutes(LockoutMinutes);
    private readonly Timer _cleanupTimer;

    public InMemoryFailedLoginTracker(ILogger<InMemoryFailedLoginTracker> logger)
    {
        _logger = logger;
        // Cleanup expired entries every 5 minutes
        _cleanupTimer = new Timer(CleanupExpired, null, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(5));
    }

    public void RecordFailure(string username, string ipAddress)
    {
        var key = GetKey(username, ipAddress);
        var now = DateTime.UtcNow;

        _attempts.AddOrUpdate(key,
            _ => new FailedAttemptInfo
            {
                Count = 1,
                FirstAttempt = now,
                LastAttempt = now,
                AttemptTimes = new List<DateTime> { now }
            },
            (_, existing) =>
            {
                // Remove attempts outside the window
                var validAttempts = existing.AttemptTimes.Where(t => now - t < _window).ToList();
                validAttempts.Add(now);
                return new FailedAttemptInfo
                {
                    Count = validAttempts.Count,
                    FirstAttempt = validAttempts.First(),
                    LastAttempt = now,
                    AttemptTimes = validAttempts
                };
            });

        var current = _attempts[key];
        _logger.LogDebug("Failed login recorded for {Username} from {IpAddress}. Attempts in window: {Count}", username, ipAddress, current.Count);
    }

    public bool IsLocked(string username, string ipAddress)
    {
        var key = GetKey(username, ipAddress);
        if (_attempts.TryGetValue(key, out var info))
        {
            var now = DateTime.UtcNow;
            var validAttempts = info.AttemptTimes.Where(t => now - t < _window).Count();
            return validAttempts >= MaxAttempts;
        }
        return false;
    }

    public void Reset(string username, string ipAddress)
    {
        var key = GetKey(username, ipAddress);
        if (_attempts.TryRemove(key, out _))
        {
            _logger.LogDebug("Failed login counter reset for {Username} from {IpAddress}", username, ipAddress);
        }
    }

    public int GetFailedAttemptCount(string username, string ipAddress)
    {
        var key = GetKey(username, ipAddress);
        if (_attempts.TryGetValue(key, out var info))
        {
            var now = DateTime.UtcNow;
            return info.AttemptTimes.Count(t => now - t < _window);
        }
        return 0;
    }

    private static string GetKey(string username, string ipAddress) => $"{username}|{ipAddress}";

    private void CleanupExpired(object? state)
    {
        var now = DateTime.UtcNow;
        var expiredKeys = _attempts
            .Where(kvp => now - kvp.Value.LastAttempt > _window)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _attempts.TryRemove(key, out _);
        }

        if (expiredKeys.Count > 0)
        {
            _logger.LogDebug("Cleaned up {Count} expired failed login tracking entries", expiredKeys.Count);
        }
    }

    private sealed class FailedAttemptInfo
    {
        public int Count { get; init; }
        public DateTime FirstAttempt { get; init; }
        public DateTime LastAttempt { get; init; }
        public List<DateTime> AttemptTimes { get; init; } = new();
    }
}