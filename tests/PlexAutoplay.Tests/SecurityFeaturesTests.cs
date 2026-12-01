using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Infrastructure.Auth;
using PlexAutoplay.Infrastructure.Security;
using Xunit;

namespace PlexAutoplay.Tests;

public class RefreshTokenServiceTests
{
    private readonly Mock<IRefreshTokenRepository> _repo = new();
    private readonly Mock<ILogger<RefreshTokenService>> _logger = new();
    private readonly RefreshTokenService _service;

    public RefreshTokenServiceTests()
    {
        _service = new RefreshTokenService(_repo.Object, _logger.Object);
    }

    [Fact]
    public async Task GenerateRefreshTokenAsync_ReturnsValidToken()
    {
        var token = await _service.GenerateRefreshTokenAsync("admin");

        token.Should().NotBeNullOrEmpty();
        token.Length.Should().BeGreaterThan(30); // Base64 of 32 bytes = ~44 chars
    }

    [Fact]
    public async Task RotateAsync_ValidToken_ReturnsNewToken()
    {
        var refreshTokenEntity = new RefreshToken
        {
            TokenHash = "valid_hash",
            UserId = "admin",
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow,
            FamilyId = Guid.NewGuid().ToString()
        };

        _repo.Setup(r => r.GetByHashAsync("valid_hash")).ReturnsAsync(refreshTokenEntity);
        _repo.Setup(r => r.RevokeAsync("valid_hash", It.IsAny<string>())).Returns(Task.CompletedTask);
        _repo.Setup(r => r.CreateAsync(It.IsAny<RefreshToken>())).Returns(Task.CompletedTask);

        var newToken = await _service.RotateAsync("valid_hash");

        newToken.Should().NotBeNullOrEmpty();
        _repo.Verify(r => r.RevokeAsync("valid_hash", It.IsAny<string>()), Times.Once);
        _repo.Verify(r => r.CreateAsync(It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task RotateAsync_InvalidToken_ReturnsNull()
    {
        var hash = "invalid_hash";
        _repo.Setup(r => r.GetByHashAsync(hash)).ReturnsAsync((RefreshToken?)null);

        var result = await _service.RotateAsync(hash);

        result.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_RevokedToken_ReturnsNull()
    {
        var refreshTokenEntity = new RefreshToken
        {
            TokenHash = "revoked_hash",
            UserId = "admin",
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow,
            RevokedAt = DateTime.UtcNow,
            FamilyId = Guid.NewGuid().ToString()
        };

        _repo.Setup(r => r.GetByHashAsync("revoked_hash")).ReturnsAsync(refreshTokenEntity);

        var result = await _service.RotateAsync("revoked_hash");

        result.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_ExpiredToken_ReturnsNull()
    {
        var refreshTokenEntity = new RefreshToken
        {
            TokenHash = "expired_hash",
            UserId = "admin",
            ExpiresAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-31),
            FamilyId = Guid.NewGuid().ToString()
        };

        _repo.Setup(r => r.GetByHashAsync("expired_hash")).ReturnsAsync(refreshTokenEntity);

        var result = await _service.RotateAsync("expired_hash");

        result.Should().BeNull();
    }

    [Fact]
    public async Task DetectTheftAsync_ReusedToken_RevokesFamily()
    {
        var familyId = Guid.NewGuid().ToString();
        var oldHash = "old_hash";
        var newHash = "new_hash";

        var revokedToken = new RefreshToken
        {
            TokenHash = oldHash,
            UserId = "admin",
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow,
            RevokedAt = DateTime.UtcNow,
            ReplacedByTokenHash = newHash,
            FamilyId = familyId
        };

        _repo.Setup(r => r.GetByHashAsync(oldHash)).ReturnsAsync(revokedToken);
        _repo.Setup(r => r.RevokeFamilyAsync(familyId)).Returns(Task.CompletedTask);

        var result = await _service.DetectTheftAsync(oldHash);

        result.Should().BeTrue();
        _repo.Verify(r => r.RevokeFamilyAsync(familyId), Times.Once);
    }

    [Fact]
    public async Task DetectTheftAsync_ValidToken_ReturnsFalse()
    {
        var refreshTokenEntity = new RefreshToken
        {
            TokenHash = "valid_hash",
            UserId = "admin",
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow,
            FamilyId = Guid.NewGuid().ToString()
        };

        _repo.Setup(r => r.GetByHashAsync("valid_hash")).ReturnsAsync(refreshTokenEntity);

        var result = await _service.DetectTheftAsync("valid_hash");

        result.Should().BeFalse();
        _repo.Verify(r => r.RevokeFamilyAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task RevokeAllForUserAsync_CallsRepository()
    {
        _repo.Setup(r => r.RevokeAllForUserAsync("admin")).Returns(Task.CompletedTask);

        await _service.RevokeAllForUserAsync("admin");

        _repo.Verify(r => r.RevokeAllForUserAsync("admin"), Times.Once);
    }
}

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("Short1!", false)]
    [InlineData("ValidPassword123!", true)]
    [InlineData("validpassword123!", false)]
    [InlineData("VALIDPASSWORD123!", false)]
    [InlineData("ValidPassword!", false)]
    [InlineData("ValidPassword123", false)]
    public void Validate_VariousInputs_ReturnsExpected(string password, bool expected)
    {
        var result = PasswordPolicy.Validate(password);
        result.IsValid.Should().Be(expected);
    }

    [Fact]
    public void Validate_TooLong_ReturnsFalse()
    {
        var longPassword = "A".PadRight(129, 'a') + "1!";
        var result = PasswordPolicy.Validate(longPassword);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_TooShort_ReturnsFalse()
    {
        // 7 chars is too short (min 8)
        var shortPassword = "Aaaaaa1";
        var result = PasswordPolicy.Validate(shortPassword);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Exactly7Chars_ReturnsFalse()
    {
        var password = "Aaaaaa1"; // 7 chars
        var result = PasswordPolicy.Validate(password);
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_Exactly8Chars_ReturnsTrue()
    {
        var password = "Aaaaaa1!"; // 8 chars with all requirements
        var result = PasswordPolicy.Validate(password);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_Exactly128Chars_ReturnsTrue()
    {
        // 128 chars with valid pattern: 125 'a' + "A1!"
        var password = "A".PadRight(125, 'a') + "A1!";
        password.Length.Should().Be(128);
        var result = PasswordPolicy.Validate(password);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_ValidPassword_ReturnsSuccessWithNoErrors()
    {
        var result = PasswordPolicy.Validate("ValidPass123!");

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_InvalidPassword_ReturnsErrors()
    {
        var result = PasswordPolicy.Validate("weak");

        result.IsValid.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public void IsValid_LegacyMethod_OnlyChecksLength()
    {
        PasswordPolicy.IsValid("short").Should().BeFalse();
        PasswordPolicy.IsValid("validlength").Should().BeTrue();
        PasswordPolicy.IsValid("A".PadRight(129, 'a')).Should().BeFalse();
    }
}

public class InMemoryFailedLoginTrackerTests
{
    private readonly InMemoryFailedLoginTracker _tracker;

    public InMemoryFailedLoginTrackerTests()
    {
        var logger = Mock.Of<ILogger<InMemoryFailedLoginTracker>>();
        _tracker = new InMemoryFailedLoginTracker(logger);
    }

    [Fact]
    public void RecordFailure_FirstFailure_IsNotLocked()
    {
        _tracker.RecordFailure("user1", "192.168.1.1");

        _tracker.IsLocked("user1", "192.168.1.1").Should().BeFalse();
    }

    [Fact]
    public void RecordFailure_FiveFailures_IsLocked()
    {
        for (int i = 0; i < 5; i++)
        {
            _tracker.RecordFailure("user1", "192.168.1.1");
        }

        _tracker.IsLocked("user1", "192.168.1.1").Should().BeTrue();
    }

    [Fact]
    public void RecordFailure_SuccessThenFailure_ResetsCounter()
    {
        for (int i = 0; i < 5; i++)
        {
            _tracker.RecordFailure("user1", "192.168.1.1");
        }
        _tracker.IsLocked("user1", "192.168.1.1").Should().BeTrue();

        _tracker.Reset("user1", "192.168.1.1");
        _tracker.IsLocked("user1", "192.168.1.1").Should().BeFalse();

        _tracker.RecordFailure("user1", "192.168.1.1");
        _tracker.IsLocked("user1", "192.168.1.1").Should().BeFalse();
    }

    [Fact]
    public void IsLocked_DifferentIP_NotLocked()
    {
        for (int i = 0; i < 5; i++)
        {
            _tracker.RecordFailure("user1", "192.168.1.1");
        }

        _tracker.IsLocked("user1", "192.168.1.2").Should().BeFalse();
    }

    [Fact]
    public void IsLocked_DifferentUser_NotLocked()
    {
        for (int i = 0; i < 5; i++)
        {
            _tracker.RecordFailure("user1", "192.168.1.1");
        }

        _tracker.IsLocked("user2", "192.168.1.1").Should().BeFalse();
    }

    [Fact]
    public void Reset_RemovesEntry()
    {
        _tracker.RecordFailure("user1", "192.168.1.1");
        _tracker.Reset("user1", "192.168.1.1");

        _tracker.IsLocked("user1", "192.168.1.1").Should().BeFalse();
    }

    [Fact]
    public void GetFailedAttemptCount_ReturnsCorrectCount()
    {
        _tracker.RecordFailure("user1", "192.168.1.1");
        _tracker.RecordFailure("user1", "192.168.1.1");

        _tracker.GetFailedAttemptCount("user1", "192.168.1.1").Should().Be(2);
    }
}

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_ReturnsNonEmptyString()
    {
        var hash = _hasher.Hash("test_password_123");

        hash.Should().NotBeNullOrEmpty();
        hash.Should().StartWith("pbkdf2-sha256$");
        hash.Should().Contain("$"); // Format: pbkdf2-sha256$iterations$salt$hash
    }

    [Fact]
    public void Hash_SamePassword_DifferentHashes()
    {
        var hash1 = _hasher.Hash("test_password_123");
        var hash2 = _hasher.Hash("test_password_123");

        hash1.Should().NotBe(hash2); // Different salts
    }

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("test_password_123");

        _hasher.Verify("test_password_123", hash).Should().BeTrue();
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("test_password_123");

        _hasher.Verify("wrong_password", hash).Should().BeFalse();
    }

    [Fact]
    public void Verify_InvalidHashFormat_ReturnsFalse()
    {
        _hasher.Verify("password", "invalid_hash").Should().BeFalse();
    }

    [Fact]
    public void Verify_EmptyHash_ReturnsFalse()
    {
        _hasher.Verify("password", "").Should().BeFalse();
    }

    [Fact]
    public void Verify_NullHash_ReturnsFalse()
    {
        _hasher.Verify("password", null!).Should().BeFalse();
    }
}

public class RefreshTokenOptionsTests
{
    [Fact]
    public void DefaultValues_AreSet()
    {
        var options = new RefreshTokenOptions();

        options.ExpiryDays.Should().Be(30);
        options.AccessTokenExpiryMinutes.Should().Be(15);
    }
}

public class PlexUrlValidatorOptionsTests
{
    [Fact]
    public void DefaultValues_AreSet()
    {
        var options = new PlexUrlValidatorOptions();

        options.AllowedHosts.Should().NotBeNull();
        options.AllowedHosts.Should().BeEmpty();
        options.AllowPrivateNetworks.Should().BeTrue();
    }
}

public class PlexUrlValidatorTests
{
    private static PlexUrlValidator CreateValidator(PlexUrlValidatorOptions options) =>
        new(Options.Create(options), Microsoft.Extensions.Logging.Abstractions.NullLogger<PlexUrlValidator>.Instance);

    [Fact]
    public async Task PrivateIp_AllowedByDefault_SelfHostedLan()
    {
        var validator = CreateValidator(new PlexUrlValidatorOptions());

        var result = await validator.ValidateAsync("http://192.168.18.3:32400");

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task PrivateIp_BlockedWhenAllowPrivateNetworksIsFalse()
    {
        var validator = CreateValidator(new PlexUrlValidatorOptions { AllowPrivateNetworks = false });

        var result = await validator.ValidateAsync("http://192.168.18.3:32400");

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("private/internal IP");
    }

    [Fact]
    public async Task PublicIp_AlwaysAllowed()
    {
        var validator = CreateValidator(new PlexUrlValidatorOptions { AllowPrivateNetworks = false });

        var result = await validator.ValidateAsync("http://93.184.216.34:32400");

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task EmptyAllowlist_AllowsAnyHost()
    {
        var validator = CreateValidator(new PlexUrlValidatorOptions());

        var result = await validator.ValidateAsync("http://93.184.216.34:32400");

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Allowlist_RestrictsHosts()
    {
        var validator = CreateValidator(new PlexUrlValidatorOptions
        {
            AllowedHosts = new List<string> { "*.plex.direct" }
        });

        var result = await validator.ValidateAsync("http://192.168.18.3:32400");

        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("allowed hosts");
    }

    [Fact]
    public async Task AllowlistWildcardStar_AllowsAnyHost()
    {
        var validator = CreateValidator(new PlexUrlValidatorOptions
        {
            AllowedHosts = new List<string> { "*" }
        });

        var result = await validator.ValidateAsync("http://192.168.18.3:32400");

        result.IsValid.Should().BeTrue();
    }
}

public class RateLimitOptionsTests
{
    [Fact]
    public void DefaultValues_AreSet()
    {
        var options = new RateLimitOptions();

        options.Policies.Should().NotBeNull();
        options.DefaultPolicy.Should().NotBeNull();
        options.DefaultPolicy.PermitLimit.Should().Be(100);
        options.DefaultPolicy.Window.Should().Be(TimeSpan.FromMinutes(1));
    }
}

public class PasswordPolicyOptionsTests
{
    [Fact]
    public void DefaultValues_AreSet()
    {
        var options = new PasswordPolicyOptions();

        options.MinLength.Should().Be(8);
        options.MaxLength.Should().Be(128);
        options.RequireUppercase.Should().BeTrue();
        options.RequireLowercase.Should().BeTrue();
        options.RequireDigit.Should().BeTrue();
        options.RequireSpecialChar.Should().BeTrue();
        options.MaxFailedAttempts.Should().Be(5);
        options.LockoutMinutes.Should().Be(15);
        options.HistoryCount.Should().Be(5);
        options.EnableBreachCheck.Should().BeTrue();
    }
}