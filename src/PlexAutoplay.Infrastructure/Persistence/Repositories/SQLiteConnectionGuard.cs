namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Microsoft.Data.Sqlite;
using System.Data.Common;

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

    // ── Retry Utilities (shared across all SQLite repositories) ──

    /// <summary>
    /// Executes an async action with exponential backoff retry for SQLITE_BUSY/LOCKED errors.
    /// Max 3 attempts with delays of 10ms, 50ms, 200ms.
    /// </summary>
    public static async Task ExecuteWithRetry(Func<Task> action, int maxRetries = 3)
    {
        var delays = new[] { TimeSpan.FromMilliseconds(10), TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(200) };

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (SqliteException ex) when (
                (ex.SqliteErrorCode == 5 || ex.SqliteErrorCode == 6) &&
                attempt < maxRetries)
            {
                await Task.Delay(delays[attempt]);
            }
            catch (DbException ex) when (
                (ex.Message.Contains("BUSY") || ex.Message.Contains("LOCKED")) &&
                attempt < maxRetries)
            {
                await Task.Delay(delays[attempt]);
            }
        }

        // Retry exhausted — re-throw
        await action();
    }

    /// <summary>
    /// Executes an async function with exponential backoff retry for SQLITE_BUSY/LOCKED errors.
    /// Returns the result of the function on success.
    /// </summary>
    public static async Task<T> ExecuteWithRetry<T>(Func<Task<T>> action, int maxRetries = 5)
    {
        // Delays aumentados para evitar SQLITE_IOERR em volumes com contenção
        var delays = new[] {
            TimeSpan.FromMilliseconds(100),
            TimeSpan.FromMilliseconds(500),
            TimeSpan.FromMilliseconds(1000),
            TimeSpan.FromMilliseconds(2000),
            TimeSpan.FromMilliseconds(4000)
        };

        for (var attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                // Guard garante que apenas uma conexão SQLite esteja aberta por vez
                // (resolve "file is not a database" em volumes Docker)
                return await ExecuteWithGuard(action);
            }
            catch (SqliteException ex) when (
                ((ex.SqliteErrorCode == 5 || ex.SqliteErrorCode == 6 || ex.SqliteErrorCode == 10 || ex.SqliteErrorCode == 26) &&
                attempt < maxRetries))
            {
                await Task.Delay(delays[attempt]);
            }
            catch (DbException ex) when (
                (ex.Message.Contains("BUSY") || ex.Message.Contains("LOCKED") ||
                 ex.Message.Contains("I/O error") || ex.Message.Contains("not a database")) &&
                attempt < maxRetries)
            {
                await Task.Delay(delays[attempt]);
            }
        }

        // Retry exhausted — re-throw
        return await action();
    }
}
