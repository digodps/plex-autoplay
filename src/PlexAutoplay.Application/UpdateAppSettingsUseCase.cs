namespace PlexAutoplay.Application;

/// <summary>Valores parciais aceitos por PUT /api/settings.</summary>
public sealed record UpdateAppSettingsRequest(
    string? PlexUrl,
    string? PlexToken,
    IReadOnlyList<string>? MediaRoots,
    int? SyncIntervalMinutes,
    bool? WebSocketEnabled = null);

public sealed record UpdateAppSettingsResult(bool Success, IReadOnlyList<string> Errors)
{
    public static UpdateAppSettingsResult Ok() => new(true, []);
    public static UpdateAppSettingsResult Invalid(params string[] errors) => new(false, errors);
}

/// <summary>
/// Valida e persiste configurações operacionais. Tudo é validado antes de
/// qualquer escrita; o token só muda quando enviado explicitamente.
/// SyncIntervalMinutes é ignorado (deprecated) para compatibilidade backwards.
/// </summary>
public sealed class UpdateAppSettingsUseCase
{
    private readonly IAppSettingsStore _store;
    private readonly IPlexUrlValidator _plexUrlValidator;

    public UpdateAppSettingsUseCase(IAppSettingsStore store, IPlexUrlValidator plexUrlValidator)
    {
        _store = store;
        _plexUrlValidator = plexUrlValidator;
    }

    public async Task<UpdateAppSettingsResult> ExecuteAsync(UpdateAppSettingsRequest request)
    {
        var errors = new List<string>();
        var current = await _store.GetAsync();

        var plexUrl = request.PlexUrl ?? current.PlexUrl;
        var (normalizedUrl, plexUrlError) = PlexUrlRules.Normalize(plexUrl);
        if (plexUrlError is not null)
        {
            errors.Add(plexUrlError);
        }

        // SSRF protection: validate Plex URL against allowlist and private IP ranges
        if (errors.Count == 0 && !string.IsNullOrWhiteSpace(normalizedUrl))
        {
            var urlValidation = await _plexUrlValidator.ValidateAsync(normalizedUrl);
            if (!urlValidation.IsValid)
            {
                errors.Add("plexUrlInvalid");
            }
        }

        var mediaRoots = current.MediaRoots;
        if (request.MediaRoots is not null)
        {
            var (roots, rootsErrors) = MediaRoots.Normalize(request.MediaRoots);
            errors.AddRange(rootsErrors);
            mediaRoots = roots;
        }

        // SyncIntervalMinutes é ignorado (deprecated) — mantido apenas para compatibilidade backwards
        // Se o frontend ainda envia, é simplesmente descartado

        if (errors.Count > 0)
        {
            return UpdateAppSettingsResult.Invalid([.. errors]);
        }

        var token = request.PlexToken is null ? current.PlexToken : request.PlexToken.Trim();
        var webSocketEnabled = request.WebSocketEnabled ?? current.WebSocketEnabled;
        await _store.SaveAsync(new AppSettingsSnapshot(normalizedUrl, token, mediaRoots, current.AutoPlayEnabled, current.JwtSecret, webSocketEnabled));

        return UpdateAppSettingsResult.Ok();
    }
}
