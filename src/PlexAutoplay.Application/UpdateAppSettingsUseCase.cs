namespace PlexAutoplay.Application;

/// <summary>Valores parciais aceitos por PUT /api/settings.</summary>
public sealed record UpdateAppSettingsRequest(
    string? PlexUrl,
    string? PlexToken,
    IReadOnlyList<string>? MediaRoots,
    int? SyncIntervalMinutes);

public sealed record UpdateAppSettingsResult(bool Success, IReadOnlyList<string> Errors)
{
    public static UpdateAppSettingsResult Ok() => new(true, []);
    public static UpdateAppSettingsResult Invalid(params string[] errors) => new(false, errors);
}

/// <summary>
/// Valida e persiste configurações operacionais. Tudo é validado antes de
/// qualquer escrita; o token só muda quando enviado explicitamente.
/// </summary>
public sealed class UpdateAppSettingsUseCase
{
    private const int MinInterval = 1;
    private const int MaxInterval = 1440;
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
                errors.Add($"plex_url: {urlValidation.ErrorMessage}");
            }
        }

        var mediaRoots = current.MediaRoots;
        if (request.MediaRoots is not null)
        {
            var (roots, rootsErrors) = MediaRoots.Normalize(request.MediaRoots);
            errors.AddRange(rootsErrors);
            mediaRoots = roots;
        }

        var syncInterval = request.SyncIntervalMinutes ?? current.SyncIntervalMinutes;
        if (syncInterval is < MinInterval or > MaxInterval)
        {
            errors.Add($"sync_interval_minutes deve estar entre {MinInterval} e {MaxInterval}");
        }

        if (errors.Count > 0)
        {
            return UpdateAppSettingsResult.Invalid([.. errors]);
        }

        var token = request.PlexToken is null ? current.PlexToken : request.PlexToken.Trim();
        await _store.SaveAsync(new AppSettingsSnapshot(normalizedUrl, token, mediaRoots, syncInterval, current.AutoPlayEnabled, current.JwtSecret));

        return UpdateAppSettingsResult.Ok();
    }
}