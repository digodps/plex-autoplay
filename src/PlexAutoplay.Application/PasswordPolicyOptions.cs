namespace PlexAutoplay.Application;

/// <summary>
/// Configuration options for password policy.
/// </summary>
public sealed class PasswordPolicyOptions
{
    public const string SectionName = "PasswordPolicy";

    /// <summary>
    /// Minimum password length.
    /// </summary>
    public int MinLength { get; set; } = 8;

    /// <summary>
    /// Maximum password length.
    /// </summary>
    public int MaxLength { get; set; } = 128;

    /// <summary>
    /// Require uppercase letter.
    /// </summary>
    public bool RequireUppercase { get; set; } = true;

    /// <summary>
    /// Require lowercase letter.
    /// </summary>
    public bool RequireLowercase { get; set; } = true;

    /// <summary>
    /// Require digit.
    /// </summary>
    public bool RequireDigit { get; set; } = true;

    /// <summary>
    /// Require special character.
    /// </summary>
    public bool RequireSpecialChar { get; set; } = true;

    /// <summary>
    /// Maximum failed attempts before lockout.
    /// </summary>
    public int MaxFailedAttempts { get; set; } = 5;

    /// <summary>
    /// Lockout duration in minutes.
    /// </summary>
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>
    /// Number of previous passwords to remember (prevent reuse).
    /// </summary>
    public int HistoryCount { get; set; } = 5;

    /// <summary>
    /// Enable HaveIBeenPwned breach checking.
    /// </summary>
    public bool EnableBreachCheck { get; set; } = true;
}