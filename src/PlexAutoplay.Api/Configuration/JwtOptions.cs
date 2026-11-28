namespace PlexAutoplay.Api.Configuration;

/// <summary>
/// Opções de configuração para JWT. Bind à seção "Jwt:" do appsettings.json / env vars.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Chave secreta para assinar/validar tokens (mín. 256 bits).</summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>Emissor do token.</summary>
    public string Issuer { get; set; } = "plex-autoplay";

    /// <summary>Audiência do token.</summary>
    public string Audience { get; set; } = "plex-autoplay";

    /// <summary>Tempo de expiração do access token em minutos.</summary>
    public int ExpirationMinutes { get; set; } = 60 * 24 * 30; // 30 dias
}
