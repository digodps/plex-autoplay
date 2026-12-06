namespace PlexAutoplay.Tests.Integration;

using Dapper;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Infrastructure.Persistence;

/// <summary>
/// T30 — Integration test: bulk insert atomicity (rollback on partial failure).
/// Verifies that a partial failure in bulk insert triggers a full rollback — no rows persisted.
/// </summary>
public class BulkInsertAtomicityTests : IDisposable
{
    private readonly string _dbPath;

    public BulkInsertAtomicityTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"bulk_atomicity_test_{Guid.NewGuid():N}.db");
    }

    private static void InitializeDatabase(SqliteConnection conn)
    {
        conn.Open();

        conn.Execute("PRAGMA foreign_keys = ON");

        conn.Execute("""
            CREATE TABLE IF NOT EXISTS Library (
                RatingKey TEXT NOT NULL PRIMARY KEY,
                Title TEXT NOT NULL,
                Type TEXT NOT NULL,
                Agent TEXT NOT NULL,
                SyncedAt TEXT NOT NULL DEFAULT (datetime('now'))
            )
            """);

        conn.Execute("""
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
            """);

        conn.Execute("""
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
            """);

        conn.Execute("""
            CREATE TABLE IF NOT EXISTS Markers (
                RatingKey TEXT NOT NULL,
                Kind TEXT NOT NULL,
                StartMs INTEGER NOT NULL,
                EndMs INTEGER NOT NULL,
                Origin TEXT NOT NULL DEFAULT 'manual',
                PRIMARY KEY (RatingKey, Kind)
            )
            """);

        conn.Execute("""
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
            """);
    }

    private SqliteBulkInsertService CreateService()
    {
        using var initConn = new SqliteConnection($"Data Source={_dbPath}");
        InitializeDatabase(initConn);
        return new SqliteBulkInsertService($"Data Source={_dbPath}");
    }

    private SqliteConnection CreateAdminConnection()
    {
        var conn = new SqliteConnection($"Data Source={_dbPath}");
        conn.Open();
        conn.Execute("PRAGMA foreign_keys = ON");
        return conn;
    }

    public void Dispose()
    {
        if (File.Exists(_dbPath))
            File.Delete(_dbPath);
    }

    [Fact]
    public async Task BulkUpsertLibrariesAsync_100ValidPlus1Invalid_RollbackEntireBatch()
    {
        // Arrange: create a trigger that enforces a constraint
        var service = CreateService();

        using var admin = CreateAdminConnection();

        // Inject a trigger: any library with RatingKey containing "INVALID" causes failure
        admin.Execute("""
            CREATE TRIGGER lib_invalid_ratingkey_check
            BEFORE INSERT ON Library
            WHEN NEW.RatingKey LIKE '%INVALID%'
            BEGIN
                SELECT RAISE(ABORT, 'Invalid RatingKey');
            END;
            """);

        var libraries = new List<Library>();

        // 100 valid libraries
        for (int i = 0; i < 100; i++)
        {
            libraries.Add(new Library
            {
                RatingKey = $"atomic-lib-{i:D4}",
                Title = $"Library {i}",
                Type = i % 2 == 0 ? "show" : "movie",
                Agent = "tv.plex.agents.test"
            });
        }

        // 1 invalid library (triggers the constraint)
        libraries.Add(new Library
        {
            RatingKey = "INVALID-RATING-KEY",
            Title = "Should Fail",
            Type = "show",
            Agent = "agent"
        });

        // Act + Assert — exception should be thrown
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertLibrariesAsync(libraries));

        ex.Should().BeOfType<SqliteException>("bulk insert should throw on constraint violation");

        // Assert — zero libraries with prefix "atomic-lib-" should exist (full rollback)
        var countValid = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Library WHERE RatingKey LIKE 'atomic-lib-%'");
        countValid.Should().Be(0, "atomicity: no valid records should be persisted after rollback");

        var countInvalid = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Library WHERE RatingKey = 'INVALID-RATING-KEY'");
        countInvalid.Should().Be(0, "atomicity: the invalid record also not persisted");

        // Total count should be 0
        var totalCount = await admin.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");
        totalCount.Should().Be(0, "atomicity: entire batch rolled back — zero rows");
    }

    [Fact]
    public async Task BulkUpsertSeriesAsync_ViolatesConstraint_RollbacksAll()
    {
        // Arrange
        var service = CreateService();

        using var admin = CreateAdminConnection();

        // Inject a trigger: empty title is invalid
        admin.Execute("""
            CREATE TRIGGER series_empty_title_check
            BEFORE INSERT ON Series
            WHEN NEW.Title = ''
            BEGIN
                SELECT RAISE(ABORT, 'Title cannot be empty');
            END;
            """);

        // Insert reference library first
        await admin.ExecuteAsync("""
            INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('atomic-lib-ref', 'Ref Lib', 'show', 'agent')
            """);

        var series = new List<Series>();
        for (int i = 0; i < 50; i++)
        {
            series.Add(new Series
            {
                RatingKey = $"atomic-ser-{i:D4}",
                LibraryRatingKey = "atomic-lib-ref",
                Title = $"Series {i}",
                Summary = $"Summary {i}",
                Thumb = $"thumb-{i}.jpg",
                Genre = "Drama"
            });
        }

        // One invalid series (empty title)
        series.Add(new Series
        {
            RatingKey = "atomic-ser-BAD",
            LibraryRatingKey = "atomic-lib-ref",
            Title = "",
            Summary = "Bad summary",
            Thumb = "thumb.jpg",
            Genre = "Drama"
        });

        // Act + Assert
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertSeriesAsync(series));

        ex.Should().BeOfType<SqliteException>();

        var count = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Series WHERE RatingKey LIKE 'atomic-ser-%'");
        count.Should().Be(0, "full rollback on partial failure");
    }

    [Fact]
    public async Task BulkUpsertSeriesEpisodesAsync_DuplicatePrimaryKey_RollbacksAll()
    {
        // Arrange
        var service = CreateService();

        using var admin = CreateAdminConnection();

        // Insert reference data
        await admin.ExecuteAsync("""
            INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('ep-atomic-lib', 'Ref', 'show', 'agent')
            """);
        await admin.ExecuteAsync("""
            INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre)
            VALUES ('ep-atomic-ser', 'ep-atomic-lib', 'Ref', 's', 't', 'd')
            """);

        admin.Execute("""
            CREATE TRIGGER ep_unique_check
            BEFORE INSERT ON SeriesEpisode
            WHEN NEW.RatingKey = 'ep-atomic-DUP'
            BEGIN
                SELECT RAISE(ABORT, 'Duplicate not allowed in this batch');
            END;
            """);

        var episodes = new List<SeriesEpisode>();
        for (int i = 0; i < 30; i++)
        {
            episodes.Add(new SeriesEpisode
            {
                RatingKey = $"ep-atomic-{i:D4}",
                SeriesRatingKey = "ep-atomic-ser",
                SeasonNumber = 1,
                EpisodeNumber = i + 1,
                Title = $"Episode {i}",
                Summary = $"Summary {i}",
                Thumb = $"ep-thumb-{i}.jpg",
                DurationSeconds = 1800,
                Watched = false,
                WatchProgress = 0
            });
        }

        // One duplicate (triggers constraint)
        episodes.Add(new SeriesEpisode
        {
            RatingKey = "ep-atomic-DUP",
            SeriesRatingKey = "ep-atomic-ser",
            SeasonNumber = 1,
            EpisodeNumber = 99,
            Title = "Duplicate",
            Summary = "Bad",
            Thumb = "dup.jpg",
            DurationSeconds = 1800,
            Watched = false,
            WatchProgress = 0
        });

        // Act + Assert
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertSeriesEpisodesAsync(episodes));

        ex.Should().BeOfType<SqliteException>();

        var count = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM SeriesEpisode WHERE RatingKey LIKE 'ep-atomic-%'");
        count.Should().Be(0, "full rollback on partial failure");
    }

    [Fact]
    public async Task BulkInsertMarkersAsync_ConstraintViolation_RollbacksAll()
    {
        // Arrange
        var service = CreateService();

        using var admin = CreateAdminConnection();

        // Inject trigger: StartMs must be less than EndMs
        admin.Execute("""
            CREATE TRIGGER marker_start_before_end_check
            BEFORE INSERT ON Markers
            WHEN NEW.StartMs >= NEW.EndMs
            BEGIN
                SELECT RAISE(ABORT, 'StartMs must be < EndMs');
            END;
            """);

        var markers = new List<Marker>();
        for (int i = 0; i < 40; i++)
        {
            markers.Add(new Marker
            {
                RatingKey = $"m-atomic-{i:D4}",
                Kind = i % 2 == 0 ? "intro" : "credits",
                StartMs = i * 1000L,
                EndMs = i * 1000L + 5000L
            });
        }

        // One invalid marker (StartMs >= EndMs triggers constraint)
        markers.Add(new Marker
        {
            RatingKey = "m-atomic-BAD",
            Kind = "intro",
            StartMs = 100000L,
            EndMs = 50000L
        });

        // Act + Assert
        var ex = await Record.ExceptionAsync(() => service.BulkInsertMarkersAsync(markers));

        ex.Should().BeOfType<SqliteException>();

        var count = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Markers WHERE RatingKey LIKE 'm-atomic-%'");
        count.Should().Be(0, "full rollback on partial failure");
    }

    [Fact]
    public async Task BulkUpsertMoviesAsync_ViolatesConstraint_RollbacksAll()
    {
        // Arrange
        var service = CreateService();

        using var admin = CreateAdminConnection();

        await admin.ExecuteAsync("""
            INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('mv-atomic-lib', 'Ref', 'movie', 'agent')
            """);

        admin.Execute("""
            CREATE TRIGGER mv_negative_duration_check
            BEFORE INSERT ON Movie
            WHEN NEW.DurationSeconds < 0
            BEGIN
                SELECT RAISE(ABORT, 'Duration cannot be negative');
            END;
            """);

        var movies = new List<Movie>();
        for (int i = 0; i < 25; i++)
        {
            movies.Add(new Movie
            {
                RatingKey = $"mv-atomic-{i:D4}",
                LibraryRatingKey = "mv-atomic-lib",
                Title = $"Movie {i}",
                Summary = $"Summary {i}",
                Thumb = $"mv-thumb-{i}.jpg",
                DurationSeconds = 5400 + i * 10,
                Genre = i % 3 == 0 ? "Action" : i % 3 == 1 ? "Drama" : "Comedy"
            });
        }

        // One invalid movie (negative duration)
        movies.Add(new Movie
        {
            RatingKey = "mv-atomic-BAD",
            LibraryRatingKey = "mv-atomic-lib",
            Title = "Bad Duration",
            Summary = "Negative duration",
            Thumb = "bad.jpg",
            DurationSeconds = -1,
            Genre = "Drama"
        });

        // Act + Assert
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertMoviesAsync(movies));

        ex.Should().BeOfType<SqliteException>();

        var count = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Movie WHERE RatingKey LIKE 'mv-atomic-%'");
        count.Should().Be(0, "full rollback on partial failure");
    }

    [Fact]
    public async Task SuccessfulBatch_WithoutError_PersistsAll()
    {
        // Arrange: ensure no constraint triggers are present
        var service = CreateService();

        using var admin = CreateAdminConnection();

        // Pre-insert reference library
        await admin.ExecuteAsync("""
            INSERT INTO Library (RatingKey, Title, Type, Agent) VALUES ('good-atomic-lib', 'Good Lib', 'show', 'agent')
            """);

        var series = new List<Series>();
        for (int i = 0; i < 20; i++)
        {
            series.Add(new Series
            {
                RatingKey = $"good-ser-{i:D4}",
                LibraryRatingKey = "good-atomic-lib",
                Title = $"Good Series {i}",
                Summary = $"Summary {i}",
                Thumb = $"thumb-{i}.jpg",
                Genre = "Drama"
            });
        }

        // Act
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertSeriesAsync(series));

        // Assert — no exception, all persisted
        ex.Should().BeNull();

        var count = await admin.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Series WHERE RatingKey LIKE 'good-ser-%'");
        count.Should().Be(20, "all 20 valid series should be persisted");
    }
}
