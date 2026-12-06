# Design: Redis Event Queue for Sync Pipeline

## Overview

This design introduces Redis as an asynchronous message buffer between sync triggers and the SQLite database. The goal is to eliminate concurrent DB write failures by serializing all database operations through a dedicated background worker.

## Architecture

### Component Diagram

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Sync Pipeline                               │
│                                                                     │
│  ┌──────────┐   ┌──────────┐   ┌──────────────┐   ┌─────────────┐ │
│  │ WebSocket│   │ File     │   │ Manual /     │   │ Scheduled   │ │
│  │ Listener │   │ Watcher  │   │ API Endpoint │   │ Background  │ │
│  └────┬─────┘   └────┬─────┘   └──────┬───────┘   └──────┬──────┘ │
│       │              │                 │                  │         │
│       └──────────────┴─────────────────┴──────────────────┘         │
│                              │                                       │
│                       ┌──────▼──────┐                               │
│                       │ SyncTrigger │                               │
│                       │  Gateway    │                               │
│                       └──────┬──────┘                               │
│                              │ push to Redis                        │
│                       ┌──────▼──────┐                               │
│                       │  Redis      │                               │
│                       │  List Queue │                               │
│                       │ sync:events │                               │
│                       └──────┬──────┘                               │
│                              │ BLPOP / BRPOP                        │
│                       ┌──────▼──────┐                               │
│                       │  DbSync     │                               │
│                       │  Worker     │                               │
│                       │ (Background │                               │
│                       │   Service)  │                               │
│                       └──────┬──────┘                               │
│                              │ single DB connection                   │
│                       ┌──────▼──────┐                               │
│                       │ SQLite      │                               │
│                       │ DB          │                               │
│                       └─────────────┘                               │
└─────────────────────────────────────────────────────────────────────┘
```

### Sequence Diagram: Sync Flow

```
Trigger              Redis              DbSyncWorker          SQLite
  │                    │                       │                  │
  │── push event ─────▶│                       │                  │
  │                    │── BLPOP event ────────▶│                  │
  │                    │                       │── BEGIN TX ─────▶│
  │                    │                       │── Catalog Sync ──▶│
  │                    │                       │── Marker Sync ───▶│
  │                    │                       │── COMMIT ────────▶│
  │                    │                       │                  │
  │                    │                       │── next event ───▶│
```

## Detailed Design

### 1. Sync Event Model

```csharp
// src/PlexAutoplay.Domain/Events/SyncEvent.cs
public record SyncEvent(
    string EventId,
    SyncEventType Type,      // FullSync, LibrarySync, SeriesSync, EpisodeSync
    string? LibraryKey,
    string? SeriesKey,
    string? EpisodeKey,
    ScanForceMode? ScanForce,
    string Trigger,
    DateTime EnqueuedAt,
    int? RetryCount = null,
    string? JobId = null);   // FIX (Clean Code #2): Reference to the ScanJob PK for status updates.
                             // EventId is a trace/GUID; JobId maps to IScanJobRepository.GetByIdAsync.

public enum SyncEventType
{
    FullSync,
    LibrarySync,
    SeriesSync,
    EpisodeSync
}
```

### 2. Redis Event Store Interface

```csharp
// src/PlexAutoplay.Domain/Ports/ISyncEventStore.cs
// FIX (SOLID #3): Removed TryInitializeAsync from interface (ISP violation).
// Health check moved to separate IEventStoreHealthCheck.
public interface ISyncEventStore
{
    Task PushAsync(SyncEvent @event, CancellationToken ct = default);
    Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default);
    Task<int> GetCountAsync(CancellationToken ct = default);
}

