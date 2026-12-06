# Tasks: Fix Concurrent Sync DB Corruption

## Phase 1: Domain Types & Interfaces

- [x] T01 — Create `SyncEvent` record in `src/PlexAutoplay.Domain/Events/SyncEvent.cs`
  - Include `JobId` field (string? nullable) for ScanJob PK reference
  - `EventId` = trace/GUID hex; `JobId` = maps to ScanJob table PK
- [x] T02 — Create `SyncEventType` enum in `src/PlexAutoplay.Domain/Events/SyncEventType.cs`
- [x] T03 — Create `ISyncEventStore` interface in `src/PlexAutoplay.Domain/Ports/ISyncEventStore.cs`
  - No `TryInitializeAsync` (ISP fix)
  - Separate `IEventStoreHealthCheck` interface

## Phase 2: In-Memory Fallback

- [x] T04 — Implement `InMemorySyncEventStore` in `src/PlexAutoplay.Infrastructure/Cache/InMemorySyncEventStore.cs`
- [x] T05 — Create unit tests for `InMemorySyncEventStore` in `tests/PlexAutoplay.Tests/InMemorySyncEventStoreTests.cs`

## Phase 3: Redis Implementation

- [x] T06 — Add `StackExchange.Redis` package reference to `PlexAutoplay.Infrastructure.csproj`
- [x] T07 — Implement `RedisSyncEventStore` in `src/PlexAutoplay.Infrastructure/Cache/RedisSyncEventStore.cs`
  - Implements `ISyncEventStore` and `IEventStoreHealthCheck`
  - Enforces `REDIS_QUEUE_MAX_SIZE` on push (evicts oldest if at capacity)
  - Includes `ValidateEventFields()` for security sanitization
