# Tasks: Otimização de Performance do Sincronismo

## Tarefa 1: Bulk DB Queries — IMarkerRepository.GetAllByRatingKeysAsync

- [ ] 1.1 Adicionar `GetAllByRatingKeysAsync(IEnumerable<string> ratingKeys)` em `IMarkerRepository.cs`
- [ ] 1.2 Implementar em `SqliteMarkerRepository.cs` com chunks de 500 keys, Dapper auto-expansion (`@0, @1, @2...`)
- [ ] 1.3 Adicionar teste unitário para bulk query com >500 keys (borda de chunk)
- [ ] 1.4 Atualizar `LibraryScanUseCase.cs` para usar bulk query ao invés de N `ExistsAsync`
- [ ] 1.5 Atualizar `UnifiedSyncUseCase.cs` para usar bulk query (task 3.2)

## Tarefa 2: Otimizar Pipeline FFmpeg — Fast Path Capítulos

- [ ] 2.1 Adicionar lógica `HasIntroAndCredits` em `FfmpegMarkerDetector.cs`
- [ ] 2.2 Otimizar método `Detect()` para fast path quando capítulos têm intro + credits (return direto)
- [ ] 2.3 CRITICAL FIX: garantir que `durationMs` é calculado SEMPRE quando credits é null (last 15% check)
- [ ] 2.4 CRITICAL FIX: garantir que `silencedetect` roda quando falta intro OU falta credits
- [ ] 2.5 Adicionar telemetry tags corretas (`intro.source=chapter`, `credits.source=chapter`, `intro.source=silence`)
- [ ] 2.6 Atualizar `FfmpegMarkerDetectorTests.cs` para cobrir fast paths

## Tarefa 3: Bulk Plex API — Unificar Episódios por Seção

- [ ] 3.1 Atualizar `UnifiedSyncUseCase.cs` para usar `GetEpisodesAsync(sectionKey)` ao invés de `GetSeriesEpisodesAsync` por série
- [ ] 3.2 Filtrar episódios localmente por `ParentRatingKey`
- [ ] 3.3 Validar que `FileSystemAwareSyncUseCase.cs` já usa o padrão (confirmar)
- [ ] 3.4 Remover `GetEpisodesBatchedAsync` se existir (não necessário)

## Tarefa 4: Ativar WebSocket Listener com Feature Flag

- [ ] 4.1 Adicionar `USE_WEBSOCKET_SYNC` no `.env.example` com default `false`
- [ ] 4.2 Adicionar `WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES` no `.env.example` com default `60`
- [ ] 4.3 Adicionar env vars no `docker-compose.yml`
- [ ] 4.4 Validar `PlexWebSocketListener.cs` — adicionar validação de idade no delta sync
- [ ] 4.5 Garantir que default `false` mantém comportamento atual (full sync)

## Tarefa 5: File Hash Cache

- [ ] 5.1 Criar `IMarkerFileCache.cs` em `Domain/Ports/` (FilePath, LastSize, LastHash, LastMtime, LastDetected)
- [ ] 5.2 Criar `SqliteMarkerFileCache.cs` em `Infrastructure/Persistence/Repositories/`
- [ ] 5.3 Adicionar migration SQL para tabela `MarkerFileCache`
- [ ] 5.4 Implementar `ComputeFileHashAsync` (SHA256 primeiros 4KB)
- [ ] 5.5 Implementar `CleanupAsync` para remover entries expiradas
- [ ] 5.6 Integrar em `LibraryScanUseCase.cs` — skip ffprobe se cache hit
- [ ] 5.7 Garantir que `LastWriteTimeUtc.Ticks` é comparado, não apenas `LastSize`

## Tarefa 6: Integração, Testes e Validação

- [ ] 6.1 Rodar `dotnet build PlexAutoplay.slnx` — build limpo
- [ ] 6.2 Rodar `dotnet test` — todos testes passam
- [ ] 6.3 Rodar `dotnet format --verify-no-changes` — formatting limpo
- [ ] 6.4 Validar que `openspec validate sync-performance-optimization --strict` passa
- [ ] 6.5 Performance test manual: medir tempo de sync com nova implementação
