# Spec: Skipped Counter Real-time Update

## Overview

Ensure the "Skipped" (Ignorados) counter on the Trace page updates in real-time during synchronization, matching the behavior of "Processed" and "Errors" counters.

## Context

- **Trace page**: `src/PlexAutoplay.Web/src/views/TraceView.vue` (lines 405-417)
- **SSE endpoint**: `/api/sync/trace/{jobId}/stream` in `TraceEndpoints.cs`
- **Sync logic**: `FileSystemAwareSyncUseCase.cs` and `UnifiedSyncUseCase.cs`
- **Trace update helper**: `SyncTraceUpdater.UpdateTrace` extension method

## Current Behavior

| Counter | Real-time Update | Mechanism |
|---------|------------------|-----------|
| Processados | ✅ Sim | `processedDelta: 1` on episode completion |
| Erros | ✅ Sim | `errorsDelta: 1` on episode error |
| Ignorados | ❌ Não | Contador local incrementado mas sem `skippedDelta` |

## Required Behavior

When an episode is skipped during sync, the `ScanJob.Skipped` counter must be incremented in real-time via the trace update mechanism, so the SSE stream reflects the change immediately.

### Skip Scenarios (FileSystemAwareSyncUseCase)

1. **Episode already has both markers (intro + credits)** - Line ~288
   - Currently: `episodesSkipped++` only
   - Required: Add `skippedDelta: 1` to `UpdateTrace` call

2. **Episode has intro but missing credits** - Line ~302
   - Currently: `episodesSkipped++` only
   - Required: Add `skippedDelta: 1` to `UpdateTrace` call

3. **Episode file not found on disk** - Line ~329
   - Currently: `EnqueueEpisodeTrace` with status "skipped" but no delta
   - Required: Add `skippedDelta: 1` to `UpdateTrace` call

### Skip Scenarios (UnifiedSyncUseCase)

4. **Episode skipped for any reason** - Line ~242
   - Currently: `episodesSkipped++` only
   - Required: Add `skippedDelta: 1` to `UpdateTrace` call

## API Contract

### TraceEndpoints.cs - SSE Stream

No changes required. The stream already reads `job.Skipped` from the database and includes it in the trace object sent via SSE.

### SyncTraceUpdater.UpdateTrace

Already supports `skippedDelta` parameter. No changes required.

### IScanJobRepository.UpdateTraceAsync

Already supports `skippedDelta` parameter. No changes required.

### SqliteScanJobRepository.UpdateTraceAsync

Already implements `skippedDelta` correctly (line 215). No changes required.

## Implementation Requirements

### FileSystemAwareSyncUseCase.cs

Add `skippedDelta: 1` to the following `UpdateTrace` calls:

1. **Line ~288-295** (episode already has markers):
   ```csharp
   _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libTitle,
       plexSeries.RatingKey, plexSeries.Title,
       plexEp.RatingKey, plexEp.Title,
       plexEp.ParentIndex, plexEp.Index,
       "skipped", "already has markers",
       skippedDelta: 1);  // ADD THIS
   ```

2. **Line ~302-304** (episode has intro only):
   ```csharp
   // After episodesSkipped++
   _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libTitle,
       plexSeries.RatingKey, plexSeries.Title,
       plexEp.RatingKey, plexEp.Title,
       plexEp.ParentIndex, plexEp.Index,
       "skipped", "intro exists, credits missing",
       skippedDelta: 1);  // ADD THIS
   ```

3. **Line ~323-331** (file not found):
   ```csharp
   _scanJobs.UpdateTrace(jobId, "catalog:series", libraryRatingKey, libTitle,
       plexSeries.RatingKey, plexSeries.Title,
       plexEp.RatingKey, plexEp.Title,
       plexEp.ParentIndex, plexEp.Index,
       "skipped", "file not found",
       skippedDelta: 1);  // ADD THIS
   ```

### UnifiedSyncUseCase.cs

Add `skippedDelta: 1` to the `UpdateTrace` call at line ~242:

```csharp
_scanJobs.UpdateTrace(jobId, "markers:episode", lib.Key, lib.Title,
    plexSerie.RatingKey, plexSerie.Title,
    plexEp.RatingKey, plexEp.Title,
    plexEp.ParentIndex, plexEp.Index,
    "skipped", "reason",
    skippedDelta: 1);  // ADD THIS
```

## Acceptance Criteria

1. **Real-time update**: Start a sync, observe Trace page. When episodes are skipped, "Ignorados" counter increments immediately.
2. **No regression**: "Processados" and "Erros" counters continue working as before.
3. **All sync modes**: Works for All, Library, Series, Episode sync modes.
4. **Both use cases**: Works for both FileSystemAwareSyncUseCase and UnifiedSyncUseCase.

## Testing

- Manual: Start sync with library that has episodes already processed. Verify "Ignorados" increments in real-time.
- Unit: Verify `UpdateTraceAsync` is called with `skippedDelta: 1` for skip scenarios.