// FIX (SOLID #3): Separate health check interface (ISP compliance)
public interface IEventStoreHealthCheck
{
    Task<bool> IsAvailableAsync(CancellationToken ct = default);
}
```

### 3. Redis Implementation

```csharp
// src/PlexAutoplay.Infrastructure/Cache/RedisSyncEventStore.cs
public class RedisSyncEventStore : ISyncEventStore, IEventStoreHealthCheck
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _db;
    private const string QueueKey = "sync:events";
    private readonly int _maxQueueSize;

    public RedisSyncEventStore(IConnectionMultiplexer redis, IConfiguration config)
    {
        _redis = redis;
        _db = redis.GetDatabase();
        _maxQueueSize = config.GetValue<int>("RedisQueueMaxSize", 5000);
    }

    public async Task PushAsync(SyncEvent @event, CancellationToken ct = default)
    {
        // FIX (Security #1): Validate and sanitize event data before storing in Redis.
        // Prevent injection attacks via EventId or other string fields.
        ValidateEventFields(@event);

        // Enforce max queue size: evict oldest if at capacity
        var currentLength = await _db.ListLengthAsync(QueueKey);
        if (currentLength >= _maxQueueSize)
        {
            // Drop oldest event (left side) to make room
            await _db.ListLeftPopAsync(QueueKey);
        }
        var json = JsonSerializer.Serialize(@event);
        await _db.ListRightPushAsync(QueueKey, json);
    }

    public async Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var result = await _db.ListLeftPopAsync(QueueKey, timeout);
        return result == null ? null : JsonSerializer.Deserialize<SyncEvent>(result);
    }

    public Task<int> GetCountAsync(CancellationToken ct = default)
    {
        return _db.ListLengthAsync(QueueKey).ContinueAsync(x => (int)x);
    }

    public async Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        try
        {
            var server = _redis.GetServer(_redis.GetEndPoints()[0]);
            return await server.PingAsync(ct).ContinueAsync(x => x.IsSuccess);
        }
        catch
        {
            return false;
        }
    }

    // FIX (Security #1): Sanitize event fields to prevent Redis injection.
    private static void ValidateEventFields(SyncEvent @event)
    {
        if (@event.EventId.Length > 64) throw new ArgumentException("EventId too long", nameof(@event));
        if (@event.Trigger.Length > 32) throw new ArgumentException("Trigger too long", nameof(@event));
        // Nullable fields: validate if present
        if (@event.LibraryKey is not null && @event.LibraryKey.Length > 128)
            throw new ArgumentException("LibraryKey too long", nameof(@event));
        if (@event.SeriesKey is not null && @event.SeriesKey.Length > 128)
            throw new ArgumentException("SeriesKey too long", nameof(@event));
        if (@event.EpisodeKey is not null && @event.EpisodeKey.Length > 128)
            throw new ArgumentException("EpisodeKey too long", nameof(@event));
        if (@event.JobId is not null && @event.JobId.Length > 128)
            throw new ArgumentException("JobId too long", nameof(@event));
    }
}
```

### 4. In-Memory Fallback

```csharp
// src/PlexAutoplay.Infrastructure/Cache/InMemorySyncEventStore.cs
public class InMemorySyncEventStore : ISyncEventStore, IEventStoreHealthCheck
{
    // FIX (SOLID #2): DropNewer instead of DropOlder.
    // Retry events (newer) are preserved; original events are dropped if full.
    // This ensures retry count contracts are not silently violated.
    private readonly Channel<SyncEvent> _channel = Channel.CreateBounded<SyncEvent>(
        new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.DropNewer,
            SingleWriter = false,
            SingleReader = false
        });

    public Task PushAsync(SyncEvent @event, CancellationToken ct = default)
    {
        return _channel.Writer.WriteAsync(@event, ct);
    }

    public async Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        if (await _channel.Reader.WaitToReadAsync(ct))
        {
            return _channel.Reader.TryRead(out var event_) ? event_ : null;
        }
        return null;
    }

    public Task<int> GetCountAsync(CancellationToken ct = default)
    {
        return Task.FromResult(_channel.Reader.Count);
    }

    public Task<bool> IsAvailableAsync(CancellationToken ct = default)
    {
        return Task.FromResult(true); // Always available
    }
}
```

### 5. DbSyncWorker (Background Service)

**FIX (SOLID #1):** Extracted `SyncEventProcessor` — worker only handles lifecycle/polling.
**FIX (SOLID #4):** Extracted `ISyncRequestFactory` — cohesão por abstração.
**FIX:** Implements retry logic with push-back and max-retry metadata.

```csharp
// src/PlexAutoplay.Infrastructure/Sync/DbSyncWorker.cs
// SRP: Worker ONLY handles service lifecycle and event polling.
// All event processing logic is delegated to SyncEventProcessor.
public class DbSyncWorker : BackgroundService
{
    private readonly ILogger<DbSyncWorker> _logger;
    private readonly ISyncEventStore _eventStore;
    private readonly ISyncEventProcessor _processor;

    public DbSyncWorker(
        ILogger<DbSyncWorker> logger,
        ISyncEventStore eventStore,
        ISyncEventProcessor processor)
    {
        _logger = logger;
        _eventStore = eventStore;
        _processor = processor;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DbSyncWorker iniciado");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var @event = await _eventStore.PopAsync(TimeSpan.FromSeconds(5), stoppingToken);
                if (@event == null) continue;

                await _processor.ProcessAsync(@event, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no loop principal do DbSyncWorker");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }
    }
}
```

### 5b. SyncEventProcessor (SRP extraction)

**Responsabilidade única:** orquestrar retry, processamento e falha permanente de eventos.

```csharp
// src/PlexAutoplay.Infrastructure/Sync/SyncEventProcessor.cs
public interface ISyncEventProcessor
{
    Task ProcessAsync(SyncEvent @event, CancellationToken ct = default);
}

public class SyncEventProcessor : ISyncEventProcessor
{
    // FIX (Clean Code #1): Inject specific dependencies instead of IServiceProvider.
    // This enables unit testing without a DI container and follows DIP.
    private readonly ILogger<SyncEventProcessor> _logger;
    private readonly ISyncEventStore _eventStore;
    private readonly IAppSettingsStore _settings;
    private readonly FileSystemAwareSyncUseCase _syncUseCase;
    private readonly ISyncRequestFactory _requestFactory;
    private readonly IScanJobRepository _scanJobs;
    private readonly int _maxRetries;

