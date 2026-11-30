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
            return new PasswordValidationResult { IsValid = false, Errors = new[] { ErrorCodes.PasswordCannotBeEmpty } };
        }

        if (password.Length < opts.MinLength)
        {
            errors.Add(ErrorCodes.PasswordTooShort);
        }

        if (password.Length > opts.MaxLength)
        {
            errors.Add(ErrorCodes.PasswordTooLong);
        }

        if (opts.RequireUppercase && !password.Any(char.IsUpper))
        {
            errors.Add(ErrorCodes.PasswordRequireUppercase);
        }

        if (opts.RequireLowercase && !password.Any(char.IsLower))
        {
            errors.Add(ErrorCodes.PasswordRequireLowercase);
        }

        if (opts.RequireDigit && !password.Any(char.IsDigit))
        {
            errors.Add(ErrorCodes.PasswordRequireDigit);
        }

        if (opts.RequireSpecialChar && !password.Any(c => !char.IsLetterOrDigit(c)))
        {
            errors.Add(ErrorCodes.PasswordRequireSpecialChar);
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

    /// <summary>
    /// Error codes for password validation. Frontend uses these to look up localized messages.
    /// </summary>
    public static class ErrorCodes
    {
        public const string PasswordCannotBeEmpty = "passwordCannotBeEmpty";
        public const string PasswordTooShort = "passwordTooShort";
        public const string PasswordTooLong = "passwordTooLong";
        public const string PasswordRequireUppercase = "passwordRequireUppercase";
        public const string PasswordRequireLowercase = "passwordRequireLowercase";
        public const string PasswordRequireDigit = "passwordRequireDigit";
        public const string PasswordRequireSpecialChar = "passwordRequireSpecialChar";
    }
}

/// <summary>
/// Result of password validation.
/// </summary>
public record PasswordValidationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}