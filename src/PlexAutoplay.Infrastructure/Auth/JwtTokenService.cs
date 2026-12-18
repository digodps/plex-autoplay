using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PlexAutoplay.Application;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace PlexAutoplay.Infrastructure.Auth;

public class JwtTokenService : ITokenService
{
    private readonly string _secret;
    private readonly SymmetricSecurityKey _key;
    private readonly ILogger<JwtTokenService> _logger;
    private readonly int _expirationMinutes;

    public JwtTokenService(string secret, ILogger<JwtTokenService> logger, IOptions<RefreshTokenOptions> options)
    {
        ValidateSecret(secret);
        _secret = secret;
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        _logger = logger;
        _expirationMinutes = options.Value.AccessTokenExpiryMinutes;
    }

    /// <summary>
    /// Validates the JWT secret at startup. Throws if invalid.
    /// </summary>
    public static void ValidateSecret(string secret)
    {
        if (string.IsNullOrEmpty(secret))
        {
            throw new InvalidOperationException("JWT secret is not configured. Set a strong secret (min 32 chars) in settings or environment.");
        }

        var bytes = Encoding.UTF8.GetBytes(secret);
        if (bytes.Length < 32)
        {
            throw new InvalidOperationException($"JWT secret must be at least 32 bytes (256 bits). Current length: {bytes.Length} bytes.");
        }
    }

    public string GenerateToken()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "admin"),
            new Claim(ClaimTypes.Role, "admin"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var credentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "plex-autoplay",
            audience: "plex-autoplay",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_expirationMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public bool ValidateToken(string token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        try
        {
            var handler = new JwtSecurityTokenHandler();
            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = "plex-autoplay",
                ValidAudience = "plex-autoplay",
                IssuerSigningKey = _key,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(30)
            }, out _);
            return true;
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning(ex, "Token JWT inválido");
            return false;
        }
    }
}