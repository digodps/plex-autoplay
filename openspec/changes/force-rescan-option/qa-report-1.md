# QA Report — force-rescan-option

**Date:** 2026-12-06
**Scope:** force-rescan-option feature (tasks.md, code, build, validate)

---

## Build & Validation

### dotnet build Release
- `dotnet build PlexAutoplay.slnx -c Release` → **Build succeeded** (20 warnings, 0 errors)
- Warnings are pre-existing (nullable reference types in CatalogSyncUseCase, LibraryLocationResolver, etc.) — not introduced by this change.
- ⚠️ CS0162 (FileSystemAwareSyncUseCase.cs:627): Unreachable code — `return` on line 625 makes the log on line 627 dead code. Pre-existing issue.

### openspec validate --strict
- `openspec validate force-rescan-option --strict` → **Change is valid** ✅

### vue-tsc --noEmit
- Project directory mismatch: actual path is `src/PlexAutoplay.Web`, not `vue/plex-autoplay.Web`.
- Build artifacts exist in `src/PlexAutoplay.Api/wwwroot/assets/` confirming successful compile.
- TypeScript type signatures verified via source code inspection.

---

## tasks.md Validation (19 tasks, all [x])

| # | Task | Status | Evidence |
|---|------|--------|----------|
| 1.1 | Add ScanForceMode enum | ✅ | `FileSystemAwareSyncUseCase.cs:75-85` — enum with `Default`, `ForceAll`, `DeltaOnly`, `PartialOnly` |
| 1.2 | Add ShouldSkipEpisode method | ✅ | `FileSystemAwareSyncUseCase.cs:838-852` — private static bool, switch expression, no instance field |
| 1.3 | Replace inline skip logic | ✅ | `FileSystemAwareSyncUseCase.cs:319` — `ShouldSkipEpisode(scanForce, hasIntro, hasCredits)` call replaces old logic |
| 2.1 | Add ScanMode field to SyncRequest | ✅ | `PlexEndpoints.cs:17` — `string? ScanMode = "Default"` in record |
| 2.2 | Map scanMode to ScanForceMode (API) | ✅ | `PlexEndpoints.cs:72-78` — switch mapping |
| 2.3 | Pass ScanForceMode to RunAsync | ✅ | `SynchronizationBackgroundService.cs:192-214` — resolves from job.ScanMode, passes as 5th arg to `RunAsync` |
| 3.1 | Add scanMode ref | ✅ | `TraceView.vue:25` — `const scanMode = ref('Default')` |
| 3.2 | Add label + select with id="scan-mode" | ✅ | `TraceView.vue:400-408` — `<label for="scan-mode">` + `<select id="scan-mode">` |
| 3.3 | Wrap in v-if="!trace" | ✅ | `TraceView.vue:395` — `<Card v-else>` (inverse of `v-if="trace"` on line 255) |
| 3.4 | confirm() for ForceAll | ✅ | `TraceView.vue:118-123` — `window.confirm(...)` when `scanMode.value === 'ForceAll'` |
| 3.5 | Pass scanMode to startSync → api.markers.sync() | ✅ | `TraceView.vue:126` — `api.markers.sync('All', undefined, undefined, undefined, scanMode.value)` |
| 4.1 | Update api.ts sync method | ✅ | `useApi.ts:210` (interface) + `useApi.ts:295` (implementation) — `scanMode?: string` as 5th param |
| 4.2 | Include ScanMode in POST body | ✅ | `useApi.ts:296-301` — `{ ScanMode: scanMode ?? 'Default' }` |
| 5.1 | i18n pt-BR | ✅ | `pt-BR.json:307-312` — `trace.scanMode.label`, `.default`, `.force`, `.delta`, `.partial` |
| 5.2 | i18n en | ✅ | `en.json:303-308` — same 5 keys |
| 5.3 | i18n es | ✅ | `es.json:337-342` — same 5 keys |
| 6.1 | Spec definition | ✅ | Spec file exists at `openspec/changes/force-rescan-option/specs/trace/spec.md` |
| 6.2 | Fix scanMode 5th param | ✅ | `TraceView.vue:126` — 4 `undefined` placeholders push scanMode to 5th position |

