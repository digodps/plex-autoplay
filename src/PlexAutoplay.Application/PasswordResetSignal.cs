namespace PlexAutoplay.Application;

/// <summary>
/// Sinal de redefinição de senha de uso único, controlado pela variável de ambiente
/// <see cref="PasswordResetSignal.EnvVarName"/>.
/// Quando o app inicia com a variável definida, ele entra em modo de setup:
/// <c>/api/auth/setup/status</c> reporta <c>setupRequired</c> e
/// <c>/api/auth/setup/password</c> permite sobrescrever a credencial existente.
/// Ao concluir o reset, o sinal é consumido (uso único) e a variável é removida
/// do ambiente do processo; para redefinir novamente, a variável deve ser re-adicionada.
/// </summary>
public interface IPasswordResetSignal
{
    /// <summary>
    /// True quando há um reset de uso único pendente (variável presente e ainda não consumida).
    /// </summary>
    bool Pending { get; }

    /// <summary>
    /// Consome o reset de uso único (idempotente) e remove a variável do ambiente do processo.
    /// </summary>
    void Consume();
}

public sealed class PasswordResetSignal : IPasswordResetSignal
{
    /// <summary>Nome da variável de ambiente que habilita o reset de uso único.</summary>
    public const string EnvVarName = "PASSWORD_RESET";

    private int _pending;

    public PasswordResetSignal()
        : this(Environment.GetEnvironmentVariable(EnvVarName))
    {
    }

    public PasswordResetSignal(string? envValue)
    {
        _pending = IsResetRequested(envValue) ? 1 : 0;
    }

    public bool Pending => Volatile.Read(ref _pending) == 1;

    public void Consume()
    {
        if (Interlocked.Exchange(ref _pending, 0) == 1)
        {
            // Uso único: remove a variável do ambiente do processo atual.
            Environment.SetEnvironmentVariable(EnvVarName, null);
        }
    }

    internal static bool IsResetRequested(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && !value.Equals("false", StringComparison.OrdinalIgnoreCase)
        && value != "0";
}
