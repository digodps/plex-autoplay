using System.Collections.Generic;

namespace PlexAutoplay.Application;

/// <summary>Chaves das configurações operacionais salvas no SQLite.</summary>
public static class AppSettingKeys
{
    public const string PlexUrl = "PLEX_URL";
    public const string PlexToken = "PLEX_TOKEN";
    public const string JwtSecret = "JWT_SECRET";
    public const string MediaRoots = "MEDIA_ROOTS";
    public const string AutoPlayEnabled = "AUTOPLAY_ENABLED";
    public const string WebSocketEnabled = "WEBSOCKET_ENABLED";

    public static readonly string[] All =
    [
        PlexUrl,
        PlexToken,
        JwtSecret,
        MediaRoots,
        AutoPlayEnabled,
        WebSocketEnabled
    ];
}

/// <summary>Valores usados quando a chave não existe no banco nem no ambiente.</summary>
public static class AppSettingDefaults
{
    public const string JwtSecret = "";
    public const string PlexUrl = "";
    public const bool AutoPlayEnabled = true;
    public const bool WebSocketEnabled = false;
}

/// <summary>Configurações operacionais tipadas, lidas do SQLite.</summary>
public sealed record AppSettingsSnapshot(
    string PlexUrl,
    string PlexToken,
    IReadOnlyList<string> MediaRoots,
    bool AutoPlayEnabled,
    string JwtSecret = "",
    bool WebSocketEnabled = false)
{
    public bool PlexTokenSet => !string.IsNullOrEmpty(PlexToken);

    public static AppSettingsSnapshot Defaults => new(
        "",
        "",
        [],
        AppSettingDefaults.AutoPlayEnabled,
        "",
        AppSettingDefaults.WebSocketEnabled);
}

/// <summary>Porta de leitura/gravação das configurações operacionais no SQLite.</summary>
public interface IAppSettingsStore
{
    Task<AppSettingsSnapshot> GetAsync();
    Task SaveAsync(AppSettingsSnapshot settings);
}
