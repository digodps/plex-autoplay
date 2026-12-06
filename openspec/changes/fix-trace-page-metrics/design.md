# Design: Skipped Counter Real-time Update

## Architecture

This fix modifies the sync use cases to emit `skippedDelta: 1` when episodes are skipped, leveraging the existing trace update infrastructure.

```
┌─────────────────────────────────────────────────────────────────┐
│                    Sync Use Cases                                │
│  ┌─────────────────────┐    ┌─────────────────────────────┐    │
│  │FileSystemAwareSync  │    │      UnifiedSyncUseCase      │    │
│  │      UseCase        │    │                              │    │
│  └──────────┬──────────┘    └──────────────┬──────────────┘    │
│             │                              │                   │
│             ▼                              ▼                   │
│  ┌─────────────────────────────────────────────────────┐      │
│  │         SyncTraceUpdater.UpdateTrace (extension)     │      │
│  │  Fire-and-forget, non-blocking, ignores exceptions   │      │
│  └──────────────────────────┬───────────────────────────┘      │
│                             │                                   │
│                             ▼                                   │
│  ┌─────────────────────────────────────────────────────┐      │
│  │         IScanJobRepository.UpdateTraceAsync          │      │
│  │  Reads current counters, applies deltas, updates DB  │      │
│  └──────────────────────────┬───────────────────────────┘      │
│                             │                                   │
│                             ▼                                   │
│  ┌─────────────────────────────────────────────────────┐      │
│  │         SqliteScanJobRepository.UpdateTraceAsync     │      │
│  │  UPDATE ScanJob SET Skipped = current + skippedDelta │      │
│  │                   UpdatedAt = NOW()                  │      │
│  └──────────────────────────┬───────────────────────────┘      │
│                             │                                   │
│                             ▼                                   │
│  ┌─────────────────────────────────────────────────────┐      │
│  │         TraceEndpoints.cs - SSE Stream               │      │
│  │  Polls job.UpdatedAt, sends trace object with        │      │
│  │  job.Processed, job.Skipped, job.Errors              │      │
│  └──────────────────────────┬───────────────────────────┘      │
│                             │                                   │
│                             ▼                                   │
│  ┌─────────────────────────────────────────────────────┐      │
│  │         TraceView.vue (Frontend)                     │      │
│  │  Receives SSE, updates trace.skipped, displays in    │      │
│  │  counter card (line 411-417)                         │      │
│  └─────────────────────────────────────────────────────┘      │
└─────────────────────────────────────────────────────────────────┘
```

## Files to Modify

### 1. FileSystemAwareSyncUseCase.cs

**Location**: `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs`

**Changes**: Add `skippedDelta: 1` to three `UpdateTrace` calls in the episode processing loop.

#### Change 1: Episode already has markers (lines ~288-295)
```csharp
// BEFORE:
EnqueueEpisodeTrace(jobId, libraryRatingKey, libTitle,
    plexSeries.RatingKey, plexSeries.Title,
    plexEp.RatingKey, plexEp.Title,
    plexEp.ParentIndex, plexEp.Index,
    "skipped", "already has markers");

// AFTER:
EnqueueEpisodeTrace(jobId, libraryRatingKey, libTitle,
    plexSeries.RatingKey, plexSeries.Title,
    plexEp.RatingKey, plexEp.Title,
    plexEp.ParentIndex, plexEp.Index,
    "skipped", "already has markers");

// ADD: Update trace with skipped delta
_scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libTitle,
    plexSeries.RatingKey, plexSeries.Title,
    plexEp.RatingKey, plexEp.Title,
    plexEp.ParentIndex, plexEp.Index,
    "skipped", "already has markers",
    skippedDelta: 1);
```

#### Change 2: Episode has intro only (lines ~300-304)
```csharp
// BEFORE:
if (hasIntro)
{
    episodesSkipped++;
    _logger.LogDebug("[FSA] SKIP (intro existente): {EpId}", epId);
}

// AFTER:
if (hasIntro)
{
    episodesSkipped++;
    _logger.LogDebug("[FSA] SKIP (intro existente): {EpId}", epId);
    
    // ADD: Update trace with skipped delta
    _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libTitle,
        plexSeries.RatingKey, plexSeries.Title,
        plexEp.RatingKey, plexEp.Title,
        plexEp.ParentIndex, plexEp.Index,
        "skipped", "intro exists, credits missing",
        skippedDelta: 1);
}
```

