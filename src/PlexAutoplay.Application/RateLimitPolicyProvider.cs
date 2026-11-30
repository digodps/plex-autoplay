namespace PlexAutoplay.Application;

using Microsoft.Extensions.Options;

/// <summary>
/// Provides rate limit policies for endpoints.
/// </summary>
public interface IRateLimitPolicyProvider
{
    /// <summary>
    /// Gets the rate limit policy for a given endpoint path.
    /// </summary>
    /// <param name="path">The request path.</param>
    /// <returns>The rate limit policy, or null if no specific policy (uses default).</returns>
    RateLimitPolicy? GetPolicy(string path);

    /// <summary>
    /// Gets the default rate limit policy.
    /// </summary>
    RateLimitPolicy GetDefaultPolicy();
}

/// <summary>
/// Provides rate limit policies from configuration.
/// </summary>
public class RateLimitPolicyProvider : IRateLimitPolicyProvider
{
    private readonly RateLimitOptions _options;

    public RateLimitPolicyProvider(IOptions<RateLimitOptions> options)
    {
        _options = options.Value;
    }

    public RateLimitPolicy? GetPolicy(string path)
    {
        // Normalize path for matching
        var normalizedPath = path.TrimEnd('/').ToLowerInvariant();

        // Check for exact match first
        if (_options.Policies.TryGetValue(normalizedPath, out var exactPolicy))
        {
            return exactPolicy;
        }

        // Check for prefix matches (e.g., "/api/auth/" matches "/api/auth/login")
        foreach (var (policyPath, policy) in _options.Policies)
        {
            if (normalizedPath.StartsWith(policyPath.TrimEnd('/').ToLowerInvariant() + "/"))
            {
                return policy;
            }
        }

        return null;
    }

    public RateLimitPolicy GetDefaultPolicy() => _options.DefaultPolicy;
}