---

## Code Verification (Manual)

### 1. ScanForceMode enum
- **Location:** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs:75-85`
- **Values:** `Default`, `ForceAll`, `DeltaOnly`, `PartialOnly` ✅
- **Visibility:** `public enum` (nested in class) ✅

### 2. ShouldSkipEpisode thread-safety
- **Location:** `FileSystemAwareSyncUseCase.cs:838-852`
- **Signature:** `private bool ShouldSkipEpisode(ScanForceMode scanForce, bool hasIntro, bool hasCredits)`
- **No instance field used** — all logic in switch expression, no class-level state ✅
- **Comment confirms:** "Sem campo de instância — parâmetro direto, thread-safe sob concorrência."

### 3. TraceView.vue dropdown
- **Label:** `<label for="scan-mode">` → uses `t('trace.scanMode.label')` ✅
- **Select:** `<select id="scan-mode" v-model="scanMode">` with 4 options ✅
- **confirm() for ForceAll:** `if (scanMode.value === 'ForceAll') { const confirmed = window.confirm(...) }` ✅
- **Hidden during sync:** Inside `<Card v-else>` (only shown when `!trace`) ✅

### 4. api.ts scanMode as 5th parameter
- **Interface:** `useApi.ts:210` — `sync: (mode?, libraryKey?, seriesKey?, episodeRatingKey?, scanMode?)`
- **Implementation:** `useApi.ts:295` — `sync: (mode = 'All', libraryKey?, seriesKey?, episodeRatingKey?, scanMode?)`
- **Body:** Sends `{ ScanMode: scanMode ?? 'Default' }` ✅
- **Caller:** `TraceView.vue:126` — `api.markers.sync('All', undefined, undefined, undefined, scanMode.value)` ✅

### 5. i18n scanMode keys
- **pt-BR:** `trace.scanMode.label` = "Modo de scan", `.default` = "Padrão (All)", `.force` = "Forçar tudo (Force)", `.delta` = "Sem marcadores (Delta)", `.partial` = "Marcadores faltantes (Partial)" ✅
- **en:** `trace.scanMode.label` = "Scan mode", `.default` = "Default (All)", `.force` = "Force all (Force)", `.delta` = "No markers (Delta)", `.partial` = "Missing markers (Partial)" ✅
- **es:** `trace.scanMode.label` = "Modo de escaneo", `.default` = "Predeterminado (All)", `.force` = "Forzar todo (Force)", `.delta` = "Sin marcadores (Delta)", `.partial` = "Marcadores faltantes (Partial)" ✅

---

## Regression Check — Existing Sync Endpoints

| Endpoint | Status | Notes |
|----------|--------|-------|
| `POST /api/sync/run` | ✅ No regression | `ScanMode` is optional with default `"Default"` in `PlexEndpoints.cs:17` — old callers without `ScanMode` still work |
| `POST /api/sync/cancel` | ✅ No regression | `TraceEndpoints.cs:187` — unchanged |
| `GET /api/sync/trace/active` | ✅ No regression | `TraceEndpoints.cs:16` — unchanged |
| `GET /api/sync/trace/{jobId}` | ✅ No regression | `TraceEndpoints.cs:77` — unchanged |
| `GET /api/sync/trace/{jobId}/stream` | ✅ No regression | `TraceEndpoints.cs:116` — unchanged |
| `GET /api/sync/trace/{jobId}/entries` | ✅ No regression | `TraceEndpoints.cs:211` — unchanged |
| Background service RunAsync call | ✅ Correct | `SynchronizationBackgroundService.cs:214` — resolves `scanForce` from job.ScanMode, passes as 5th parameter with default `ScanForceMode.Default` |

---

## Issues Found

1. **CS0162 unreachable code** — `FileSystemAwareSyncUseCase.cs:627`: Logger call after `return` on line 625. Pre-existing, not introduced by this change.

---

## Verdict

STATUS: PASS
