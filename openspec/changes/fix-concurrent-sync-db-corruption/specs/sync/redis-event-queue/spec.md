# Spec Delta: Redis Event Queue for Sync

## Purpose

Define the behavior of the Redis-backed event queue system that buffers synchronization events and ensures serial, conflict-free database writes.

## ADDED Requirements

### Requirement: System buffers sync events in Redis

The system SHALL buffer all synchronization events in a Redis list queue instead of writing directly to SQLite, eliminating concurrent database access.

#### Scenario: Full sync event is enqueued
- **WHEN** a full synchronization is triggered via WebSocket, file watcher, or manual API call
- **THEN** a `SyncEvent` with type `FullSync` is pushed to the Redis list queue `sync:events`

#### Scenario: Library sync event is enqueued
- **WHEN** a library-level sync is triggered for a specific library key
- **THEN** a `SyncEvent` with type `LibrarySync` and the library key is pushed to the Redis queue

#### Scenario: Series sync event is enqueued
- **WHEN** a series-level sync is triggered for a specific series key
- **THEN** a `SyncEvent` with type `SeriesSync` and the series key is pushed to the Redis queue

#### Scenario: Episode sync event is enqueued
- **WHEN** an episode-level sync is triggered for a specific episode key
- **THEN** a `SyncEvent` with type `EpisodeSync` and the episode key is pushed to the Redis queue

### Requirement: DbSyncWorker processes events serially

The `DbSyncWorker` background service SHALL drain events from the Redis queue one at a time, processing each with a single database connection, ensuring no concurrent SQLite access.

#### Scenario: Worker drains event from queue
- **WHEN** the `DbSyncWorker` is running and the Redis queue has events
- **THEN** the worker pops the oldest event using `BLPOP` and processes it

#### Scenario: Worker processes event with single DB connection
- **WHEN** the worker picks up a `FullSync` event
- **THEN** the worker opens a single database connection, runs catalog sync followed by marker sync, commits, and closes the connection

#### Scenario: Worker handles empty queue gracefully
- **WHEN** the `DbSyncWorker` polls the Redis queue and finds no events
- **THEN** the worker waits up to 5 seconds and polls again without errors

#### Scenario: Worker processes events in FIFO order
- **WHEN** multiple events are enqueued in rapid succession
- **THEN** the worker processes them in the exact order they were enqueued

### Requirement: Graceful degradation when Redis unavailable

The system SHALL fall back to an in-memory channel-based queue when Redis is unavailable, ensuring no sync events are lost during Redis outages.

#### Scenario: Fallback to in-memory when Redis is down
- **WHEN** the application starts and Redis is not reachable
- **THEN** the system uses `InMemorySyncEventStore` with a bounded channel (max 1000 events) instead of `RedisSyncEventStore`

#### Scenario: In-memory channel respects bounded capacity
- **WHEN** more than 1000 sync events are enqueued in rapid succession while using the in-memory fallback
- **THEN** the oldest events are evicted and a warning is logged

#### Scenario: System recovers when Redis comes back online
- **WHEN** the application is running with in-memory fallback and Redis becomes available
- **THEN** the system continues using in-memory until next restart (no hot-recovery required)

### Requirement: Sync event model includes metadata

Every sync event SHALL include an event ID, type, optional identifiers (library, series, episode), scan force mode, trigger source, and enqueue timestamp.

#### Scenario: Event contains all required fields
- **WHEN** a new sync event is created by `SyncTriggerGateway`
- **THEN** it includes: `EventId` (GUID), `Type`, optional `LibraryKey`/`SeriesKey`/`EpisodeKey`, `ScanForce`, `Trigger`, and `EnqueuedAt`

#### Scenario: Event is JSON-serializable
- **WHEN** a `SyncEvent` is pushed to Redis
- **THEN** it is serialized to JSON and stored as a Redis list element

#### Scenario: Event is deserializable on pop
- **WHEN** a `DbSyncWorker` pops a JSON string from Redis
- **THEN** it is deserialized back into a `SyncEvent` object with all fields intact

### Requirement: Queue overflow protection

The Redis queue SHALL have configurable maximum size to prevent unbounded memory growth under sustained trigger bursts.

#### Scenario: Redis queue enforces maximum size
- **WHEN** `REDIS_QUEUE_MAX_SIZE` is configured (default 5000) and the queue reaches that size
- **THEN** the oldest events are evicted and a warning is logged

#### Scenario: In-memory fallback enforces bounded channel
- **WHEN** the in-memory fallback channel is full (1000 events)
- **THEN** new events cause eviction of the oldest and a warning is logged

### Requirement: Error handling for event processing

The `DbSyncWorker` SHALL handle processing errors gracefully without stopping the entire pipeline.

#### Scenario: Worker logs processing errors
- **WHEN** the worker encounters an exception while processing an event
- **THEN** the error is logged with the event ID and the worker continues to the next event

#### Scenario: Failed event does not block queue
- **WHEN** an event fails during processing (e.g., database error)
- **THEN** the worker logs the failure and continues processing subsequent events from the queue

#### Scenario: Worker updates job status on failure
- **WHEN** event processing fails
- **THEN** the corresponding job status is updated to "failed" with the error message
