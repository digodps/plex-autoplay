namespace PlexAutoplay.Tests;

using Dapper;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Infrastructure.Persistence;

public class SqliteBulkInsertServiceTests
{
    private static readonly string InMemoryDb = "Data Source=:memory:";

    /// <summary>
    /// Cria um banco SQLite em memória com o schema completo necessário para os testes.
    /// </summary>
    private static void InitializeDatabase(SqliteConnection conn)
    {
        conn.Open();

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

    /// <summary>
    /// Cria um serviço com um novo banco SQLite em memória.
    /// </summary>
    private static SqliteBulkInsertService CreateService()
    {
        // O serviço usa uma conexão separada por método (Data Source=:memory:),
        // então precisamos inicializar o schema em uma conexão compartilhada.
        using var initConn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(initConn);

        return new SqliteBulkInsertService(InMemoryDb);
    }

    #region T15b-1: BulkUpsertLibrariesAsync

    [Fact]
    public async Task BulkUpsertLibrariesAsync_WithMultipleLibraries_InsertsAllInOneTransaction()
    {
        // Arrange
        var service = CreateService();

        var libraries = new List<Library>
        {
            new() { RatingKey = "lib-1", Title = "TV Shows", Type = "show", Agent = "tv.plex.agents.tv" },
            new() { RatingKey = "lib-2", Title = "Movies", Type = "movie", Agent = "tv.plex.agents.movie" },
            new() { RatingKey = "lib-3", Title = "Music", Type = "artist", Agent = "com.plexapp.agents.thetvdb" },
        };

        // Act
        await service.BulkUpsertLibrariesAsync(libraries);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");
        count.Should().Be(3);

        var titles = (await conn.QueryAsync<string>(
            "SELECT Title FROM Library ORDER BY RatingKey")).ToList();
        titles.Should().Equal("Movies", "Music", "TV Shows");
    }

    [Fact]
    public async Task BulkUpsertLibrariesAsync_WithDuplicateKeys_UpdatesExistingRecords()
    {
        // Arrange
        var service = CreateService();

        var libraries1 = new List<Library>
        {
            new() { RatingKey = "lib-upsert-1", Title = "Original Title", Type = "show", Agent = "agent-1" },
        };
        await service.BulkUpsertLibrariesAsync(libraries1);

        var libraries2 = new List<Library>
        {
            new() { RatingKey = "lib-upsert-1", Title = "Updated Title", Type = "movie", Agent = "agent-2" },
        };

        // Act
        await service.BulkUpsertLibrariesAsync(libraries2);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var row = await conn.QuerySingleAsync<dynamic>(
            "SELECT Title, Type, Agent FROM Library WHERE RatingKey = 'lib-upsert-1'");

        row.Title.Should().Be("Updated Title");
        row.Type.Should().Be("movie");
        row.Agent.Should().Be("agent-2");
    }

    [Fact]
    public async Task BulkUpsertLibrariesAsync_With100Libraries_InsertsAllSuccessfully()
    {
        // Arrange
        var service = CreateService();

        var libraries = Enumerable.Range(0, 100)
            .Select(i => new Library
            {
                RatingKey = $"bulk-lib-{i:D4}",
                Title = $"Library {i}",
                Type = i % 2 == 0 ? "show" : "movie",
                Agent = "tv.plex.agents.test"
            })
            .ToList();

        // Act
        await service.BulkUpsertLibrariesAsync(libraries);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");
        count.Should().Be(100);
    }

    #endregion

    #region T15b-2: BulkUpsertSeriesAsync

    [Fact]
    public async Task BulkUpsertSeriesAsync_WithMultipleSeries_InsertsAllInOneTransaction()
    {
        // Arrange
        var service = CreateService();

        // Primeiro insere as bibliotecas referenciadas
        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "lib-series-1", Title = "TV", Type = "show", Agent = "agent" },
            new() { RatingKey = "lib-series-2", Title = "Movies", Type = "movie", Agent = "agent" },
        });

        var series = new List<Series>
        {
            new() { RatingKey = "ser-1", LibraryRatingKey = "lib-series-1", Title = "Breaking Bad", Summary = "Chemist turns to cooking", Thumb = "thumb1.jpg", Genre = "Drama" },
            new() { RatingKey = "ser-2", LibraryRatingKey = "lib-series-1", Title = "Better Call Saul", Summary = "Lawyer becomes criminal", Thumb = "thumb2.jpg", Genre = "Crime" },
            new() { RatingKey = "ser-3", LibraryRatingKey = "lib-series-2", Title = "The Office", Summary = "Mockumentary sitcom", Thumb = "thumb3.jpg", Genre = "Comedy" },
        };

        // Act
        await service.BulkUpsertSeriesAsync(series);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series");
        count.Should().Be(3);

        var titles = (await conn.QueryAsync<string>(
            "SELECT Title FROM Series ORDER BY RatingKey")).ToList();
        titles.Should().Equal("Better Call Saul", "Breaking Bad", "The Office");
    }

    [Fact]
    public async Task BulkUpsertSeriesAsync_WithDuplicateKeys_UpdatesExistingRecords()
    {
        // Arrange
        var service = CreateService();

        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "lib-us-1", Title = "TV", Type = "show", Agent = "agent" },
        });

        var series1 = new List<Series>
        {
            new() { RatingKey = "ser-us-1", LibraryRatingKey = "lib-us-1", Title = "Original", Summary = "Original summary", Thumb = "t1.jpg", Genre = "Drama" },
        };
        await service.BulkUpsertSeriesAsync(series1);

        var series2 = new List<Series>
        {
            new() { RatingKey = "ser-us-1", LibraryRatingKey = "lib-us-1", Title = "Updated", Summary = "Updated summary", Thumb = "t2.jpg", Genre = "Comedy" },
        };

        // Act
        await service.BulkUpsertSeriesAsync(series2);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var row = await conn.QuerySingleAsync<dynamic>(
            "SELECT Title, Summary, Thumb, Genre FROM Series WHERE RatingKey = 'ser-us-1'");

        row.Title.Should().Be("Updated");
        row.Summary.Should().Be("Updated summary");
        row.Thumb.Should().Be("t2.jpg");
        row.Genre.Should().Be("Comedy");
    }

    [Fact]
    public async Task BulkUpsertSeriesAsync_With200Series_InsertsAllSuccessfully()
    {
        // Arrange
        var service = CreateService();

        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "lib-bulk-ser", Title = "TV", Type = "show", Agent = "agent" },
        });

        var series = Enumerable.Range(0, 200)
            .Select(i => new Series
            {
                RatingKey = $"bulk-ser-{i:D4}",
                LibraryRatingKey = "lib-bulk-ser",
                Title = $"Series {i}",
                Summary = $"Summary for series {i}",
                Thumb = $"thumb-{i}.jpg",
                Genre = i % 3 == 0 ? "Drama" : i % 3 == 1 ? "Comedy" : "Action"
            })
            .ToList();

        // Act
        await service.BulkUpsertSeriesAsync(series);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series");
        count.Should().Be(200);
    }

    #endregion

    #region T15b-3: BulkInsertMarkersAsync

    [Fact]
    public async Task BulkInsertMarkersAsync_WithMultipleMarkers_InsertsAllInOneTransaction()
    {
        // Arrange
        var service = CreateService();

        var markers = new List<Marker>
        {
            new() { RatingKey = "m-1", Kind = "intro", StartMs = 10000, EndMs = 45000 },
            new() { RatingKey = "m-2", Kind = "credits", StartMs = 3400000, EndMs = 3500000 },
            new() { RatingKey = "m-3", Kind = "intro", StartMs = 5000, EndMs = 30000 },
        };

        // Act
        await service.BulkInsertMarkersAsync(markers);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers");
        count.Should().Be(3);

        var kinds = (await conn.QueryAsync<string>(
            "SELECT Kind FROM Markers WHERE RatingKey = 'm-1'")).ToList();
        kinds.First().Should().Be("intro");
    }

    [Fact]
    public async Task BulkInsertMarkersAsync_DuplicateRatingKey_SkipsWithInsertOrIgnore()
    {
        // Arrange
        var service = CreateService();

        var markers1 = new List<Marker>
        {
            new() { RatingKey = "m-dup", Kind = "intro", StartMs = 10000, EndMs = 45000 },
        };
        await service.BulkInsertMarkersAsync(markers1);

        var markers2 = new List<Marker>
        {
            new() { RatingKey = "m-dup", Kind = "credits", StartMs = 100000, EndMs = 200000 },
        };

        // Act — tenta inserir um marcador com o mesmo RatingKey
        await service.BulkInsertMarkersAsync(markers2);

        // Assert — apenas o primeiro marcador deve existir (INSERT OR IGNORE)
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Markers WHERE RatingKey = 'm-dup'");
        count.Should().Be(1);

        var kind = await conn.QuerySingleAsync<string>(
            "SELECT Kind FROM Markers WHERE RatingKey = 'm-dup'");
        kind.Should().Be("intro"); // Primeiro inserido, não substituído
    }

    [Fact]
    public async Task BulkInsertMarkersAsync_With50Markers_InsertsAllSuccessfully()
    {
        // Arrange
        var service = CreateService();

        var markers = Enumerable.Range(0, 50)
            .Select(i => new Marker
            {
                RatingKey = $"bulk-m-{i:D4}",
                Kind = i % 2 == 0 ? "intro" : "credits",
                StartMs = i * 1000L,
                EndMs = i * 1000L + 5000L
            })
            .ToList();

        // Act
        await service.BulkInsertMarkersAsync(markers);

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers");
        count.Should().Be(50);
    }

    #endregion

    #region T15b-4: BulkDeleteByLibraryKeysAsync — Cascade Delete

    [Fact]
    public async Task BulkDeleteByLibraryKeysAsync_DeletesCascadeLibrariesSeriesEpisodesMarkers()
    {
        // Arrange
        var service = CreateService();

        // Insere 2 bibliotecas: uma será deletada, outra mantida
        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "del-lib-1", Title = "To Delete", Type = "show", Agent = "agent" },
            new() { RatingKey = "keep-lib-1", Title = "To Keep", Type = "show", Agent = "agent" },
        });

        // Insere séries em ambas
        await service.BulkUpsertSeriesAsync(new List<Series>
        {
            new() { RatingKey = "del-ser-1", LibraryRatingKey = "del-lib-1", Title = "Delete Series 1", Summary = "s", Thumb = "t", Genre = "d" },
            new() { RatingKey = "del-ser-2", LibraryRatingKey = "del-lib-1", Title = "Delete Series 2", Summary = "s", Thumb = "t", Genre = "d" },
            new() { RatingKey = "keep-ser-1", LibraryRatingKey = "keep-lib-1", Title = "Keep Series", Summary = "s", Thumb = "t", Genre = "d" },
        });

        // Insere episódios
        await service.BulkUpsertSeriesEpisodesAsync(new List<SeriesEpisode>
        {
            new() { RatingKey = "del-ep-1", SeriesRatingKey = "del-ser-1", SeasonNumber = 1, EpisodeNumber = 1, Title = "E1", Summary = "s", Thumb = "t", DurationSeconds = 3600, Watched = false, WatchProgress = 0 },
            new() { RatingKey = "del-ep-2", SeriesRatingKey = "del-ser-1", SeasonNumber = 1, EpisodeNumber = 2, Title = "E2", Summary = "s", Thumb = "t", DurationSeconds = 3600, Watched = true, WatchProgress = 100 },
            new() { RatingKey = "keep-ep-1", SeriesRatingKey = "keep-ser-1", SeasonNumber = 1, EpisodeNumber = 1, Title = "KE1", Summary = "s", Thumb = "t", DurationSeconds = 3600, Watched = false, WatchProgress = 0 },
        });

        // Insere marcadores de episódios
        await service.BulkInsertMarkersAsync(new List<Marker>
        {
            new() { RatingKey = "del-ep-1", Kind = "intro", StartMs = 1000, EndMs = 5000 },
            new() { RatingKey = "del-ep-2", Kind = "credits", StartMs = 340000, EndMs = 360000 },
            new() { RatingKey = "keep-ep-1", Kind = "intro", StartMs = 2000, EndMs = 6000 },
        });

        // Act
        await service.BulkDeleteByLibraryKeysAsync(new List<string> { "del-lib-1" });

        // Assert — bibliotecas
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var libCount = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");
        libCount.Should().Be(1);

        var libTitle = await conn.QuerySingleAsync<string>("SELECT Title FROM Library");
        libTitle.Should().Be("To Keep");

        // Assert — séries
        var seriesCount = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series");
        seriesCount.Should().Be(1);

        var seriesTitle = await conn.QuerySingleAsync<string>("SELECT Title FROM Series");
        seriesTitle.Should().Be("Keep Series");

        // Assert — episódios
        var epCount = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM SeriesEpisode");
        epCount.Should().Be(1);

        var epTitle = await conn.QuerySingleAsync<string>("SELECT Title FROM SeriesEpisode");
        epTitle.Should().Be("KE1");

        // Assert — marcadores
        var markerCount = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers");
        markerCount.Should().Be(1);

        var markerKind = await conn.QuerySingleAsync<string>("SELECT Kind FROM Markers");
        markerKind.Should().Be("intro");
    }

    [Fact]
    public async Task BulkDeleteByLibraryKeysAsync_DeletesMultipleLibrariesAtOnce()
    {
        // Arrange
        var service = CreateService();

        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "del-lib-a", Title = "Delete A", Type = "show", Agent = "agent" },
            new() { RatingKey = "del-lib-b", Title = "Delete B", Type = "movie", Agent = "agent" },
            new() { RatingKey = "keep-lib-x", Title = "Keep X", Type = "show", Agent = "agent" },
        });

        // Act
        await service.BulkDeleteByLibraryKeysAsync(new List<string> { "del-lib-a", "del-lib-b" });

        // Assert
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library");
        count.Should().Be(1);

        var title = await conn.QuerySingleAsync<string>("SELECT Title FROM Library");
        title.Should().Be("Keep X");
    }

    #endregion

    #region T15b-5: Rollback on Error (Atomicity)

    [Fact]
    public async Task BulkUpsertLibrariesAsync_ViolatesConstraint_RollsBackEntireBatch()
    {
        // Arrange: injeta um trigger BEFORE INSERT que falha quando Type contém "BAD"
        using var adminConn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(adminConn);

        adminConn.Execute("""
            CREATE TRIGGER lib_check_bad_type
            BEFORE INSERT ON Library
            WHEN NEW.Type LIKE '%BAD%'
            BEGIN
                SELECT RAISE(ABORT, 'Invalid type');
            END;
            """);

        var service = new SqliteBulkInsertService(InMemoryDb);

        var libraries = new List<Library>
        {
            new() { RatingKey = "trigger-lib-1", Title = "Valid 1", Type = "show", Agent = "agent" },
            new() { RatingKey = "trigger-lib-2", Title = "Valid 2", Type = "show", Agent = "agent" },
            new() { RatingKey = "trigger-lib-3", Title = "Bad Type", Type = "BAD_TYPE", Agent = "agent" },
        };

        // Act + Assert — a exceção deve ser lançada
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertLibrariesAsync(libraries));

        ex.Should().BeOfType<SqliteException>("porque o trigger RAISE(ABORT) deve lançar SqliteException");

        // Verificar que NENHUMA biblioteca com prefixo "trigger-lib-" foi persistida (rollback total)
        var countAfter = await adminConn.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Library WHERE RatingKey LIKE 'trigger-lib-%'");
        countAfter.Should().Be(0, "o rollback deve desfazer todos os inserts do batch");
    }

    [Fact]
    public async Task BulkUpsertSeriesAsync_DuringBulkError_NoSeriesPersisted()
    {
        // Arrange: injeta um trigger que falha para títulos que contenham "BAD"
        using var adminConn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(adminConn);

        // Adicionar biblioteca referenciada
        await adminConn.ExecuteAsync("""
            INSERT INTO Library (RatingKey, Title, Type, Agent)
            VALUES ('trigger-lib-ser', 'Test Lib', 'show', 'agent')
            """);

        adminConn.Execute("""
            CREATE TRIGGER ser_check_bad_title
            BEFORE INSERT INTO Series
            WHEN NEW.Title LIKE '%BAD%'
            BEGIN
                SELECT RAISE(ABORT, 'Invalid title');
            END;
            """);

        var service = new SqliteBulkInsertService(InMemoryDb);

        var series = new List<Series>
        {
            new() { RatingKey = "ser-trigger-1", LibraryRatingKey = "trigger-lib-ser", Title = "Good Series 1", Summary = "s", Thumb = "t", Genre = "d" },
            new() { RatingKey = "ser-trigger-2", LibraryRatingKey = "trigger-lib-ser", Title = "Good Series 2", Summary = "s", Thumb = "t", Genre = "d" },
            new() { RatingKey = "ser-trigger-3", LibraryRatingKey = "trigger-lib-ser", Title = "BAD_TITLE", Summary = "s", Thumb = "t", Genre = "d" },
        };

        // Act + Assert
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertSeriesAsync(series));

        ex.Should().BeOfType<SqliteException>();

        // Verificar que nenhuma série foi persistida
        var count = await adminConn.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Series WHERE RatingKey LIKE 'ser-trigger-%'");
        count.Should().Be(0, "o rollback deve desfazer todos os inserts do batch");
    }

    #endregion

    #region T15b-6: Empty Collection Edge Cases

    [Fact]
    public async Task BulkUpsertLibrariesAsync_EmptyCollection_DoesNotThrow()
    {
        // Arrange
        var service = CreateService();
        var emptyList = new List<Library>();

        // Act — não deve lançar exceção
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertLibrariesAsync(emptyList));

        // Assert
        ex.Should().BeNull();
    }

    [Fact]
    public async Task BulkUpsertSeriesAsync_EmptyCollection_DoesNotThrow()
    {
        // Arrange
        var service = CreateService();
        var emptyList = new List<Series>();

        // Act
        var ex = await Record.ExceptionAsync(() => service.BulkUpsertSeriesAsync(emptyList));

        // Assert
        ex.Should().BeNull();
    }

    [Fact]
    public async Task BulkInsertMarkersAsync_EmptyCollection_DoesNotThrow()
    {
        // Arrange
        var service = CreateService();
        var emptyList = new List<Marker>();

        // Act
        var ex = await Record.ExceptionAsync(() => service.BulkInsertMarkersAsync(emptyList));

        // Assert
        ex.Should().BeNull();
    }

    [Fact]
    public async Task BulkDeleteByLibraryKeysAsync_EmptyCollection_DoesNotThrow()
    {
        // Arrange
        var service = CreateService();
        var emptyKeys = new List<string>();

        // Act
        var ex = await Record.ExceptionAsync(() => service.BulkDeleteByLibraryKeysAsync(emptyKeys));

        // Assert
        ex.Should().BeNull();
    }

    [Fact]
    public async Task BulkUpsertLibrariesAsync_EmptyCollection_LeavesTableUnchanged()
    {
        // Arrange
        var service = CreateService();

        // Insere uma biblioteca válida
        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "keep-lib-empty", Title = "Keep Me", Type = "show", Agent = "agent" },
        });

        // Act
        await service.BulkUpsertLibrariesAsync(new List<Library>());

        // Assert — a biblioteca anterior ainda existe
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Library WHERE RatingKey = 'keep-lib-empty'");
        count.Should().Be(1);
    }

    [Fact]
    public async Task BulkDeleteByLibraryKeysAsync_NonExistentKeys_DoesNotDeleteExisting()
    {
        // Arrange
        var service = CreateService();

        // Insere bibliotecas
        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "keep-lib-notexist", Title = "Still Here", Type = "show", Agent = "agent" },
        });

        // Tenta deletar chaves que não existem
        await service.BulkDeleteByLibraryKeysAsync(new List<string> { "nonexistent-key-1", "nonexistent-key-2" });

        // Assert — a biblioteca existente ainda está lá
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        var count = await conn.QuerySingleAsync<int>(
            "SELECT COUNT(*) FROM Library WHERE RatingKey = 'keep-lib-notexist'");
        count.Should().Be(1);

        var title = await conn.QuerySingleAsync<string>(
            "SELECT Title FROM Library WHERE RatingKey = 'keep-lib-notexist'");
        title.Should().Be("Still Here");
    }

    #endregion

    #region Cross-Entity: Full Workflow

    [Fact]
    public async Task FullWorkflow_UpsertLibrariesSeriesEpisodesMarkers_DeleteCascade_AllConsistent()
    {
        // Arrange: simula um workflow completo de sincronização
        var service = CreateService();

        // Phase 1: Upsert libraries
        await service.BulkUpsertLibrariesAsync(new List<Library>
        {
            new() { RatingKey = "wf-lib-1", Title = "Work Flow TV", Type = "show", Agent = "agent" },
        });

        // Phase 2: Upsert series
        await service.BulkUpsertSeriesAsync(new List<Series>
        {
            new() { RatingKey = "wf-ser-1", LibraryRatingKey = "wf-lib-1", Title = "WF Series", Summary = "A test series", Thumb = "thumb.jpg", Genre = "Drama" },
        });

        // Phase 3: Upsert episodes
        await service.BulkUpsertSeriesEpisodesAsync(new List<SeriesEpisode>
        {
            new() { RatingKey = "wf-ep-1", SeriesRatingKey = "wf-ser-1", SeasonNumber = 1, EpisodeNumber = 1, Title = "Pilot", Summary = "The beginning", Thumb = "ep-thumb.jpg", DurationSeconds = 2700, Watched = false, WatchProgress = 0 },
            new() { RatingKey = "wf-ep-2", SeriesRatingKey = "wf-ser-1", SeasonNumber = 1, EpisodeNumber = 2, Title = "The Next", Summary = "Continues", Thumb = "ep2-thumb.jpg", DurationSeconds = 2700, Watched = true, WatchProgress = 100 },
        });

        // Phase 4: Insert markers
        await service.BulkInsertMarkersAsync(new List<Marker>
        {
            new() { RatingKey = "wf-ep-1", Kind = "intro", StartMs = 5000, EndMs = 30000 },
            new() { RatingKey = "wf-ep-2", Kind = "credits", StartMs = 265000, EndMs = 275000 },
        });

        // Act: delete the library (should cascade)
        await service.BulkDeleteByLibraryKeysAsync(new List<string> { "wf-lib-1" });

        // Assert: all related data is gone
        using var conn = new SqliteConnection(InMemoryDb);
        InitializeDatabase(conn);

        (await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Library WHERE RatingKey = 'wf-lib-1'"))
            .Should().Be(0);
        (await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Series WHERE LibraryRatingKey = 'wf-lib-1'"))
            .Should().Be(0);
        (await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM SeriesEpisode WHERE SeriesRatingKey = 'wf-ser-1'"))
            .Should().Be(0);
        (await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM Markers WHERE RatingKey IN ('wf-ep-1', 'wf-ep-2')"))
            .Should().Be(0);
    }

    #endregion
}
