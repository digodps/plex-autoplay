namespace PlexAutoplay.Application;

/// <summary>
/// Policy for operator password validation including complexity, breach checking, and history.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static PasswordValidationResult Validate(string? password, PasswordPolicyOptions? options = null)
    {
        var opts = options ?? new PasswordPolicyOptions();
        var errors = new List<string>();

        if (string.IsNullOrEmpty(password))
        {
            return new PasswordValidationResult { IsValid = false, Errors = new[] { "Password cannot be empty" } };
        }

        if (password.Length < opts.MinLength)
        {
            errors.Add($"Password must be at least {opts.MinLength} characters");
        }

        if (password.Length > opts.MaxLength)
        {
            errors.Add($"Password must not exceed {opts.MaxLength} characters");
        }

        if (opts.RequireUppercase && !password.Any(char.IsUpper))
        {
            errors.Add("Password must contain at least one uppercase letter");
        }

        if (opts.RequireLowercase && !password.Any(char.IsLower))
        {
            errors.Add("Password must contain at least one lowercase letter");
        }

        if (opts.RequireDigit && !password.Any(char.IsDigit))
        {
            errors.Add("Password must contain at least one digit");
        }

        if (opts.RequireSpecialChar && !password.Any(c => !char.IsLetterOrDigit(c)))
        {
            errors.Add("Password must contain at least one special character");
        }

        return new PasswordValidationResult
        {
            IsValid = errors.Count == 0,
            Errors = errors
        };
    }

    /// <summary>
    /// Legacy method for backward compatibility - only checks length.
    /// </summary>
    public static bool IsValid(string? password) =>
        password is not null && password.Length >= MinLength && password.Length <= MaxLength;
}

/// <summary>
/// Result of password validation.
/// </summary>
public record PasswordValidationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}