# Tasks

## 1. FileSystemAwareSyncUseCase - Add skippedDelta for skip scenarios

- [x] 1.1 Add `skippedDelta: 1` to UpdateTrace call when episode already has both markers (lines ~288-295)
  - Verify: Check `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs` line ~290 has `skippedDelta: 1`

- [x] 1.2 Add `skippedDelta: 1` to UpdateTrace call when episode has intro but missing credits (lines ~300-304)
  - Verify: Check `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs` line ~305 has `skippedDelta: 1`

- [x] 1.3 Add `skippedDelta: 1` to UpdateTrace call when episode file not found (lines ~323-331)
  - Verify: Check `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs` line ~335 has `skippedDelta: 1`

## 2. UnifiedSyncUseCase - Add skippedDelta for skip scenarios

- [x] 2.1 Add `skippedDelta: 1` to UpdateTrace call when episode is skipped (line ~242)
  - Verify: Check `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs` line ~245 has `skippedDelta: 1`

## 3. Build Verification

- [x] 3.1 Build .NET solution to verify no compilation errors
  - Command: `dotnet build PlexAutoplay.slnx -c Release`
  - Verify: Build succeeds with no errors

## 4. Manual E2E Verification

- [x] 4.1 Start application and navigate to Trace page
  - Command: `./scripts/build.sh` (build + deploy)
  - Verify: Application starts, Trace page accessible at `/trace`

- [ ] 4.2 Trigger sync with library containing already-processed episodes
  - Action: Click "Nova Sincronização" on Trace page
  - Verify: "Ignorados" counter increments in real-time as episodes are skipped

- [ ] 4.3 Verify "Processados" and "Erros" counters still work
  - Action: Sync library with new episodes (should show "Processados" incrementing)
  - Action: Sync library with some error conditions (should show "Erros" incrementing)
  - Verify: Both counters update in real-time as before

## 5. Code Quality

- [x] 5.1 Run lint/format checks
  - Command: `dotnet format --verify-no-changes` (or equivalent)
  - Verify: No formatting issues (fixed in FileSystemAwareSyncUseCase.cs)

## Workflow follow-up

- [ ] Run QA validation
- [ ] Archive change after review requirements satisfied
- [ ] Verify archived result