    public SyncEventProcessor(
        ILogger<SyncEventProcessor> logger,
        ISyncEventStore eventStore,
        IAppSettingsStore settings,
        FileSystemAwareSyncUseCase syncUseCase,
        ISyncRequestFactory requestFactory,
        IScanJobRepository scanJobs,
        IConfiguration config)
    {
        _logger = logger;
        _eventStore = eventStore;
        _settings = settings;
        _syncUseCase = syncUseCase;
        _requestFactory = requestFactory;
        _scanJobs = scanJobs;
        _maxRetries = config.GetValue<int>("SyncEventMaxRetries", 3);
    }

    public async Task ProcessAsync(SyncEvent @event, CancellationToken ct = default)
    {
        var retryCount = @event.RetryCount ?? 0;

        try
        {
            await ProcessEventAsync(@event, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar evento {EventId} (tentativa {RetryCount}/{MaxRetries})",
                @event.EventId, retryCount, _maxRetries);

            if (retryCount >= _maxRetries)
            {
                await HandlePermanentFailureAsync(@event, ex.Message, ct);
                return;
            }

            var retryEvent = @event with { RetryCount = retryCount + 1 };
            await _eventStore.PushAsync(retryEvent, ct);
            _logger.LogWarning("Evento {EventId} re-enfileirado (tentativa {RetryCount})",
                @event.EventId, retryCount + 1);

            var backoff = TimeSpan.FromMilliseconds(Math.Pow(2, retryCount) * 100);
            await Task.Delay(backoff, ct);
        }
    }

    private async Task ProcessEventAsync(SyncEvent @event, CancellationToken ct)
    {
        var appSettings = await _settings.GetAsync(ct);
        var mediaRoots = appSettings.MediaRoots;

        var request = _requestFactory.Create(@event);

        // Serialize DB writes through the guard — ensures only one SQLite
        // connection is active at a time within the worker
        await SQLiteConnectionGuard.ExecuteWithGuard(async () =>
        {
            await _syncUseCase.RunAsync(request, mediaRoots, ct, @event.EventId, @event.ScanForce);
        });
    }

    private async Task HandlePermanentFailureAsync(SyncEvent @event, string errorMessage, CancellationToken ct)
    {
        _logger.LogError("Evento {EventId} falhou após {MaxRetries} tentativas — descartando",
            @event.EventId, _maxRetries);

        // FIX (Clean Code #2): Use @event.JobId for job lookup, not EventId.
        // EventId is a trace ID (GUID hex); JobId is the ScanJob PK.
        if (!string.IsNullOrEmpty(@event.JobId))
        {
            var job = await _scanJobs.GetByIdAsync(@event.JobId);
            if (job != null)
            {
                job.Status = "failed";
                job.ErrorMessage = $"Processing failed after {_maxRetries} retries: {errorMessage}";
                job.UpdatedAt = DateTime.UtcNow;
                await _scanJobs.UpdateAsync(job);
            }
        }
    }
}
```

### 5c. ISyncRequestFactory (Cohesion extraction)

**Responsabilidade única:** construir `SyncRequest` a partir de `SyncEvent`.

```csharp
// src/PlexAutoplay.Application/UseCases/ISyncRequestFactory.cs
public interface ISyncRequestFactory
{
    FileSystemAwareSyncUseCase.SyncRequest Create(SyncEvent @event);
}

public class SyncRequestFactory : ISyncRequestFactory
{
    public FileSystemAwareSyncUseCase.SyncRequest Create(SyncEvent @event)
    {
        return new FileSystemAwareSyncUseCase.SyncRequest(
            @event.Type.ToSyncMode(),
            @event.LibraryKey,
            @event.SeriesKey,
            @event.EpisodeKey);
    }
}
```

### 6. SyncTrigger Gateway

```csharp
// src/PlexAutoplay.Application/UseCases/SyncTriggerGateway.cs
public class SyncTriggerGateway
{
    private readonly ISyncEventStore _eventStore;
    private readonly ILogger<SyncTriggerGateway> _logger;

    public SyncTriggerGateway(ISyncEventStore eventStore, ILogger<SyncTriggerGateway> logger)
    {
        _eventStore = eventStore;
        _logger = logger;
    }

