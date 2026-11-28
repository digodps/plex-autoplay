namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Define a senha inicial do administrador (fase 1 do setup).
/// Não configura Plex nem media roots - apenas cria a credencial.
/// </summary>
public class SetInitialPasswordUseCase
{
    private readonly IAuthCredentialStore _credentials;
    private readonly IPasswordHasher _hasher;

    public SetInitialPasswordUseCase(
        IAuthCredentialStore credentials,
        IPasswordHasher hasher)
    {
        _credentials = credentials;
        _hasher = hasher;
    }

    public async Task<SetInitialPasswordResult> ExecuteAsync(string password)
    {
        if (await _credentials.IsConfiguredAsync())
        {
            return SetInitialPasswordResult.Fail(SetInitialPasswordStatus.AlreadyConfigured, "Configuração inicial já concluída");
        }

        if (!PasswordPolicy.IsValid(password))
        {
            return SetInitialPasswordResult.Fail(
                SetInitialPasswordStatus.InvalidPassword,
                $"A senha deve ter entre {PasswordPolicy.MinLength} e {PasswordPolicy.MaxLength} caracteres");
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