- [x] T07b — Implement `DynamicFallbackEventStore` in `src/PlexAutoplay.Infrastructure/Cache/DynamicFallbackEventStore.cs`
  - FIX (Clean Code #4): Wraps Redis + InMemory, checks health on every pop
  - Auto-switches to in-memory if Redis fails at runtime
- [x] T08 — Create unit tests for `RedisSyncEventStore` in `tests/PlexAutoplay.Tests/RedisSyncEventStoreTests.cs`
  - 17 tests: push/pop/count, eviction, health check, field validation, config
- [x] T08b — Create unit tests for `DynamicFallbackEventStore` in `tests/PlexAutoplay.Tests/DynamicFallbackEventStoreTests.cs`

## Phase 4: Sync Trigger Gateway

- [x] T09 — Implement `SyncTriggerGateway` in `src/PlexAutoplay.Application/UseCases/SyncTriggerGateway.cs`
  - FIX: Returns `EnqueueResult` (not fire-and-forget)
  - FIX: Catches push exceptions and returns failure result
- [x] T10 — Implement `EnqueueResult` record in `src/PlexAutoplay.Application/UseCases/EnqueueResult.cs`
- [x] T10b — Create unit tests for `SyncTriggerGateway` in `tests/PlexAutoplay.Tests/SyncTriggerGatewayTests.cs`
  - Test success path, failure path, exception handling

## Phase 5: DbSyncWorker Background Service

- [x] T11 — Implement `DbSyncWorker` in `src/PlexAutoplay.Infrastructure/Sync/DbSyncWorker.cs`
  - SRP: Worker ONLY handles lifecycle/polling, delegates to SyncEventProcessor
  - Constructor depends on ISyncEventProcessor (not IServiceProvider directly)
  - Circuit-breaker with 1s delay on loop errors
- [x] T12 — Implement `SyncEventProcessor` in `src/PlexAutoplay.Infrastructure/Sync/SyncEventProcessor.cs`
  - FIX (SOLID #1): Extracted from DbSyncWorker — handles retry, processing, failure
  - Retry logic with RetryCount metadata, exponential backoff, max 3 retries
  - Updates job status on permanent failure
- [x] T12b — Implement `SyncRequestFactory` in `src/PlexAutoplay.Application/UseCases/SyncRequestFactory.cs`
  - FIX (SOLID #4): Extracted request construction logic for cohesion
  - Implements ISyncRequestFactory
  - Also includes `SyncEventTypeExtensions.ToSyncMode()` helper
- [ ] T13 — Create unit tests for `DbSyncWorker` in `tests/PlexAutoplay.Tests/DbSyncWorkerTests.cs`
- [ ] T13b — Create unit tests for `SyncEventProcessor` in `tests/PlexAutoplay.Tests/SyncEventProcessorTests.cs`
- [x] T13c — Create unit tests for `SyncRequestFactory` in `tests/PlexAutoplay.Tests/SyncRequestFactoryTests.cs`

## Phase 6: Bulk Insert Service

- [x] T14 — Create `IBulkInsertService` interface in `src/PlexAutoplay.Domain/Ports/IBulkInsertService.cs`
  - Methods: `BulkUpsertLibrariesAsync`, `BulkUpsertSeriesAsync`, `BulkUpsertMoviesAsync`,
    `BulkInsertMarkersAsync`, `BulkDeleteByLibraryKeysAsync`, `BulkDeleteMarkersByEpisodeKeysAsync`,
    `BulkUpsertSeriesEpisodesAsync`
  - Each method wraps all operations in a single SQLite transaction
  - Uses `Dapper.Execute()` with IEnumerable for batch parameter expansion
- [x] T15 — Implement `SqliteBulkInsertService` in `src/PlexAutoplay.Infrastructure/Persistence/SqliteBulkInsertService.cs`
  - Single `SqliteConnection` per method call (one connection = one DB access)
  - `conn.BeginTransaction()` + `conn.ExecuteAsync(items, tx)` + `tx.Commit()`/`tx.Rollback()`
  - Proper `using var tx = conn.BeginTransaction()` for guaranteed cleanup
  - Transaction rollback on any exception (atomicity guarantee)
- [ ] T15b — Create unit tests for `SqliteBulkInsertService` in `tests/PlexAutoplay.Tests/SqliteBulkInsertServiceTests.cs`
  - Test bulk upsert of 100+ entities in single transaction
  - Test rollback on partial failure
  - Test empty collection edge case
  - Test foreign key cascade delete

## Phase 7: Refactor Sync Use Cases with Bulk Insert

- [x] T16 — Refactor `CatalogSyncUseCase` to use bulk insert
  - Collect libraries/series/movies in `List<T>` during iteration
  - Delete orphan collections in `List<string>` during iteration
  - Call `IBulkInsertService` methods at end of each collection processing phase
  - Remove individual `_libraryRepository.UpsertAsync()` calls
- [x] T17 — Refactor `EpisodeMarkerSyncUseCase` to use bulk insert
  - Remove `_bulkInsert` dependency (bulk insert responsibility moved to LibraryScanUseCase)
  - Collect markers in `ConcurrentBag<Marker>` during episode processing (passed to `ScanLibraryAsync` overload)
  - Keep `ScanLibraryAsync` call intact — bulk insert of markers happens inside `LibraryScanUseCase` (T18)
  - Removed post-loop bulk insert call from `EpisodeMarkerSyncUseCase`
- [x] T18 — Refactor `LibraryScanUseCase` to use bulk insert for episode markers
  - Batch collect episodes in `ConcurrentBag<SeriesEpisode>` instead of individual upserts
  - Use `BulkUpsertSeriesEpisodesAsync` after parallel loop (single transaction)
  - Replaced `ISeriesEpisodeRepository` with `IBulkInsertService` in constructor
- [x] T19 — Keep backward compatibility: support both direct execution and gateway modes
  - Added `SyncTriggerGateway? _gateway` and `bool _directMode` fields to SynchronizationUseCase
  - Two constructors: old (direct mode, backward compatible) and new (gateway mode)

## Phase 8: Refactor SynchronizationUseCase

- [x] T20 — Refactor `SynchronizationUseCase` to use `SyncTriggerGateway` instead of direct DB writes
  - Split RunAsync into RunDirectModeAsync and RunGatewayModeAsync via _directMode flag
  - Gateway mode uses _gateway.TriggerAsync(SyncEventType.FullSync, ...) to enqueue events
  - Direct mode preserves original behavior with _catalogSync and _markerSync
  - Maintains sequential execution: catalog first, then markers
- [x] T21 — Update `SynchronizationUseCase` constructor to accept `SyncTriggerGateway`
  - Added overload accepting SyncTriggerGateway (gateway mode, default)
  - Old constructor with CatalogSyncUseCase + EpisodeMarkerSyncUseCase retained for backward compatibility
- [x] T22 — Keep backward compatibility: support both direct execution and gateway modes
  - `_directMode = true` in old constructor → original behavior (direct DB writes)
  - `_directMode = false` in new constructor → gateway mode (event queueing via SyncTriggerGateway)

## Phase 9: Service Registration & Configuration

- [x] T23 — Update `ServiceCollectionExtensions` in `src/PlexAutoplay.Api/Configuration/ServiceCollectionExtensions.cs`
  - Register `DynamicFallbackEventStore` (not raw Redis/InMemory directly)
  - Register `SyncOptions` with config binding
  - Register `IEventStoreHealthCheck` separately
  - Register `IBulkInsertService` as scoped (new connection per scope)
- [x] T24 — Add Redis connection string configuration in `src/PlexAutoplay.Api/Configuration/RedisOptions.cs`
- [x] T25 — Update `Program.cs` to conditionally register Redis or InMemory store
- [x] T25b — Add `SyncOptions` configuration section (max retries, pop timeout, processing timeout)

## Phase 10: Docker & Infrastructure

- [ ] T26 — Add Redis service to `docker-compose.ghcr.yml`
- [ ] T27 — Add `REDIS_CONNECTION_STRING` environment variable to Dockerfile
- [ ] T28 — Add Redis health check and dependency to Docker Compose
- [ ] T28b — Add migration version for `SyncedAt` columns on Markers, Movie, SeriesEpisode tables

## Phase 11: Tests & Validation

- [ ] T29 — Integration tests: Redis + DbSyncWorker end-to-end in `tests/PlexAutoplay.Tests/Integration/`
- [ ] T29b — Integration tests: fallback to in-memory when Redis unavailable
- [ ] T29c — Integration tests: concurrent triggers → single worker processing
- [ ] T30 — Integration tests: bulk insert atomicity (rollback on partial failure)
- [ ] T31 — Integration tests: bulk insert performance (1000+ entities in 1 transaction)
- [ ] T32 — Run full test suite and verify all tests pass