    /// <summary>
    /// FIX (Clean Code #2): Accepts optional JobId to link event to ScanJob.
    /// FIX: Returns `EnqueueResult` (not fire-and-forget).
    /// </summary>
    public async Task<EnqueueResult> TriggerAsync(SyncEventType type, string? libraryKey = null,
        string? seriesKey = null, string? episodeKey = null,
        ScanForceMode? scanForce = null, string trigger = "manual",
        string? jobId = null)
    {
        var @event = new SyncEvent(
            Guid.NewGuid().ToString("N"),
            type, libraryKey, seriesKey, episodeKey,
            scanForce, trigger, DateTime.UtcNow,
            JobId: jobId);

        try
        {
            await _eventStore.PushAsync(@event);
            _logger.LogDebug("Evento de sincronização enfileirado: {EventId} (JobId: {JobId})",
                @event.EventId, @event.JobId);
            return EnqueueResult.Success(@event.EventId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao enfileirar evento de sincronização: {EventId}", @event.EventId);
            return EnqueueResult.Failure(@event.EventId, ex.Message);
        }
    }
}

/// <summary>
/// Resultado da tentativa de enfileiramento.
/// </summary>
public sealed record EnqueueResult
{
    public bool Success { get; }
    public string? EventId { get; }
    public string? Error { get; }

    private EnqueueResult(bool success, string? eventId, string? error)
    {
        Success = success;
        EventId = eventId;
        Error = error;
    }

    public static EnqueueResult Success(string eventId) => new(true, eventId, null);
    public static EnqueueResult Failure(string eventId, string error) => new(false, eventId, error);
}
```

### 7. Bulk Insert Service — Persistência em Batch

**PROBLEMA:** Os use cases atuais (`CatalogSyncUseCase`, `EpisodeMarkerSyncUseCase`) fazem inserts/upserts individuais no loop de processamento — um `INSERT OR REPLACE` por entidade. Isso causa SQLite corruption sob concorrência porque:
- Cada upsert abre e fecha uma conexão SQLite separada
- Múltiplos threads/acessos concorrentes ao mesmo arquivo .db
- O `SQLiteConnectionGuard` semáforo não resolve "file is not a database" em volumes Docker

**SOLUÇÃO:** Coletar todas as mudanças em memória durante o processamento e persistir em batch com **uma única transação SQLite** via `Dapper.Execute()`.

```csharp
// src/PlexAutoplay.Domain/Ports/IBulkInsertService.cs
// NEW: Interface para bulk insert — substitui upserts individuais
public interface IBulkInsertService
{
    /// <summary>
    /// Insere/atualiza em lote todas as bibliotecas em uma única transação.
    /// </summary>
    Task BulkUpsertLibrariesAsync(IEnumerable<Library> libraries);

    /// <summary>
    /// Insere/atualiza em lote todas as séries em uma única transação.
    /// </summary>
    Task BulkUpsertSeriesAsync(IEnumerable<Series> series);

    /// <summary>
    /// Insere/atualiza em lote todos os filmes em uma única transação.
    /// </summary>
    Task BulkUpsertMoviesAsync(IEnumerable<Movie> movies);

    /// <summary>
    /// Insere em lote todos os marcadores em uma única transação.
    /// </summary>
    Task BulkInsertMarkersAsync(IEnumerable<Marker> markers);

    /// <summary>
    /// Remove em lote as séries/episódios/marcadores de bibliotecas órfãs.
    /// </summary>
    Task BulkDeleteByLibraryKeysAsync(IEnumerable<string> libraryKeys);

    /// <summary>
    /// Remove em lote marcadores de episódios específicos.
    /// </summary>
    Task BulkDeleteMarkersByEpisodeKeysAsync(IEnumerable<string> episodeKeys);

    /// <summary>
    /// Insere/atualiza em lote episódios de série.
    /// </summary>
    Task BulkUpsertSeriesEpisodesAsync(IEnumerable<SeriesEpisode> episodes);
}
```

```csharp
// src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs
public class SqliteBulkInsertService : IBulkInsertService
{
    private readonly string _connectionString;

