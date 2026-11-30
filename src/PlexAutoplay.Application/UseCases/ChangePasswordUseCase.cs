namespace PlexAutoplay.Application.UseCases;

using Microsoft.Extensions.Options;

public enum ChangePasswordResult
{
    Success,
    InvalidPassword,
    WrongCurrentPassword,
    NotConfigured,
    PasswordReused,
    BreachedPassword
}

public record ChangePasswordValidationResult
{
    public bool IsValid { get; init; }
    public string[] Errors { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Troca a senha do operador autenticado após validar a senha atual.
/// </summary>
public class ChangePasswordUseCase
{
    private readonly IAuthCredentialStore _credentials;
    private readonly IPasswordHasher _hasher;
    private readonly IHaveIBeenPwnedClient _hibpClient;
    private readonly PasswordPolicyOptions _passwordPolicyOptions;
    private readonly IPasswordHistoryRepository _passwordHistory;

    public ChangePasswordUseCase(
        IAuthCredentialStore credentials,
        IPasswordHasher hasher,
        IHaveIBeenPwnedClient hibpClient,
        IOptions<PasswordPolicyOptions> passwordPolicyOptions,
        IPasswordHistoryRepository passwordHistory)
    {
        _credentials = credentials;
        _hasher = hasher;
        _hibpClient = hibpClient;
        _passwordPolicyOptions = passwordPolicyOptions.Value;
        _passwordHistory = passwordHistory;
    }

    public async Task<(ChangePasswordResult Result, ChangePasswordValidationResult? Validation)> ExecuteAsync(string? currentPassword, string? newPassword)
    {
        var validation = PasswordPolicy.Validate(newPassword, _passwordPolicyOptions);
        if (!validation.IsValid)
        {
            return (ChangePasswordResult.InvalidPassword, new ChangePasswordValidationResult { IsValid = false, Errors = validation.Errors.ToArray() });
        }

        // Check for breached password (async, non-blocking if disabled)
        if (_passwordPolicyOptions.EnableBreachCheck)
        {
            var isBreached = await _hibpClient.IsBreachedAsync(newPassword!);
            if (isBreached)
            {
                return (ChangePasswordResult.BreachedPassword, null);
            }
        }

        var hash = await _credentials.GetHashAsync();
        if (hash is null)
        {
            return (ChangePasswordResult.NotConfigured, null);
        }

        if (!_hasher.Verify(currentPassword ?? "", hash))
        {
            return (ChangePasswordResult.WrongCurrentPassword, null);
        }

        // Check password history (last 5)
        var history = await _passwordHistory.GetRecentHashesAsync("admin", _passwordPolicyOptions.HistoryCount);
        foreach (var oldHash in history)
        {
            if (_hasher.Verify(newPassword!, oldHash))
            {
                return (ChangePasswordResult.PasswordReused, null);
            }
        }

        var newHash = _hasher.Hash(newPassword!);
        var updated = await _credentials.UpdateAsync(newHash);
        if (!updated)
        {
            return (ChangePasswordResult.NotConfigured, null);
        }

        // Store in history
        await _passwordHistory.AddAsync("admin", newHash);

        return (ChangePasswordResult.Success, null);
    }
}