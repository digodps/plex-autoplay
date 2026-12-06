# Tasks: force-rescan-option

## 1. Backend — ScanForceMode enum e skip logic

- [x] 1.1 Add `ScanForceMode` enum (`Default`, `ForceAll`, `DeltaOnly`, `PartialOnly`) in `FileSystemAwareSyncUseCase.cs`
- [x] 1.2 Add `ShouldSkipEpisode(ScanForceMode scanForce, bool hasIntro, bool hasCredits)` method with switch expression — no instance field, thread-safe
- [x] 1.3 Replace inline skip logic (lines ~299-340) with calls to `ShouldSkipEpisode(scanForce, hasIntro, hasCredits)`

## 2. Backend — API endpoint extension

- [x] 2.1 Add `ScanMode` field to `SyncRequest` record in `PlexEndpoints.cs` (string? default "Default")
- [x] 2.2 Add scanMode-to-ScanForceMode mapping in `POST /api/sync/run` handler with switch
- [x] 2.3 Pass resolved `ScanForceMode` to `FileSystemAwareSyncUseCase.RunAsync()` as optional parameter

## 3. Frontend — TraceView.vue scan mode dropdown

- [x] 3.1 Add `scanMode` ref with default value `"Default"` in `TraceView.vue`
- [x] 3.2 Add `<label>` + `<select>` dropdown with `id="scan-mode"` above sync area
- [x] 3.3 Wrap dropdown in `<div v-if="!trace">` (hide when sync is running)
- [x] 3.4 Add `confirm()` before starting sync when `scanMode === 'ForceAll'`
- [x] 3.5 Pass `scanMode` to `startSync()` → `api.markers.sync()` call

## 4. Frontend — API integration

- [x] 4.1 Update `api.ts` sync method to accept `scanMode` parameter
- [x] 4.2 Include `ScanMode` in POST body sent to `/api/sync/run`, fallback to `'Default'`

## 5. Frontend — i18n

- [x] 5.1 Add scan mode labels to `pt-BR.json`
- [x] 5.2 Add scan mode labels to `en.json`
- [x] 5.3 Add scan mode labels to `es.json`

## 6. Spec definition

- [x] 6.1 Create `openspec/changes/force-rescan-option/specs/trace/spec.md` (already created)
- [x] 6.2 CRITICAL: Fix `api.markers.sync()` call in `TraceView.vue` — pass `scanMode` as 5th parameter, not 2nd (was being passed as `libraryKey`, causing all scans to run in Default mode)