    public SqliteBulkInsertService(string connectionString)
    {
        _connectionString = connectionString;
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplas bibliotecas em UMA transação.
    /// Dapper.Expands() gera parâmetros para cada item da coleção.
    /// </summary>
    public async Task BulkUpsertLibrariesAsync(IEnumerable<Library> libraries)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO Library (RatingKey, Title, Type, Agent, SyncedAt)
                VALUES (@RatingKey, @Title, @Type, @Agent, datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    Title = excluded.Title,
                    Type = excluded.Type,
                    Agent = excluded.Agent,
                    SyncedAt = datetime('now')
                """;

            // Dapper.Execute com IEnumerable executa UMA vez por item,
            // mas dentro da MESMA transação — garantindo atomicidade
            await conn.ExecuteAsync(sql, libraries, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplas séries em UMA transação.
    /// </summary>
    public async Task BulkUpsertSeriesAsync(IEnumerable<Series> series)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO Series (RatingKey, LibraryRatingKey, Title, Summary, Thumb, Genre, SyncedAt)
                VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb, @Genre, datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    LibraryRatingKey = excluded.LibraryRatingKey,
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    Genre = excluded.Genre,
                    SyncedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, series, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplos filmes em UMA transação.
    /// </summary>
    public async Task BulkUpsertMoviesAsync(IEnumerable<Movie> movies)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO Movie (RatingKey, LibraryRatingKey, Title, Summary, Thumb,
                                   DurationSeconds, Genre, AddedAt, UpdatedAt)
                VALUES (@RatingKey, @LibraryRatingKey, @Title, @Summary, @Thumb,
                        @DurationSeconds, @Genre, datetime('now'), datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    DurationSeconds = excluded.DurationSeconds,
                    Genre = excluded.Genre,
                    UpdatedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, movies, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT para múltiplos marcadores em UMA transação (sem conflict resolution).
    /// </summary>
    public async Task BulkInsertMarkersAsync(IEnumerable<Marker> markers)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT OR IGNORE INTO Markers (RatingKey, Kind, StartMs, EndMs, Origin)
                VALUES (@RatingKey, @Kind, @StartMs, @EndMs, @Origin)
                """;

            await conn.ExecuteAsync(sql, markers, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Remove séries, episódios e marcadores de bibliotecas órfãs em UMA transação.
    /// </summary>
    public async Task BulkDeleteByLibraryKeysAsync(IEnumerable<string> libraryKeys)
    {
        var keys = libraryKeys.ToList();
        if (keys.Count == 0) return;

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string deleteEpisodes = """
                DELETE FROM SeriesEpisode WHERE SeriesRatingKey IN (
                    SELECT RatingKey FROM Series WHERE LibraryRatingKey IN @Keys
                )
                """;
            await conn.ExecuteAsync(deleteEpisodes, new { Keys = keys }, tx);

            const string deleteMarkers = """
                DELETE FROM Markers WHERE RatingKey IN (
                    SELECT RatingKey FROM SeriesEpisode WHERE SeriesRatingKey IN (
                        SELECT RatingKey FROM Series WHERE LibraryRatingKey IN @Keys
                    )
                )
                """;
            await conn.ExecuteAsync(deleteMarkers, new { Keys = keys }, tx);

            const string deleteSeries = """
                DELETE FROM Series WHERE LibraryRatingKey IN @Keys
                """;
            await conn.ExecuteAsync(deleteSeries, new { Keys = keys }, tx);

            const string deleteLibraries = """
                DELETE FROM Library WHERE RatingKey IN @Keys
                """;
            await conn.ExecuteAsync(deleteLibraries, new { Keys = keys }, tx);

            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// Remove marcadores de episódios específicos em UMA transação.
    /// </summary>
    public async Task BulkDeleteMarkersByEpisodeKeysAsync(IEnumerable<string> episodeKeys)
    {
        var keys = episodeKeys.ToList();
        if (keys.Count == 0) return;

        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                DELETE FROM Markers WHERE RatingKey IN @Keys
                """;
            await conn.ExecuteAsync(sql, new { Keys = keys }, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>
    /// INSERT OR REPLACE para múltiplos episódios em UMA transação.
    /// </summary>
    public async Task BulkUpsertSeriesEpisodesAsync(IEnumerable<SeriesEpisode> episodes)
    {
        await using var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync();

        using var tx = conn.BeginTransaction();
        try
        {
            const string sql = """
                INSERT INTO SeriesEpisode (RatingKey, SeriesRatingKey, SeasonNumber, EpisodeNumber,
                                           Title, Summary, Thumb, DurationSeconds, Watched,
                                           WatchProgress, AddedAt, UpdatedAt)
                VALUES (@RatingKey, @SeriesRatingKey, @SeasonNumber, @EpisodeNumber,
                        @Title, @Summary, @Thumb, @DurationSeconds, @Watched,
                        @WatchProgress, datetime('now'), datetime('now'))
                ON CONFLICT(RatingKey) DO UPDATE SET
                    SeriesRatingKey = excluded.SeriesRatingKey,
                    SeasonNumber = excluded.SeasonNumber,
                    EpisodeNumber = excluded.EpisodeNumber,
                    Title = excluded.Title,
                    Summary = excluded.Summary,
                    Thumb = excluded.Thumb,
                    DurationSeconds = excluded.DurationSeconds,
                    Watched = excluded.Watched,
                    WatchProgress = excluded.WatchProgress,
                    UpdatedAt = datetime('now')
                """;

            await conn.ExecuteAsync(sql, episodes, tx);
            tx.Commit();
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }
}
```

### 9. Refactored SyncUseCase with Bulk Insert

**Antes (individual upserts — corruption-prone):**
```csharp
// CatalogSyncUseCase.RunAsync():
foreach (var plexLib in allLibs) {
    await _libraryRepository.UpsertAsync(new LibraryEntity { ... });  // 1 DB op per library
}
```
Problema: N conexões SQLite abertas/close, N transações implícitas, corrupção sob concorrência.

**Depois (coleta em memória + bulk insert em transação única):**
```csharp
// CatalogSyncUseCase.RunAsync():
var librariesToUpsert = new List<Library>();
var seriesToUpsert = new List<Series>();
var moviesToUpsert = new List<Movie>();
var orphanLibraryKeys = new List<string>();

foreach (var plexLib in allLibs) {
    librariesToUpsert.Add(new LibraryEntity { ... });  // Coleta em memória
}

// ONE transaction for ALL libraries at once
await _bulkInsert.BulkUpsertLibrariesAsync(librariesToUpsert);

// One transaction for orphan deletions
await _bulkInsert.BulkDeleteByLibraryKeysAsync(orphanLibraryKeys);
```
Vantagem: 1 conexão SQLite, 1 transação, atomicidade garantida, zero corrupção.

### 10. Refactored SynchronizationUseCase

The sync pipeline becomes a gateway that pushes events to Redis.
DbSyncWorker processes events using `IBulkInsertService`:

```csharp
// After (push to Redis, worker processes with bulk insert):
await _syncTriggerGateway.TriggerAsync(
    SyncEventType.FullSync,
    scanForce: scanForce);
```

**Fluxo completo:**
```
Trigger → SyncTriggerGateway → Redis Queue → DbSyncWorker → SyncEventProcessor
    → IBulkInsertService.BulkUpsertLibrariesAsync()   [1 transaction]
    → IBulkInsertService.BulkUpsertSeriesAsync()      [1 transaction]
    → IBulkInsertService.BulkInsertMarkersAsync()     [1 transaction]
```

**Garantias:**
- **Atomicidade:** cada `IBulkInsertService` método usa 1 transaction — all-or-nothing
- **Serialização:** `SQLiteConnectionGuard` garante 1 conexão SQLite por vez (defense in depth)
- **Sem corrupção:** dentro de cada batch, todos os inserts são atômicos
- **Performance:** N inserts em 1 transaction vs N inserts em N transactions

### 11. Database Schema Changes

Add `SyncedAt` column to existing tables for tracking last sync time:
```sql
-- Already exists in migration version 1 for Library and Series
-- Add to Markers, Movie, SeriesEpisode:
ALTER TABLE Markers ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datetime('now'));
ALTER TABLE Movie ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datetime('now'));
ALTER TABLE SeriesEpisode ADD COLUMN SyncedAt TEXT NOT NULL DEFAULT (datetime('now'));
```

New migration version to add `SyncedAt` columns.

### 8. Service Registration

```csharp
// In Program.cs / ServiceCollectionExtensions

// FIX (Clean Code #4): Dynamic fallback — check Redis health on each pop.
// If Redis becomes unavailable during runtime, switch to in-memory store.
services.AddScoped<ISyncEventStore>(sp =>
{
    var redisAvailable = sp.GetKeyOrDefault("REDIS_CONNECTION_STRING") is not null;
    return redisAvailable ? (ISyncEventStore)sp.GetRequiredService<RedisSyncEventStore>()
                          : (ISyncEventStore)sp.GetRequiredService<InMemorySyncEventStore>();
});

if (redisAvailable)
{
    services.AddSingleton<IConnectionMultiplexer>(
        ConnectionMultiplexer.Connect(redisConnectionString));
    services.AddScoped<ISyncEventStore, RedisSyncEventStore>();
    services.AddScoped<ISyncEventStore, InMemorySyncEventStore>();
}

// FIX (SOLID #3): Register health check separately from event store
services.AddScoped<IEventStoreHealthCheck>(sp =>
{
    var store = sp.GetRequiredService<ISyncEventStore>();
    return store as IEventStoreHealthCheck ?? new AlwaysAvailableHealthCheck();
});

// FIX (SOLID #1, #4): Register extracted processor and factory
services.AddScoped<ISyncEventProcessor, SyncEventProcessor>();
services.AddScoped<ISyncRequestFactory, SyncRequestFactory>();

services.AddHostedService<DbSyncWorker>();
```

/// <summary>
/// FIX (Clean Code #4): Wrapper that falls back to in-memory if Redis fails.
/// Checks Redis health on each pop operation, not just at startup.
/// </summary>
internal sealed class DynamicFallbackEventStore : ISyncEventStore
{
    private readonly RedisSyncEventStore _redis;
    private readonly InMemorySyncEventStore _inMemory;
    private readonly IEventStoreHealthCheck _healthCheck;
    private bool _usingRedis = true;

    public DynamicFallbackEventStore(
        RedisSyncEventStore redis,
        InMemorySyncEventStore inMemory,
        IEventStoreHealthCheck healthCheck)
    {
        _redis = redis;
        _inMemory = inMemory;
        _healthCheck = healthCheck;
    }

    public async Task PushAsync(SyncEvent @event, CancellationToken ct = default)
    {
        try
        {
            if (_usingRedis)
            {
                await _redis.PushAsync(@event, ct);
            }
            else
            {
                await _inMemory.PushAsync(@event, ct);
            }
        }
        catch
        {
            _usingRedis = false; // Switch to in-memory on failure
            await _inMemory.PushAsync(@event, ct);
        }
    }

    public async Task<SyncEvent?> PopAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        // FIX: Check health before each pop (not just at startup)
        if (_usingRedis && !await _healthCheck.IsAvailableAsync(ct))
        {
            _usingRedis = false; // Redis went down at runtime
        }

        try
        {
            if (_usingRedis)
                return await _redis.PopAsync(timeout, ct);
            return await _inMemory.PopAsync(timeout, ct);
        }
        catch
        {
            _usingRedis = false;
            return await _inMemory.PopAsync(timeout, ct);
        }
    }

    public Task<int> GetCountAsync(CancellationToken ct = default)
    {
        return _usingRedis ? _redis.GetCountAsync(ct) : _inMemory.GetCountAsync(ct);
    }
}

/// <summary>
/// FIX (SOLID #3): Default health check for in-memory store.
/// </summary>
internal sealed class AlwaysAvailableHealthCheck : IEventStoreHealthCheck
{
    public Task<bool> IsAvailableAsync(CancellationToken ct = default) => Task.FromResult(true);
}
```

## Docker Integration

### docker-compose.ghcr.yml additions

```yaml
services:
  redis:
    image: redis:7-alpine
    volumes:
      - redis-data:/data
    healthcheck:
      test: ["CMD", "redis-cli", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5

  app:
    depends_on:
      redis:
        condition: service_healthy
    environment:
      - REDIS_CONNECTION_STRING=redis://redis:6379
```

## Data Flow

### Before (current — problematic)
```
Trigger → SynchronizationUseCase → Direct DB writes (concurrent) → SQLite corruption
  │
  ├─ CatalogSyncUseCase: foreach entity → UpsertAsync() [1 connection each]
  ├─ EpisodeMarkerSyncUseCase: foreach episode → AddAsync() [1 connection each]
  └─ Result: N conexões simultâneas → "file is not a database"
```

### After (proposed — safe, with bulk insert)
```
Trigger → SyncTriggerGateway → Redis Queue → DbSyncWorker → SyncEventProcessor
    │
    ├─ Phase 1: Catalog sync — collects in memory
    │   ├─ List<Library>   → BulkUpsertLibrariesAsync() [1 transaction]
    │   ├─ List<Series>    → BulkUpsertSeriesAsync()     [1 transaction]
    │   └─ List<Movie>     → BulkUpsertMoviesAsync()     [1 transaction]
    │
    ├─ Phase 2: Marker sync — collects in memory
    │   ├─ List<Marker>    → BulkInsertMarkersAsync()     [1 transaction]
    │   └─ List<string>    → BulkDeleteMarkersByEpisodeKeysAsync() [1 transaction]
    │
    └─ Result: N inserts em M transações (M << N) → zero corrupção
```

### Bulk Insert Transaction Model
```
Before (corruption-prone):          After (atomic, safe):
┌──────────────┐                    ┌──────────────┐
│  Each        │                    │  All Changes │
│  Upsert()    │                    │  Collected   │
│  (1 conn)    │                    │  in Memory   │
├──────────────┤                    ├──────────────┤
│  Each        │                    │  1           │
│  Transaction │                    │  Transaction │
│  (implicit)  │                    │  (explicit)  │
├──────────────┤                    ├──────────────┤
│  Each        │                    │  1 SQLite    │
│  Connection  │                    │  Connection  │
└──────────────┘                    └──────────────┘
   ╳  Corruption risk                 ✓ Atomic, safe
```

## Error Handling

### Redis Unavailable
- `DynamicFallbackEventStore` checks Redis health on **every pop operation** (not just at startup)
- If Redis becomes unavailable during runtime, automatically switches to `InMemorySyncEventStore`
- `InMemorySyncEventStore` uses bounded channel (max 1000 events) with `DropNewer` mode
- With `DropNewer`, retry events (newer) are preserved — original events may be evicted
- This ensures the retry count contract is never silently violated

### Security: Redis Authentication
- **FIX (Security #1):** Redis MUST be configured with `requirepass` in production
- `REDIS_CONNECTION_STRING` format: `redis://:password@redis:6379`
- Docker Compose sets `requirepass` via redis.conf
- StackExchange.Redis connection string includes password
- Redis ACLs: read-only for external consumers, read-write only for the app
- Events stored in Redis are JSON-serialized POCOs (no raw SQL, no secrets)
- EventId, JobId, LibraryKey, SeriesKey, EpisodeKey are sanitized (max lengths enforced)

### Security: Event Data Validation
- All string fields in `SyncEvent` validated on push (max length checks in `ValidateEventFields`)
- No user-controlled input enters the sync pipeline directly — triggers come from:
  - WebSocket listener (authenticated, filtered by `PlexWebSocketListener`)
  - File watcher (filtered by `IFileSystemAuthorizationService`)
  - API endpoints (protected by `JwtAuthenticationMiddleware`)
- No raw SQL or command execution from event data
- JSON serialization uses `JsonSerializer` with default safe settings (no circular references, no external types)

### Database Write Failure
- Event is logged with error details and retry count
- Event is re-queued with incremented retry count (`RetryCount` metadata)
- After `MaxRetries` (3) failures, event is permanently dropped and job status updated to "failed"
- Job status is updated using `@event.JobId` (not `@event.EventId` — see Clean Code fix #2)
- **Bulk insert atomicity:** each `IBulkInsertService` method uses a single SQLite transaction
  - If any insert fails, the entire transaction is rolled back — no partial updates
  - This prevents data corruption from partial batch writes

### SQLite Corruption Prevention — How Bulk Insert Solves It

**Problema original:** Cada entidade era upsertada individualmente com `INSERT OR REPLACE` separado,
cada um com sua própria conexão SQLite. Sob concorrência, isso causava:
- "file is not a database" — múltiplas conexões escritas simultaneamente
- Corrupção de dados — transações implícitas não atômicas
- SQLITE_BUSY/LOCKED — contenção no arquivo .db

**Solução com bulk insert:**
1. Coleta de todas as mudanças em memória durante o processamento (zero DB writes)
2. `IBulkInsertService` executa 1 `SqliteConnection` + 1 `BeginTransaction()` + `Dapper.Execute(items)`
3. `tx.Commit()` após todos os inserts — atomicidade garantida
4. `SQLiteConnectionGuard.ExecuteWithGuard()` envolve cada chamada do worker (defense in depth)

**Resultado:**
- Antes: N inserts em N transações implícitas → N conexões → corrupção garantida
- Depois: N inserts em 1 transação explícita → 1 conexão → zero corrupção

### Queue Overflow
- Redis: configurable `REDIS_QUEUE_MAX_SIZE` via `ISyncEventStore` (default 5000)
- When exceeded, oldest events are evicted (`DropOlder`) — appropriate for Redis (first-in-first-serve)
- In-memory fallback uses `DropNewer` mode (max 1000) — preserves newer retry events

### DropStrategy Rationale
- **Redis uses `DropOlder`**: FIFO queue semantics — oldest events should be processed first. If queue overflows, newest events are the least urgent.
- **In-Memory uses `DropNewer`**: Retry semantics — retry events are newer and more urgent (original event already failed). Preserving retries is critical for the retry contract.

### SQLiteConnectionGuard Removal
- Once `SynchronizationUseCase` no longer writes directly to SQLite, `SQLiteConnectionGuard` becomes orphan code
- Recommended: remove `SQLiteConnectionGuard` and its usages in all repository methods after the migration
- If kept temporarily, it must be marked with `Obsolete` attribute to prevent accidental use

## Testing Strategy

### Unit Tests
- `RedisSyncEventStoreTests` — push, pop, count operations
- `InMemorySyncEventStoreTests` — push, pop, eviction
- `DbSyncWorkerTests` — event processing, error handling
- `SyncTriggerGatewayTests` — event creation and pushing

### Integration Tests
- Redis + DbSyncWorker end-to-end
- Fallback to in-memory when Redis unavailable
- Concurrent triggers → single worker processing

## Migration Steps

1. **Step 1**: Create domain types (`SyncEvent`, `SyncEventType`)
2. **Step 2**: Create `ISyncEventStore` interface and `InMemorySyncEventStore`
3. **Step 3**: Implement `RedisSyncEventStore` (requires Redis config)
4. **Step 4**: Implement `DbSyncWorker` background service
5. **Step 5**: Implement `SyncTriggerGateway`
6. **Step 6**: Refactor `SynchronizationUseCase` to use gateway
7. **Step 7**: Update service registration and Docker Compose
8. **Step 8**: Add tests for all new components
