namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Microsoft.Data.Sqlite;

/// <summary>
/// Garante que apenas uma conexão SQLite esteja ativa por vez,
/// resolvendo o erro "file is not a database" causado por múltiplas
/// conexões simultâneas em volumes Docker bind-mounted.
/// </summary>
public static class SQLiteConnectionGuard
{
    private static readonly SemaphoreSlim _guard = new(1, 1);

    /// <summary>
    /// Executa uma ação assíncrona serializada com o banco de dados.
    /// Todas as chamadas são seriadas — espera se houver outra conexão ativa.
    /// </summary>
    public static async Task<T> ExecuteWithGuard<T>(Func<Task<T>> action)
    {
        await _guard.WaitAsync();
        try
        {
            return await action();
        }
        finally
        {
            _guard.Release();
        }
    }

    /// <summary>
    /// Versão sem valor de retorno.
    /// </summary>
    public static async Task ExecuteWithGuard(Func<Task> action)
    {
        await _guard.WaitAsync();
        try
        {
            await action();
        }
        finally
        {
            _guard.Release();
        }
    }
}
