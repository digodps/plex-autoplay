using Dapper;
using Microsoft.Data.Sqlite;

namespace PlexAutoplay.Infrastructure.Persistence;

/// <summary>
/// Inicializa o schema SQLite de forma assíncrona, aplicando migrações
/// versionadas cobrindo os repositórios (Library, Series, Markers,
/// UserThemePreferences, AuthCredential, AppSetting, ScanJob, ScanJobLog).
/// Chamado no composition root (Program.cs) antes do app.Run(), em vez de
/// cada repositório criar suas tabelas no construtor.
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>Connection string padrão (mesma fonte usada pelos repositórios).</summary>
    public static string DefaultConnectionString =>
        Environment.GetEnvironmentVariable("SQLITE_CONNECTION_STRING") ?? "Data Source=/data/app.db";

    /// <summary>
    /// Migrações ordenadas. IgnoreError=true para migrações não-idempotentes
    /// (ex.: ALTER TABLE ADD COLUMN que falha se a coluna já existir).
    /// </summary>
    private static readonly (int Version, string Sql, bool IgnoreError)[] Migrations =
    [
        (1, """
            CREATE TABLE IF NOT EXISTS Library (
                RatingKey TEXT NOT NULL PRIMARY KEY,
                Title TEXT NOT NULL,
                Type TEXT NOT NULL,
                Agent TEXT NOT NULL,
                SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        (2, """
            CREATE TABLE IF NOT EXISTS Series (
                RatingKey TEXT NOT NULL PRIMARY KEY,
                LibraryRatingKey TEXT NOT NULL,
                Title TEXT NOT NULL,
                Summary TEXT NOT NULL,
                Thumb TEXT NOT NULL,
                Genre TEXT NOT NULL DEFAULT '',
                SyncedAt TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE
            )
            """, false),
        (3, """
            CREATE TABLE IF NOT EXISTS Markers (
                RatingKey TEXT NOT NULL,
                Kind TEXT NOT NULL,
                StartMs INTEGER NOT NULL,
                EndMs INTEGER NOT NULL,
                Origin TEXT NOT NULL DEFAULT 'manual',
                PRIMARY KEY (RatingKey, Kind)
            )
            """, false),
        (4, """
            CREATE TABLE IF NOT EXISTS UserThemePreferences (
                UserId TEXT NOT NULL PRIMARY KEY,
                AccentColor TEXT NOT NULL,
                Mode TEXT NOT NULL
            )
            """, false),
        (5, "ALTER TABLE Markers ADD COLUMN Origin TEXT NOT NULL DEFAULT 'manual'", true),
        (6, """
            CREATE TABLE IF NOT EXISTS AuthCredential (
                UserId TEXT NOT NULL PRIMARY KEY,
                PasswordHash TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        (7, """
            CREATE TABLE IF NOT EXISTS AppSetting (
                Key TEXT NOT NULL PRIMARY KEY,
                Value TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        (8, """
            CREATE TABLE IF NOT EXISTS ScanJob (
                JobId TEXT NOT NULL PRIMARY KEY,
                Status TEXT NOT NULL,
                Trigger TEXT NOT NULL DEFAULT 'scheduled',
                Processed INTEGER NOT NULL DEFAULT 0,
                Skipped INTEGER NOT NULL DEFAULT 0,
                Errors INTEGER NOT NULL DEFAULT 0,
                ErrorMessage TEXT,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                UpdatedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        (9, """
            CREATE TABLE IF NOT EXISTS ScanJobLog (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                JobId TEXT NOT NULL,
                Timestamp TEXT NOT NULL DEFAULT (datetime('now')),
                Level TEXT NOT NULL COLLATE NOCASE,
                Message TEXT NOT NULL COLLATE NOCASE,
                Suggestion TEXT,
                FOREIGN KEY (JobId) REFERENCES ScanJob(JobId) ON DELETE CASCADE
            )
            """, false),
        (10, "CREATE INDEX IF NOT EXISTS IX_ScanJobLog_Timestamp ON ScanJobLog(Timestamp)", true),
        (11, "CREATE INDEX IF NOT EXISTS IX_ScanJobLog_JobId ON ScanJobLog(JobId)", true),
        (12, "CREATE INDEX IF NOT EXISTS IX_ScanJobLog_Level ON ScanJobLog(Level)", true),
        (13, """ 
        CREATE TABLE IF NOT EXISTS SkipHistory (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Timestamp TEXT NOT NULL,
            MachineIdentifier TEXT NOT NULL,
            Product TEXT NOT NULL,
            Platform TEXT NOT NULL,
            RatingKey INTEGER NOT NULL,
            MarkerKind TEXT NOT NULL,
            SkippedFromMs INTEGER NOT NULL,
            SkippedToMs INTEGER NOT NULL
        )
        """, false),
        (14, "CREATE INDEX IF NOT EXISTS IX_SkipHistory_Timestamp ON SkipHistory(Timestamp)", true),
        (15, "ALTER TABLE Series ADD COLUMN Genre TEXT NOT NULL DEFAULT ''", true),
        (16, """
            CREATE TABLE IF NOT EXISTS SeriesEpisode (
                RatingKey TEXT NOT NULL PRIMARY KEY,
                SeriesRatingKey TEXT NOT NULL,
                SeasonNumber INTEGER NOT NULL,
                EpisodeNumber INTEGER NOT NULL,
                Title TEXT NOT NULL,
                Summary TEXT NOT NULL,
                Thumb TEXT NOT NULL,
                DurationSeconds INTEGER NOT NULL DEFAULT 0,
                Watched INTEGER NOT NULL DEFAULT 0,
                WatchProgress INTEGER NOT NULL DEFAULT 0,
                AddedAt TEXT NOT NULL DEFAULT (datetime('now')),
                UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (SeriesRatingKey) REFERENCES Series(RatingKey) ON DELETE CASCADE
            )
            """, false),
        (17, "CREATE INDEX IF NOT EXISTS IX_SeriesEpisode_SeriesRatingKey ON SeriesEpisode(SeriesRatingKey)", true),
        (18, "ALTER TABLE UserThemePreferences DROP COLUMN AccentColor", true),
        (19, """
            CREATE TABLE IF NOT EXISTS Movie (
                RatingKey TEXT NOT NULL PRIMARY KEY,
                LibraryRatingKey TEXT NOT NULL,
                Title TEXT NOT NULL,
                Summary TEXT NOT NULL,
                Thumb TEXT NOT NULL,
                DurationSeconds INTEGER NOT NULL DEFAULT 0,
                Genre TEXT NOT NULL DEFAULT '',
                AddedAt TEXT NOT NULL DEFAULT (datetime('now')),
                UpdatedAt TEXT NOT NULL DEFAULT (datetime('now')),
                FOREIGN KEY (LibraryRatingKey) REFERENCES Library(RatingKey) ON DELETE CASCADE
            )
            """, false),
        (20, "CREATE INDEX IF NOT EXISTS IX_Movie_LibraryRatingKey ON Movie(LibraryRatingKey)", true),
        (21, "ALTER TABLE ScanJob ADD COLUMN Trigger TEXT NOT NULL DEFAULT 'scheduled'", true),
        (22, "ALTER TABLE ScanJob ADD COLUMN CurrentStep TEXT", true),
        (23, "ALTER TABLE ScanJob ADD COLUMN CurrentLibraryKey TEXT", true),
        (24, "ALTER TABLE ScanJob ADD COLUMN CurrentLibraryTitle TEXT", true),
        (25, "ALTER TABLE ScanJob ADD COLUMN CurrentSeriesKey TEXT", true),
        (26, "ALTER TABLE ScanJob ADD COLUMN CurrentSeriesTitle TEXT", true),
        (27, "ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeKey TEXT", true),
        (28, "ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeTitle TEXT", true),
        (29, "ALTER TABLE ScanJob ADD COLUMN CurrentSeasonNumber INTEGER", true),
        (30, "ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeNumber INTEGER", true),
        (31, "ALTER TABLE ScanJob ADD COLUMN StepStartedAt TEXT", true),
        (32, "ALTER TABLE ScanJob ADD COLUMN CurrentMarkerStatus TEXT", true),
        (33, "ALTER TABLE ScanJob ADD COLUMN CurrentMarkerDetails TEXT", true),
        (34, "ALTER TABLE ScanJob ADD COLUMN CurrentMarkerError TEXT", true),
        (35, """
            CREATE TABLE IF NOT EXISTS Markers_new (
                RatingKey TEXT NOT NULL,
                Kind TEXT NOT NULL,
                StartMs INTEGER NOT NULL,
                EndMs INTEGER NOT NULL,
                Origin TEXT NOT NULL,
                PRIMARY KEY (RatingKey, Kind),
                FOREIGN KEY (RatingKey) REFERENCES SeriesEpisode(RatingKey) ON DELETE CASCADE
            )
            """, true),
        (36, "INSERT INTO Markers_new SELECT * FROM Markers", true),
        (37, "DROP TABLE Markers", true),
        (38, "ALTER TABLE Markers_new RENAME TO Markers", true),
        (39, """
            CREATE TABLE IF NOT EXISTS RefreshToken (
                TokenHash TEXT NOT NULL PRIMARY KEY,
                UserId TEXT NOT NULL,
                ExpiresAt TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                RevokedAt TEXT,
                ReplacedByTokenHash TEXT,
                FamilyId TEXT NOT NULL
            )
            """, false),
        (40, "CREATE INDEX IF NOT EXISTS IX_RefreshToken_UserId ON RefreshToken(UserId)", true),
        (41, "CREATE INDEX IF NOT EXISTS IX_RefreshToken_ExpiresAt ON RefreshToken(ExpiresAt)", true),
        (42, "CREATE INDEX IF NOT EXISTS IX_RefreshToken_FamilyId ON RefreshToken(FamilyId)", true),
        (43, """
            CREATE TABLE IF NOT EXISTS PasswordHistory (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId TEXT NOT NULL,
                PasswordHash TEXT NOT NULL,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        (44, "CREATE INDEX IF NOT EXISTS IX_PasswordHistory_UserId ON PasswordHistory(UserId)", true),
        (45, """
            CREATE TABLE IF NOT EXISTS SyncTraceEntry (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                JobId TEXT NOT NULL,
                EventType TEXT NOT NULL,
                Title TEXT,
                Subtitle TEXT,
                Status TEXT,
                LibraryKey TEXT,
                LibraryTitle TEXT,
                SeriesKey TEXT,
                SeriesTitle TEXT,
                EpisodeKey TEXT,
                SeasonNumber TEXT,
                EpisodeNumber TEXT,
                MarkerDetails TEXT,
                Timestamp TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        (46, "CREATE INDEX IF NOT EXISTS IX_SyncTraceEntry_JobId_Timestamp ON SyncTraceEntry(JobId, Timestamp DESC)", true),
        (47, "ALTER TABLE Markers ADD COLUMN SyncedAt TEXT DEFAULT (datetime('now'))", true),
        (48, "ALTER TABLE Movie ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))", true),
        (49, "ALTER TABLE SeriesEpisode ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))", true),
        (50, """
            CREATE TABLE IF NOT EXISTS MarkerFileCache (
                FilePath TEXT NOT NULL PRIMARY KEY,
                LastSize INTEGER NOT NULL,
                LastHash TEXT NOT NULL,
                LastMtimeTicks INTEGER NOT NULL,
                LastDetected TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        // 51: Remove FK constraint de Markers → SeriesEpisode.
        // SQLite verifica FKs de forma IMEDIATA, o que causa falhas quando o episode
        // é upsertado e o marker é inserido na mesma transação.
        // A integridade é mantida pela aplicação (episode sempre antes do marker).
        (51, """
            CREATE TABLE IF NOT EXISTS Markers_new (
                RatingKey TEXT NOT NULL,
                Kind TEXT NOT NULL,
                StartMs INTEGER NOT NULL,
                EndMs INTEGER NOT NULL,
                Origin TEXT NOT NULL,
                SyncedAt TEXT DEFAULT (datetime('now')),
                PRIMARY KEY (RatingKey, Kind)
            )
            """, true),
        (52, "INSERT OR REPLACE INTO Markers_new SELECT * FROM Markers", true),
        (53, "DROP TABLE IF EXISTS Markers", true),
        (54, "ALTER TABLE Markers_new RENAME TO Markers", true),
        // 55: Adiciona coluna Source ao Markers para rastrear origem técnica da detecção.
        (55, "ALTER TABLE Markers ADD COLUMN Source INTEGER NOT NULL DEFAULT 0", true),
        // 56: Tabela de fingerprints Chromaprint para cache por episódio.
        (56, """
            CREATE TABLE IF NOT EXISTS ChromaprintFingerprints (
                RatingKey TEXT NOT NULL PRIMARY KEY,
                FileHash TEXT NOT NULL,
                FingerprintData BLOB NOT NULL,
                CreatedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """, false),
        // 57: Adiciona coluna ScanMode ao ScanJob para rastrear modo de força de scan.
        (57, "ALTER TABLE ScanJob ADD COLUMN ScanMode TEXT", true),
        // 58: Adiciona colunas faltantes de trace ao ScanJob.
        (58, """
            ALTER TABLE ScanJob ADD COLUMN CurrentLibraryKey TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentLibraryTitle TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentSeriesKey TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentSeriesTitle TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeKey TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeTitle TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentSeasonNumber INTEGER;
            ALTER TABLE ScanJob ADD COLUMN CurrentEpisodeNumber INTEGER;
            ALTER TABLE ScanJob ADD COLUMN StepStartedAt TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentMarkerStatus TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentMarkerDetails TEXT;
            ALTER TABLE ScanJob ADD COLUMN CurrentMarkerError TEXT;
            """, true),
    ];

    public static async Task InitializeAsync(string connectionString)
    {
        // Garante que o diretório do banco existe (evita SQLite Error 14 em Docker/ZimaOS)
        // Extract file path from connection string (format: "Data Source=/path/to/db")
        var dataSourcePrefix = "Data Source=";
        var filePath = connectionString.StartsWith(dataSourcePrefix, StringComparison.OrdinalIgnoreCase)
            ? connectionString[dataSourcePrefix.Length..]
            : connectionString;
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        await using var conn = new SqliteConnection(connectionString);
        await conn.OpenAsync();
        await conn.ExecuteAsync("PRAGMA journal_mode=WAL");
        await conn.ExecuteAsync("PRAGMA busy_timeout=5000");
        await conn.ExecuteAsync("PRAGMA foreign_keys=ON");
        await conn.ExecuteAsync(
            "CREATE TABLE IF NOT EXISTS _Migrations (Version INTEGER NOT NULL PRIMARY KEY, AppliedAt TEXT NOT NULL DEFAULT (datetime('now')))");

        var applied = (await conn.QueryAsync<int>("SELECT Version FROM _Migrations")).ToHashSet();

        foreach (var (version, sql, ignoreError) in Migrations)
        {
            if (applied.Contains(version))
                continue;

            try
            {
                await conn.ExecuteAsync(sql);
            }
            catch when (ignoreError)
            {
                // Migração não-idempotente já aplicada (ex.: coluna já existe).
            }

            await conn.ExecuteAsync(
                "INSERT INTO _Migrations (Version) VALUES (@Version)",
                new { Version = version });
        }
    }
}