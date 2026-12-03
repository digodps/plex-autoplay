namespace PlexAutoplay.Infrastructure.Persistence.Repositories;

using Dapper;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Application;
using System.Security.Cryptography;

/// <summary>Configurações operacionais persistidas no SQLite (tabela AppSetting).</summary>
public sealed class SqliteAppSettingsStore : IAppSettingsStore
{
    private readonly string _connectionString;

    public SqliteAppSettingsStore(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<AppSettingsSnapshot> GetAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        var rows = await connection.QueryAsync<(string Key, string Value)>(
            "SELECT Key, Value FROM AppSetting");

        var values = rows.ToDictionary(row => row.Key, row => row.Value);
        var defaults = AppSettingsSnapshot.Defaults;

        // MediaRoots: prioriza env var (permitindo reconfiguração sem editar DB)
        var envMediaRoots = Environment.GetEnvironmentVariable("MEDIA_ROOTS");
        IReadOnlyList<string> mediaRoots;
        if (!string.IsNullOrWhiteSpace(envMediaRoots))
        {
            mediaRoots = MediaRoots.ParseEnvironment(envMediaRoots);
        }
        else
        {
            mediaRoots = MediaRoots.Parse(Get(values, AppSettingKeys.MediaRoots, ""));
        }

        return new AppSettingsSnapshot(
            Get(values, AppSettingKeys.PlexUrl, ""),
            Get(values, AppSettingKeys.PlexToken, ""),
            mediaRoots,
            GetBool(values, AppSettingKeys.AutoPlayEnabled, defaults.AutoPlayEnabled),
            Get(values, AppSettingKeys.JwtSecret, defaults.JwtSecret));
    }

    private static bool GetBool(IReadOnlyDictionary<string, string> values, string key, bool fallback) =>
        values.TryGetValue(key, out var value) && bool.TryParse(value, out var parsed) ? parsed : fallback;

    public async Task SaveAsync(AppSettingsSnapshot settings)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var values = new Dictionary<string, string>
        {
            [AppSettingKeys.PlexUrl] = settings.PlexUrl,
            [AppSettingKeys.PlexToken] = settings.PlexToken,
            [AppSettingKeys.JwtSecret] = settings.JwtSecret,
            [AppSettingKeys.MediaRoots] = MediaRoots.Serialize(settings.MediaRoots),
            [AppSettingKeys.AutoPlayEnabled] = settings.AutoPlayEnabled.ToString().ToLowerInvariant()
        };

        foreach (var (key, value) in values)
        {
            await connection.ExecuteAsync(
                """
                INSERT INTO AppSetting (Key, Value) VALUES (@Key, @Value)
                ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value, UpdatedAt = datetime('now')
                """,
                new { Key = key, Value = value },
                transaction);
        }

        await transaction.CommitAsync();
    }

    private static string Get(IReadOnlyDictionary<string, string> values, string key, string fallback) =>
        values.TryGetValue(key, out var value) ? value : fallback;

    private static int GetInt(IReadOnlyDictionary<string, string> values, string key, int fallback) =>
        values.TryGetValue(key, out var value) && int.TryParse(value, out var parsed) ? parsed : fallback;
}

/// <summary>
/// Copia configurações do ambiente/padrões para o banco apenas no primeiro
/// start (tabela vazia).
/// </summary>
public static class AppSettingsSeeder
{
    public static async Task SeedAsync(string connectionString)
    {
        await using var connection = new SqliteConnection(connectionString);
        await connection.OpenAsync();

        var count = await connection.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM AppSetting");
        if (count == 0)
        {
            await using var transaction = await connection.BeginTransactionAsync();

            foreach (var key in AppSettingKeys.All)
            {
                var fallback = key switch
                {
                    AppSettingKeys.PlexUrl => "",
                    AppSettingKeys.PlexToken => "",
                    AppSettingKeys.JwtSecret => GenerateJwtSecret(),
                    AppSettingKeys.MediaRoots => "",
                    AppSettingKeys.AutoPlayEnabled => AppSettingDefaults.AutoPlayEnabled.ToString().ToLowerInvariant(),
                    _ => ""
                };

                var value = Environment.GetEnvironmentVariable(key) ?? fallback;
                await connection.ExecuteAsync(
                    "INSERT INTO AppSetting (Key, Value) VALUES (@Key, @Value)",
                    new { Key = key, Value = value },
                    transaction);
            }

            await transaction.CommitAsync();
            return;
        }

        // Garante JWT_SECRET existe e não está vazio (bancos antigos sem essa chave)
        await EnsureJwtSecretAsync(connection);
    }

    private static string GenerateJwtSecret()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[32];
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static async Task EnsureJwtSecretAsync(SqliteConnection connection)
    {
        var existing = await connection.QueryFirstOrDefaultAsync<string>(
            "SELECT Value FROM AppSetting WHERE Key = @Key",
            new { Key = AppSettingKeys.JwtSecret });

        if (!string.IsNullOrEmpty(existing))
        {
            Console.WriteLine($"[SEEDER] JWT_SECRET already exists (len={existing.Length}), skipping.");
            return;
        }

        Console.WriteLine("[SEEDER] JWT_SECRET missing or empty — generating new one.");
        var secret = GenerateJwtSecret();
        await connection.ExecuteAsync(
            """
            INSERT INTO AppSetting (Key, Value) VALUES (@Key, @Value)
            ON CONFLICT(Key) DO UPDATE SET Value = @Value, UpdatedAt = datetime('now')
            """,
            new { Key = AppSettingKeys.JwtSecret, Value = secret });
    }
}
