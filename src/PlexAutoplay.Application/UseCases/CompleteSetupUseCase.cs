namespace PlexAutoplay.Application.UseCases;

using Microsoft.Extensions.Options;

public enum SetupStatus
{
    Success,
    InvalidPassword,
    InvalidSettings,
    AlreadyConfigured
}

public sealed record CompleteSetupRequest(
    string? NewPassword,
    string? PlexUrl,
    string? PlexToken,
    IReadOnlyList<string>? MediaRoots);

public sealed record CompleteSetupResult(SetupStatus Status, IReadOnlyList<string> Errors)
{
    public static CompleteSetupResult Ok() => new(SetupStatus.Success, []);
    public static CompleteSetupResult Fail(SetupStatus status, params string[] errors) => new(status, errors);
}

/// <summary>
/// Conclui o primeiro acesso: credenciais do Plex e
/// diretórios de mídia, persiste a configuração e só então cria a senha do operador.
/// </summary>
public class CompleteSetupUseCase
{
    private static readonly TimeSpan PlexTimeout = TimeSpan.FromSeconds(10);

    private readonly IAuthCredentialStore _credentials;
    private readonly IPasswordHasher _hasher;
    private readonly IAppSettingsStore _settings;
    private readonly IPlexApiClient _plexClient;
    private readonly IPlexUrlValidator _plexUrlValidator;
    private readonly IHaveIBeenPwnedClient _hibpClient;
    private readonly PasswordPolicyOptions _passwordPolicyOptions;

    public CompleteSetupUseCase(
        IAuthCredentialStore credentials,
        IPasswordHasher hasher,
        IAppSettingsStore settings,
        IPlexApiClient plexClient,
        IPlexUrlValidator plexUrlValidator,
        IHaveIBeenPwnedClient hibpClient,
        IOptions<PasswordPolicyOptions> passwordPolicyOptions)
    {
        _credentials = credentials;
        _hasher = hasher;
        _settings = settings;
        _plexClient = plexClient;
        _plexUrlValidator = plexUrlValidator;
        _hibpClient = hibpClient;
        _passwordPolicyOptions = passwordPolicyOptions.Value;
    }

    public async Task<CompleteSetupResult> ExecuteAsync(CompleteSetupRequest request)
    {
        if (await _credentials.IsConfiguredAsync())
        {
            return CompleteSetupResult.Fail(SetupStatus.AlreadyConfigured, "Configuração inicial já concluída");
        }

        var validation = PasswordPolicy.Validate(request.NewPassword, _passwordPolicyOptions);
        if (!validation.IsValid)
        {
            return CompleteSetupResult.Fail(SetupStatus.InvalidPassword, validation.Errors.ToArray());
        }

        // Check for breached password (async, non-blocking if disabled)
        if (_passwordPolicyOptions.EnableBreachCheck)
        {
            var isBreached = await _hibpClient.IsBreachedAsync(request.NewPassword!);
            if (isBreached)
            {
                return CompleteSetupResult.Fail(SetupStatus.InvalidPassword, "Esta senha foi encontrada em vazamentos de dados conhecidos. Por favor, escolha outra senha.");
            }
        }

        var (plexUrl, plexUrlError) = PlexUrlRules.Normalize(request.PlexUrl);
        var (mediaRoots, mediaRootErrors) = MediaRoots.Normalize(request.MediaRoots);

        var errors = new List<string>();
        if (plexUrlError is not null) errors.Add(plexUrlError);
        errors.AddRange(mediaRootErrors);
        if (string.IsNullOrWhiteSpace(request.PlexToken))
        {
            errors.Add("plex_token: informe o token de acesso do Plex");
        }

        // SSRF protection: validate Plex URL against allowlist and private IP ranges
        if (!string.IsNullOrWhiteSpace(plexUrl))
        {
            var urlValidation = await _plexUrlValidator.ValidateAsync(plexUrl);
            if (!urlValidation.IsValid)
            {
                errors.Add($"plex_url: {urlValidation.ErrorMessage}");
            }
        }

        if (errors.Count > 0)
        {
            return new CompleteSetupResult(SetupStatus.InvalidSettings, [.. errors]);
        }

        try
        {
            var identity = await _plexClient
                .GetIdentityAsync(plexUrl, request.PlexToken!.Trim())
                .WaitAsync(PlexTimeout);

            if (identity.Failed)
            {
                return CompleteSetupResult.Fail(
                    SetupStatus.InvalidSettings,
                    $"plex_url: não foi possível validar a conexão com o Plex ({identity.ErrorMessage})");
            }
        }
        catch (TimeoutException)
        {
            return CompleteSetupResult.Fail(
                SetupStatus.InvalidSettings,
                "plex_url: o Plex não respondeu em 10 segundos");
        }

        var current = await _settings.GetAsync();
        await _settings.SaveAsync(new AppSettingsSnapshot(
            plexUrl,
            request.PlexToken.Trim(),
            mediaRoots,
            current.SyncIntervalMinutes,
            current.AutoPlayEnabled));

        var created = await _credentials.CreateAsync(_hasher.Hash(request.NewPassword!));
        if (!created)
        {
            return CompleteSetupResult.Fail(SetupStatus.AlreadyConfigured, "Configuração inicial já concluída");
        }

        return CompleteSetupResult.Ok();
    }
}
