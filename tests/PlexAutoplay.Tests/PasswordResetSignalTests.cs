using PlexAutoplay.Application;
using Xunit;

using FluentAssertions;

namespace PlexAutoplay.Tests;

public class PasswordResetSignalTests
{
    [Theory]
    [InlineData("true")]
    [InlineData("1")]
    [InlineData("yes")]
    public void Constructor_with_value_set_marks_pending(string value)
    {
        var signal = new PasswordResetSignal(value);

        signal.Pending.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0")]
    [InlineData("false")]
    [InlineData("FALSE")]
    public void Constructor_without_valid_value_is_not_pending(string? value)
    {
        var signal = new PasswordResetSignal(value);

        signal.Pending.Should().BeFalse();
    }

    [Fact]
    public void Consume_clears_pending_state()
    {
        var signal = new PasswordResetSignal("true");

        signal.Consume();

        signal.Pending.Should().BeFalse();
    }

    [Fact]
    public void Consume_is_idempotent()
    {
        var signal = new PasswordResetSignal("true");

        signal.Consume();
        signal.Consume();

        signal.Pending.Should().BeFalse();
    }

    [Fact]
    public void Consume_removes_environment_variable_from_process()
    {
        var original = Environment.GetEnvironmentVariable(PasswordResetSignal.EnvVarName);
        Environment.SetEnvironmentVariable(PasswordResetSignal.EnvVarName, "true");
        try
        {
            var signal = new PasswordResetSignal();

            signal.Pending.Should().BeTrue();
            signal.Consume();

            Environment.GetEnvironmentVariable(PasswordResetSignal.EnvVarName).Should().BeNull();
        }
        finally
        {
            Environment.SetEnvironmentVariable(PasswordResetSignal.EnvVarName, original);
        }
    }
}
