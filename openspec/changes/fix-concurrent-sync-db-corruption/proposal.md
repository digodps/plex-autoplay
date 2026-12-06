# Proposal: Fix Concurrent Sync DB Corruption

## Problem

The current synchronization process (`SynchronizationUseCase` → `CatalogSyncUseCase` + `EpisodeMarkerSyncUseCase`) writes directly to SQLite in a tight loop, using `SQLiteConnectionGuard` as a basic semaphore. Under concurrent triggers (WebSocket events, file watcher, scheduled sync, manual sync), this causes:

- **"file is not a database" errors** — SQLite corruption from simultaneous connections
- **Data inconsistency** — partial writes when a sync fails mid-flight
- **Memory pressure** — each `IServiceProvider` scope creates a new connection, and the guard only serializes, not queues

Even with the `SQLiteConnectionGuard` semaphore, the problem persists because:
1. Multiple scopes are created within a single job (`scope`, `scope2`, `scopeC`, `scopeU`, `scopeE`)
2. The semaphore doesn't prevent the "file is not a database" error in Docker bind-mounted volumes under sustained load
3. There's no buffering layer between the sync events and the database

## Solution

Introduce **Redis as an event buffer** between sync triggers and database writes:

1. **Event-driven sync**: When a sync trigger fires (WebSocket, watcher, manual), instead of executing the full sync immediately, push the event data to Redis (as a serialized job payload).

2. **Async DB worker**: A dedicated background service (`DbSyncWorker`) reads from Redis and applies changes to SQLite sequentially, with full control over connection lifecycle.

3. **Two-phase commit**:
   - Phase 1: Collect all sync events into Redis (fire-and-forget, no DB pressure)
   - Phase 2: `DbSyncWorker` drains Redis queue and applies changes to SQLite atomically

### Architecture

```
┌──────────────┐     ┌──────────┐     ┌──────────┐     ┌──────────┐
│  Triggers    │────▶│  Redis   │────▶│  DB      │────▶│  SQLite  │
│  (WS/WATCHER │     │  (queue) │     │  Worker  │     │  (DB)    │
│   /MANUAL)   │     └──────────┘     └──────────┘     └──────────┘
└──────────────┘                           │
                                           ▼
                                    ┌──────────┐
                                    │  Serial   │
                                    │  DB Writes│
                                    └──────────┘
```

### Key Components

1. **`ISyncEventStore`** (Redis-backed) — interface for push/pop sync events
2. **`RedisSyncEventStore`** — implementation using StackExchange.Redis
3. **`DbSyncWorker`** — background service that drains the queue and applies changes
4. **Refactored `SynchronizationUseCase`** — now pushes events to Redis instead of direct DB writes
5. **`ICacheService`** extension — Redis integration for cache layer

### Technology Choice

- **Redis** via `StackExchange.Redis` (already the de facto standard in .NET)
- Redis serves as both **message queue** and **cache layer**
- SQLite remains the source of truth; Redis is the **buffer/broker**

### Migration Strategy

1. Add Redis dependency (new Docker Compose service, optional config)
2. Implement `RedisSyncEventStore` with graceful fallback to in-memory if Redis unavailable
3. Refactor `SynchronizationUseCase` to use the new event store
4. Add `DbSyncWorker` as a hosted service
5. Keep `SQLiteConnectionGuard` as a safety net (defense in depth)

## Scope

### In Scope
- Redis integration for sync event buffering
- `DbSyncWorker` background service
- Refactored sync pipeline (event → Redis → worker → DB)
- Graceful degradation if Redis unavailable
- Docker Compose Redis service

### Out of Scope
- Redis cluster/sentinel setup
- Event persistence (Redis is volatile by design)
- Migration from SQLite to another DB
- Real-time sync status UI changes

## Risks & Mitigations

| Risk | Mitigation |
|------|-----------|
| Redis unavailable | In-memory fallback with `DropOlder` eviction (no blocking) |
| Redis memory overflow | Configurable max queue size + oldest-first eviction |
| Redis connection failures | Retry with exponential backoff + circuit-breaker delay |
| Event loss on Redis restart | Retry metadata on events; max 3 retries with push-back |
| Event loss on worker crash | Events re-queued on failure; `SQLiteConnectionGuard` serializes DB access |
| SQLiteConnectionGuard orphan code | Mark as `[Obsolete]` after migration; remove in cleanup PR |

## Success Criteria

1. No "file is not a database" errors under sustained concurrent sync triggers
2. Sync events buffered in Redis are fully processed even under load
3. Database writes remain atomic and consistent
4. Graceful degradation when Redis is unavailable (no data loss)
5. Docker Compose includes Redis service
