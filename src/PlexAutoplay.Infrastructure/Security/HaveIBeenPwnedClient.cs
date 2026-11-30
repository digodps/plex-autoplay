namespace PlexAutoplay.Infrastructure.Security;

using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Client for checking passwords against HaveIBeenPwned API using k-anonymity model.
/// </summary>
public class HaveIBeenPwnedClient : IHaveIBeenPwnedClient
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<HaveIBeenPwnedClient> _logger;
    private const string ApiBaseUrl = "https://api.pwnedpasswords.com/range/";
    private const string UserAgent = "plex-autoplay-security";
    private static readonly TimeSpan CacheExpiry = TimeSpan.FromHours(24);

    public HaveIBeenPwnedClient(HttpClient httpClient, IMemoryCache cache, ILogger<HaveIBeenPwnedClient> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        _httpClient.Timeout = TimeSpan.FromSeconds(5);
    }

    public async Task<bool> IsBreachedAsync(string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(password))
        {
            return false;
        }

        // Compute SHA-1 hash of password
        var sha1 = SHA1.HashData(Encoding.UTF8.GetBytes(password));
        var hashHex = Convert.ToHexString(sha1).ToUpperInvariant();
        
        // First 5 characters for k-anonymity
        var prefix = hashHex[..5];
        var suffix = hashHex[5..];

        // Check cache first
        var cacheKey = $"hibp:{prefix}";
        if (_cache.TryGetValue(cacheKey, out HashSet<string>? cachedSuffixes) && cachedSuffixes != null)
        {
            return cachedSuffixes.Contains(suffix);
        }

        try
        {
            // Query HIBP API
            var response = await _httpClient.GetStringAsync($"{ApiBaseUrl}{prefix}", cancellationToken);
            
            // Parse response: each line is "SUFFIX:COUNT"
            var suffixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in response.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split(':');
                if (parts.Length >= 1)
                {
                    suffixes.Add(parts[0].Trim().ToUpperInvariant());
                }
            }

            // Cache the result
            _cache.Set(cacheKey, suffixes, CacheExpiry);

            return suffixes.Contains(suffix);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "HaveIBeenPwned API request failed - fail-open (allowing password)");
            return false; // Fail-open for availability
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "HaveIBeenPwned API timeout - fail-open (allowing password)");
            return false; // Fail-open for availability
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error checking HaveIBeenPwned - fail-open (allowing password)");
            return false; // Fail-open for availability
        }
    }
}