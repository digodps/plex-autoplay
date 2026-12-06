# Tasks: Otimização de Performance do Sincronismo

## Tarefa 1: Bulk DB Queries — IMarkerRepository.GetAllByRatingKeysAsync

- [x] 1.1 Adicionar `GetAllByRatingKeysAsync(IEnumerable<string> ratingKeys)` em `IMarkerRepository.cs`
- [x] 1.2 Implementar em `SqliteMarkerRepository.cs` com chunks de 500 keys, Dapper auto-expansion (`@0, @1, @2...`)
- [ ] 1.3 Adicionar teste unitário para bulk query com >500 keys (borda de chunk)
- [x] 1.4 Atualizar `LibraryScanUseCase.cs` para usar bulk query ao invés de N `ExistsAsync`
- [x] 1.5 Atualizar `UnifiedSyncUseCase.cs` para usar bulk query (task 3.2)

## Tarefa 2: Otimizar Pipeline FFmpeg — Fast Path Capítulos

- [x] 2.1 Adicionar lógica `HasIntroAndCredits` em `FfmpegMarkerDetector.cs`
- [x] 2.2 Otimizar método `Detect()` para fast path quando capítulos têm intro + credits (return direto)
- [x] 2.3 CRITICAL FIX: garantir que `durationMs` é calculado SEMPRE quando credits é null (last 15% check)
- [x] 2.4 CRITICAL FIX: garantir que `silencedetect` roda quando falta intro OU falta credits
- [x] 2.5 Adicionar telemetry tags corretas (`intro.source=chapter`, `credits.source=chapter`, `intro.source=silence`)
- [ ] 2.6 Atualizar `FfmpegMarkerDetectorTests.cs` para cobrir fast paths

## Tarefa 3: Bulk Plex API — Unificar Episódios por Seção

- [x] 3.1 Atualizar `UnifiedSyncUseCase.cs` para usar `GetEpisodesAsync(sectionKey)` ao invés de `GetSeriesEpisodesAsync` por série
- [x] 3.2 Filtrar episódios localmente por `ParentRatingKey`
- [ ] 3.3 Validar que `FileSystemAwareSyncUseCase.cs` já usa o padrão (confirmar)

## Tarefa 4: Ativar WebSocket Listener com Feature Flag

- [x] 4.1 Adicionar `USE_WEBSOCKET_SYNC` e `WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES` no `.env.example`
- [x] 4.2 Adicionar env vars no `docker-compose.yml`
- [x] 4.3 Adicionar validação de idade em `PlexWebSocketListener.cs` (enforce MAX_DELTA_AGE_MINUTES) — adicionar método `ShouldEnqueueDeltaAsync` que recebe o itemID e verifica se é recente
- [x] 4.4 Garantir que default `false` mantém comportamento atual (full sync)

## Tarefa 5: File Hash Cache

- [x] 5.1 Criar `IMarkerFileCache.cs` em `Domain/Ports/` (FilePath, LastSize, LastHash, LastMtimeTicks, LastDetected)
- [x] 5.2 Criar `SqliteMarkerFileCache.cs` em `Infrastructure/Persistence/Repositories/`
- [x] 5.3 Adicionar migration SQL para tabela `MarkerFileCache` (v50)
- [x] 5.4 Implementar `ComputeFileHashAsync` (SHA256 primeiros 4KB) em `FileHasher.cs` (Domain)
- [x] 5.5 Implementar `CleanupAsync` para remover entries expiradas (>24h)
- [x] 5.6 Integrar em `LibraryScanUseCase.cs` — adicionar IMarkerFileCache como dependency, skip ffprobe se cache hit
- [x] 5.7 Garantir que `LastWriteTimeUtc.Ticks` é comparado, não apenas `LastSize`

## Tarefa 6: UX — Exibir Duração do Sync

- [x] 6.1 Adicionar `durationSeconds` ao lastProcessing em `DashboardEndpoints.cs`
- [x] 6.2 Adicionar `durationSeconds` ao interface `LastProcessing` em `useSyncStatus.ts`
- [x] 6.3 Adicionar `formatDuration()` no `DashboardView.vue`
- [x] 6.4 Exibir duração no card de último processamento no `DashboardView.vue`

## Tarefa 7: UX — Toggle WebSocket na Settings

- [x] 7.1 Adicionar `WebSocketEnabled` em `IAppSettingsStore.cs` interface
- [x] 7.2 Adicionar propriedade + persistence em `SqliteAppSettingsStore.cs`
- [x] 7.3 Adicionar `websocketEnabled` no `SettingsEndpoints.cs` DTO
- [x] 7.4 Adicionar toggle no `SettingsView.vue` (aba Plex, dentro do card)
- [x] 7.5 Adicionar `websocketEnabled` ao payload de settings em `useApi.ts`
- [x] 7.6 Adicionar `websocketEnabled` no settings form em `SettingsView.vue`

## Tarefa 8: UX — Stale Logic vs WebSocket

- [x] 8.1 Carregar `websocketEnabled` no `DashboardView.vue` via `api.settings.get()`
- [x] 8.2 Desabilitar auto-sync stale check quando WebSocket ativo
- [x] 8.3 Reduzir poll interval para 15s quando WebSocket ativo (apenas monitorar)

## Tarefa 9: Integração, Testes e Validação

- [ ] 9.1 Rodar `dotnet build PlexAutoplay.slnx` — build limpo
- [ ] 9.2 Rodar `dotnet test` — todos testes passam
- [ ] 9.3 Rodar `dotnet format --verify-no-changes` — formatting limpo
- [ ] 9.4 Validar que `openspec validate sync-performance-optimization --strict` passa
- [ ] 9.5 Performance test manual: medir tempo de sync com nova implementação
- [ ] 9.6 Validar UX: toggle WebSocket funciona, duração exibida corretamente
