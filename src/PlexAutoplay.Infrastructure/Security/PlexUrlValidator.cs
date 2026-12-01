namespace PlexAutoplay.Infrastructure.Security;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PlexAutoplay.Application;
using System.Net;
using System.Text.RegularExpressions;

/// <summary>
/// Validates Plex URLs. Defaults suit self-hosted LAN deployments: the
/// allowlist is optional (empty = allow all) and private IP ranges are
/// allowed (Plex lives on the LAN). Both can be hardened via
/// PLEX_ALLOWED_HOSTS (comma-separated) / PLEXURLVALIDATOR__ALLOWPRIVATENETWORKS.
/// </summary>
public class PlexUrlValidator : IPlexUrlValidator
{
    private readonly PlexUrlValidatorOptions _options;
    private readonly ILogger<PlexUrlValidator> _logger;
    private static readonly Regex HostnameRegex = new(@"^([a-zA-Z0-9]([a-zA-Z0-9\-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z]{2,}$|^(\d{1,3}\.){3}\d{1,3}$|^\[?[0-9a-fA-F:]+\]?$", RegexOptions.Compiled);
    
    // Private IP ranges (RFC1918, loopback, link-local, multicast)
    private static readonly (IPAddress Start, IPAddress End)[] PrivateRanges =
    {
        (IPAddress.Parse("10.0.0.0"), IPAddress.Parse("10.255.255.255")),           // RFC1918 Class A
        (IPAddress.Parse("172.16.0.0"), IPAddress.Parse("172.31.255.255")),         // RFC1918 Class B
        (IPAddress.Parse("192.168.0.0"), IPAddress.Parse("192.168.255.255")),       // RFC1918 Class C
        (IPAddress.Parse("127.0.0.0"), IPAddress.Parse("127.255.255.255")),         // Loopback
        (IPAddress.Parse("169.254.0.0"), IPAddress.Parse("169.254.255.255")),       // Link-local
        (IPAddress.Parse("224.0.0.0"), IPAddress.Parse("239.255.255.255")),         // Multicast
        // IPv6 equivalents
        (IPAddress.IPv6Loopback, IPAddress.IPv6Loopback),                            // ::1
    };

    public PlexUrlValidator(IOptions<PlexUrlValidatorOptions> options, ILogger<PlexUrlValidator> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<PlexUrlValidationResult> ValidateAsync(string url, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return PlexUrlValidationResult.Failure("URL cannot be empty");
        }

        // Parse URL
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return PlexUrlValidationResult.Failure("Invalid URL format");
        }

        if (uri.Scheme != "http" && uri.Scheme != "https")
        {
            return PlexUrlValidationResult.Failure("URL must use HTTP or HTTPS scheme");
        }

        // HTTP é permitido: o app é self-hosted e o Plex costuma estar na
        // mesma LAN (http://). Sem exigência dura de HTTPS.

        // Extract host
        var host = uri.Host;
        if (string.IsNullOrEmpty(host))
        {
            return PlexUrlValidationResult.Failure("URL must have a host");
        }

        // Check allowlist
        if (!IsHostAllowed(host))
        {
            _logger.LogWarning("Plex URL host not in allowlist: {Host}", host);
            return PlexUrlValidationResult.Failure($"Host '{host}' is not in the allowed hosts list");
        }

        // Resolve DNS and validate IPs
        var resolvedIps = new List<string>();
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
            foreach (var address in addresses)
            {
                resolvedIps.Add(address.ToString());
                
                if (!_options.AllowPrivateNetworks && IsPrivateIp(address))
                {
                    _logger.LogWarning("Plex URL resolves to private IP (blocked by configuration): {Host} -> {Ip}", host, address);
                    return PlexUrlValidationResult.Failure($"Host '{host}' resolves to a private/internal IP address");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to resolve DNS for Plex URL host: {Host}", host);
            return PlexUrlValidationResult.Failure($"Failed to resolve host '{host}'");
        }

        if (resolvedIps.Count == 0)
        {
            return PlexUrlValidationResult.Failure($"Host '{host}' did not resolve to any IP addresses");
        }

        _logger.LogDebug("Plex URL validated successfully: {Url} -> {Ips}", url, string.Join(", ", resolvedIps));
        return PlexUrlValidationResult.Success(url, resolvedIps);
    }

    private bool IsHostAllowed(string host)
    {
        if (_options.AllowedHosts == null || _options.AllowedHosts.Count == 0)
        {
            // Allowlist vazia = allow all (hardening opcional, não gate
            // obrigatório): deploys self-hosted apontam para hosts da LAN.
            return true;
        }

        foreach (var allowedPattern in _options.AllowedHosts)
        {
            if (MatchHostPattern(host, allowedPattern))
            {
                return true;
            }
        }

        return false;
    }

    private static bool MatchHostPattern(string host, string pattern)
    {
        // Allow-all wildcard
        if (pattern == "*")
        {
            return true;
        }

        // Exact match
        if (pattern == host)
        {
            return true;
        }

        // Wildcard subdomain match (e.g., "*.plex.direct")
        if (pattern.StartsWith("*."))
        {
            var suffix = pattern[2..];
            return host.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && host.Length > suffix.Length;
        }

        return false;
    }

    private static bool IsPrivateIp(IPAddress address)
    {
        // Check IPv4 ranges
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            var ipValue = (long)bytes[0] << 24 | (long)bytes[1] << 16 | (long)bytes[2] << 8 | bytes[3];

            foreach (var (start, end) in PrivateRanges)
            {
                if (start.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                {
                    var startBytes = start.GetAddressBytes();
                    var endBytes = end.GetAddressBytes();
                    var startValue = (long)startBytes[0] << 24 | (long)startBytes[1] << 16 | (long)startBytes[2] << 8 | startBytes[3];
                    var endValue = (long)endBytes[0] << 24 | (long)endBytes[1] << 16 | (long)endBytes[2] << 8 | endBytes[3];

                    if (ipValue >= startValue && ipValue <= endValue)
                    {
                        return true;
                    }
                }
            }
        }

        // Check IPv6 loopback
        if (address.Equals(IPAddress.IPv6Loopback))
        {
            return true;
        }

        // Check IPv6 unique local addresses (fc00::/7)
        if (address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            var bytes = address.GetAddressBytes();
            if ((bytes[0] & 0xfe) == 0xfc) // fc00::/7
            {
                return true;
            }
            
            // Link-local fe80::/10
            if ((bytes[0] == 0xfe) && (bytes[1] & 0xc0) == 0x80)
            {
                return true;
            }
        }

        return false;
    }
}