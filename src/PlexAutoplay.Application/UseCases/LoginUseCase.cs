namespace PlexAutoplay.Application.UseCases;

public enum LoginResult
{
    Success,
    InvalidPassword,
    NotConfigured
}

public class LoginUseCase
{
    private readonly ITokenService _tokenService;
    private readonly IAuthCredentialStore _credentials;
    private readonly IPasswordHasher _hasher;

    public LoginUseCase(ITokenService tokenService, IAuthCredentialStore credentials, IPasswordHasher hasher)
    {
        _tokenService = tokenService;
        _credentials = credentials;
        _hasher = hasher;
    }

    public async Task<(LoginResult Result, string? Token)> TryGenerateAsync(string password)
    {
        var isConfigured = await _credentials.IsConfiguredAsync();
        if (!isConfigured)
        {
            return (LoginResult.NotConfigured, null);
        }

        var hash = await _credentials.GetHashAsync();
        if (hash is null || !_hasher.Verify(password, hash))
        {
            return (LoginResult.InvalidPassword, null);
        }

        return (LoginResult.Success, _tokenService.GenerateToken());
    }
}
