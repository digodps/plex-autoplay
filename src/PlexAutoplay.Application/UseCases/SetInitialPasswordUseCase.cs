namespace PlexAutoplay.Application.UseCases;

using Microsoft.Extensions.Options;

/// <summary>
/// Define a senha inicial do administrador (fase 1 do setup).
/// Não configura Plex nem media roots - apenas cria a credencial.
/// </summary>
public class SetInitialPasswordUseCase
{
    private readonly IAuthCredentialStore _credentials;
    private readonly IPasswordHasher _hasher;
    private readonly IHaveIBeenPwnedClient _hibpClient;
    private readonly PasswordPolicyOptions _passwordPolicyOptions;

    public SetInitialPasswordUseCase(
        IAuthCredentialStore credentials,
        IPasswordHasher hasher,
        IHaveIBeenPwnedClient hibpClient,
        IOptions<PasswordPolicyOptions> passwordPolicyOptions)
    {
        _credentials = credentials;
        _hasher = hasher;
        _hibpClient = hibpClient;
        _passwordPolicyOptions = passwordPolicyOptions.Value;
    }

    public async Task<SetInitialPasswordResult> ExecuteAsync(string password)
    {
        if (await _credentials.IsConfiguredAsync())
        {
            return SetInitialPasswordResult.Fail(SetInitialPasswordStatus.AlreadyConfigured, "Configuração inicial já concluída");
        }

        var validation = PasswordPolicy.Validate(password, _passwordPolicyOptions);
        if (!validation.IsValid)
        {
            return SetInitialPasswordResult.Fail(SetInitialPasswordStatus.InvalidPassword, string.Join("; ", validation.Errors));
        }

        // Check for breached password (async, non-blocking if disabled)
        if (_passwordPolicyOptions.EnableBreachCheck)
        {
            var isBreached = await _hibpClient.IsBreachedAsync(password);
            if (isBreached)
            {
                return SetInitialPasswordResult.Fail(SetInitialPasswordStatus.InvalidPassword, "Esta senha foi encontrada em vazamentos de dados conhecidos. Por favor, escolha outra senha.");
            }
        }

        var created = await _credentials.CreateAsync(_hasher.Hash(password));
        if (!created)
        {
            return SetInitialPasswordResult.Fail(SetInitialPasswordStatus.AlreadyConfigured, "Configuração inicial já concluída");
        }

        return SetInitialPasswordResult.Ok();
    }
}

public enum SetInitialPasswordStatus
{
    Success,
    InvalidPassword,
    AlreadyConfigured
}

public sealed record SetInitialPasswordResult(SetInitialPasswordStatus Status, string? Error = null)
{
    public static SetInitialPasswordResult Ok() => new(SetInitialPasswordStatus.Success);
    public static SetInitialPasswordResult Fail(SetInitialPasswordStatus status, string error) => new(status, error);
}