#### Change 3: File not found (lines ~323-331)
```csharp
// BEFORE:
if (string.IsNullOrEmpty(localPath) || !System.IO.File.Exists(localPath))
{
    _logger.LogWarning("[FSA] Arquivo não encontrado: {Path}", localPath ?? "null");
    if (!string.IsNullOrEmpty(jobId))
    {
        EnqueueEpisodeTrace(jobId, libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var l) ? l.Title : null,
            plexSeries.RatingKey, plexSeries.Title,
            plexEp.RatingKey, plexEp.Title,
            plexEp.ParentIndex, plexEp.Index,
            "skipped", "file not found");
    }
    continue;
}

// AFTER:
if (string.IsNullOrEmpty(localPath) || !System.IO.File.Exists(localPath))
{
    _logger.LogWarning("[FSA] Arquivo não encontrado: {Path}", localPath ?? "null");
    if (!string.IsNullOrEmpty(jobId))
    {
        EnqueueEpisodeTrace(jobId, libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var l) ? l.Title : null,
            plexSeries.RatingKey, plexSeries.Title,
            plexEp.RatingKey, plexEp.Title,
            plexEp.ParentIndex, plexEp.Index,
            "skipped", "file not found");
        
        // ADD: Update trace with skipped delta
        _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libraryDict.TryGetValue(libraryRatingKey, out var l2) ? l2.Title : null,
            plexSeries.RatingKey, plexSeries.Title,
            plexEp.RatingKey, plexEp.Title,
            plexEp.ParentIndex, plexEp.Index,
            "skipped", "file not found",
            skippedDelta: 1);
    }
    continue;
}
```

### 2. UnifiedSyncUseCase.cs

**Location**: `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs`

**Changes**: Add `skippedDelta: 1` to the skip trace update (around line 242).

```csharp
// BEFORE:
episodesSkipped++;
ScanJobs.UpdateTrace(jobId, "markers:episode", lib.Key, lib.Title,
    plexSerie.RatingKey, plexSerie.Title,
    plexEp.RatingKey, plexEp.Title,
    plexEp.ParentIndex, plexEp.Index,
    "skipped", skipReason);

// AFTER:
episodesSkipped++;
ScanJobs.UpdateTrace(jobId, "markers:episode", lib.Key, lib.Title,
    plexSerie.RatingKey, plexSerie.Title,
    plexEp.RatingKey, plexEp.Title,
    plexEp.ParentIndex, plexEp.Index,
    "skipped", skipReason,
    skippedDelta: 1);  // ADD THIS
```

## Data Flow

```
Episode skipped detected
        │
        ▼
Increment local counter (episodesSkipped++)
        │
        ▼
Call _scanJobs.UpdateTrace(..., skippedDelta: 1)
        │
        ▼
SyncTraceUpdater.UpdateTrace (fire-and-forget Task.Run)
        │
        ▼
IScanJobRepository.UpdateTraceAsync
        │
        ▼
SqliteScanJobRepository.UpdateTraceAsync:
  - SELECT current Skipped from DB
  - UPDATE ScanJob SET Skipped = current + 1, UpdatedAt = NOW()
        │
        ▼
SSE Stream (TraceEndpoints.cs):
  - Detects job.UpdatedAt changed
  - Sends trace object with updated job.Skipped
        │
        ▼
TraceView.vue receives SSE event
        │
        ▼
Updates trace.value = data
        │
        ▼
Counter card displays trace.skipped (line 415)
```

## Error Handling

- `SyncTraceUpdater.UpdateTrace` wraps call in `Task.Run` with try/catch - exceptions are ignored
- If DB update fails, sync continues unaffected (non-critical telemetry)
- No changes to error handling needed

## Performance

- Minimal overhead: Single DB UPDATE per skipped episode
- Fire-and-forget pattern doesn't block sync processing
- SQLite handles concurrent updates via `SqliteMarkerRepository.ExecuteWithRetry`

## Testing Strategy

1. **Manual E2E**: 
   - Start sync with library containing already-processed episodes
   - Observe "Ignorados" counter increment in real-time on Trace page
   - Verify "Processados" and "Erros" still work

2. **Unit Tests** (if applicable):
   - Mock `IScanJobRepository`, verify `UpdateTraceAsync` called with `skippedDelta: 1` for skip scenarios

## Rollback Plan

If issues arise:
1. Revert changes to `FileSystemAwareSyncUseCase.cs` and `UnifiedSyncUseCase.cs`
2. No DB migration needed (schema unchanged)
3. No frontend changes needed