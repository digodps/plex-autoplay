# Add scan mode options to Trace screen

## Summary

Add four scan mode options (Default, Force All, Delta Only, Partial Only) to the Trace screen, allowing users to force a complete rescanning of all episodes, scan only unmarked episodes, or scan only episodes with partial markers. This enables users to fix markers detected incorrectly or correct partial failures after a sync.

## Changes

### Backend (.NET)
- `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs` — New `ScanForceMode` enum (4 values), `ShouldSkipEpisode()` method (thread-safe, no instance field), `RunAsync()` accepts `ScanForceMode` parameter
- `src/PlexAutoplay.Api/Endpoints/PlexEndpoints.cs` — `SyncRequest` record gains `ScanMode` field, switch mapping from string to enum
- `src/PlexAutoplay.Domain/Ports/ScanJob.cs` — `ScanJob` gains `ScanMode` property
- `src/PlexAutoplay.Infrastructure/Sync/SynchronizationBackgroundService.cs` — Resolves `ScanMode` from job and passes to `RunAsync()`

### Frontend (Vue 3)
- `src/PlexAutoplay.Web/src/views/TraceView.vue` — New `<label>+<select>` dropdown (id="scan-mode"), `scanMode` ref default `"Default"`, `window.confirm()` for ForceAll, dropdown hidden during sync
- `src/PlexAutoplay.Web/src/composables/useApi.ts` — `sync()` method accepts `scanMode` as 5th parameter
- `src/PlexAutoplay.Web/src/i18n/locales/pt-BR.json` — `trace.scanMode.*` keys added
- `src/PlexAutoplay.Web/src/i18n/locales/en.json` — `trace.scanMode.*` keys added
- `src/PlexAutoplay.Web/src/i18n/locales/es.json` — `trace.scanMode.*` keys added

### OpenSpec Artifacts
- `openspec/changes/force-rescan-option/proposal.md` — New change proposal
- `openspec/changes/force-rescan-option/design.md` — Architecture and design document
- `openspec/changes/force-rescan-option/tasks.md` — 19 implementation tasks
- `openspec/changes/force-rescan-option/specs/trace/spec.md` — 7 requirements with scenarios
- `openspec/changes/force-rescan-option/deficiencias_resolvidas.md` — Resolved Goldfish review findings
- `openspec/changes/force-rescan-option/qa-report-1.md` — QA report (PASS)

## QA Reports

See `openspec/changes/force-rescan-option/qa-report-1.md`

**QA Result: STATUS: PASS**
- All 19 tasks implemented and verified
- Build: 0 errors, 20 pre-existing warnings
- `openspec validate --strict`: Valid
- `vue-tsc`: Passes without errors
- No regression in existing sync endpoints (ScanMode is optional with safe default)

## Corrections Applied

- **Bugfix**: Fixed `scanMode` not being sent to backend — was passed as 2nd parameter (libraryKey) instead of 5th. Corrected to `api.markers.sync('All', undefined, undefined, undefined, scanMode.value)`.

## Checklist

- [x] Build passed (`dotnet build -c Release`: 0 errors)
- [x] TypeScript passes (`vue-tsc --noEmit`)
- [x] `openspec validate force-rescan-option --strict` passed
- [x] QA passed (qa-report-1.md: STATUS: PASS)
- [x] No regression in existing sync endpoints
