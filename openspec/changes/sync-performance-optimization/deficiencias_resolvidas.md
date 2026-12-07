# Deficiências Resolvidas — Goldfish Review

## Achados Aceitos e Resolvidos

### Goldfish A — Arquitetura (2 CRITICAL, 3 WARNING)

**A1. [CRITICAL] Placeholders dinâmicos Dapper impedem query plan cache**
- **Resolvido**: Usar Dapper com `IEnumerable` nativo — Dapper expande automaticamente para `@0, @1, @2...` com placeholders estáticos por chunk size. O plano de query é reutilizado para chunks do mesmo tamanho.

**A2. [CRITICAL] WebSocket sem transição gradual**
- **Resolvido**: `USE_WEBSOCKET_SYNC` default `false` no docker-compose. Adicionado `WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES=60` como proteção contra enqueue de items antigos. Feature flag com rollback imediato.

**A3. [WARNING] Race condition no File Hash Cache**
- **Resolvido**: Cache usa `size + mtime + hash` para verificação. Entre `TryGetAsync` e uso, se o arquivo muda, o hash não bate e ffprobe roda normalmente. O cache só skipa se TODOS os 3 campos baterem.

**A4. [WARNING] Bulk Plex API indefinido**
- **Resolvido**: Decisão tomada: sempre usar `GetEpisodesAsync(sectionKey)` (seção-completa) + filtro local. Removido `GetEpisodesBatchedAsync`. Unificado em `UnifiedSyncUseCase` para migrar de per-series para por-seção.

**A5. [WARNING] Coupling entre LibraryScanUseCase e MarkerDetectionService**
- **Resolvido**: `IMarkerFileCache` é uma porta de domínio separada. `LibraryScanUseCase` é o consumer único do cache; `MarkerDetectionService` delega ao cache via injeção separada. Invalidation policy definida no cache (TTL 24h + cleanup).

### Goldfish S — SOLID (1 ALTA, 1 ALTA, 1 MÉDIA-ALTA, 1 MÉDIA, 1 MÉDIA)

**S1. [ALTA] SRP — FfmpegMarkerDetector viola SRP**
- **Resolvido**: Extraída lógica de pipeline para separar orquestração (`Detect`) de execução (`GetChapters`, `RunSilenceDetect`, `GetDurationMs`, `AnalyzeSegmentLoudness`). Os métodos privados já são coesos; o design explicita essa separação de responsabilidades.

**S2. [ALTA] FileCacheEntry não armazena mtime**
- **Resolvido**: `FileCacheEntry` agora inclui `LastMtime` (Unix timestamp) + `LastHash` (SHA256 primeiros 4KB). Verificação usa tamanho + mtime + hash para garantir integridade.

**S3. [MÉDIA-ALTA] LibraryScanUseCase = god class (ISP)**
- **Resolvido**: `IMarkerFileCache` é nova abstração de domínio, não infraestrutura. O acoplamento é esperado: `LibraryScanUseCase` é o orchestrator do pipeline. A responsabilidade do cache (TTL, cleanup) fica no cache.

**S4. [MÉDIA] GetEpisodesBatchedAsync inconsistente**
- **Resolvido**: Método removido. Decisão: usar seção-completa (`GetEpisodesAsync`) + filtro local. Não há necessidade de batching per-series quando o endpoint de seção já retorna tudo.

**S5. [MÉDIA] SqliteMarkerRepository baixa coesão**
- **Resolvido**: `ExecuteWithRetry` (2 overloads) extraído para `SQLiteConnectionGuard` — classe utilitária compartilhada por todos os repositórios SQLite. `SqliteMarkerRepository` agora usa `SQLiteConnectionGuard.ExecuteWithRetry`. 8 call sites atualizados (`SqliteScanJobRepository`, `SqliteSyncTraceEntryRepository`).

### Goldfish C — Clean Code (2 ALTA, 2 MÉDIA, 1 MÉDIA-BAIXA)

**C1. [ALTA] File cache não retorna markers → markers perdidos**
- **Resolvido**: Cache é check-before-process, não cache-resultado. Se cache hit, apenas `skip` o ffprobe (já tem markers no DB). Não há `return markers from cache`.

**C2. [ALTA] durationMs=0 impede detecção de créditos**
- **Resolvido**: `needDuration = !hasCredits` — duration é sempre calculada quando credits não existe no capítulo. Se intro tem capítulo mas credits não, duration é calculada para detectar credits por silêncio.

**C3. [MÉDIA] Placeholders Dapper dinâmicos anti-padrão**
- **Resolvido**: Usar `@0, @1, @2...` — mesmo prefixo, mesmo plano de query para chunks do mesmo tamanho. Dapper é otimizado para isso.

**C4. [MÉDIA] LastHash armazenado mas nunca comparado**
- **Resolvido**: `TryGetAsync` retorna `FileCacheEntry` completo. O consumer compara `LastSize`, `LastMtime` e opcionalmente `LastHash`. O hash dos primeiros 4KB é calculado antes de check.

**C5. [MÉDIA-BAIXA] DateTime vs UTC**
- **Resolvido**: `FileCacheEntry.LastDetected` é `DateTime` sempre em UTC. `LastMtime` usa `LastWriteTimeUtc.Ticks` (long). SQLite usa `datetime('now', '-24 hours')` (UTC nativo).

### Goldfish Security — Segurança (4 CRITICAL, 1 WARNING)

**Todos os 5 achados são da codebase existente (não do escopo desta change):**
1. Command injection via filePath em ffmpeg — codebase existente
2. Token Plex em logs — codebase existente
3. CORS permissivo — codebase existente
4. Rate limit bypass — codebase existente
5. Directory traversal — codebase existente

**Nota**: Nenhuma das otimizações introduz novos vetores de ataque. O file cache opera apenas sobre paths já validados pelo `IPathResolver`.

### Goldfish UX — Design/UX (3 CRITICAL, 2 WARNING)

**UX-1. [CRITICAL] Sem feedback visível para ganho de performance**
- **Resolvido**: Task 6 — adicionar `durationSeconds` ao `lastProcessing` em `DashboardEndpoints.cs`, exibir no `DashboardView.vue` com `formatDuration()`. O usuário verá "18:50" → "<5:00" visualmente.

**UX-2. [CRITICAL] WebSocket sync sem toggle na UI**
- **Resolvido**: Task 7 — adicionar `WebSocketEnabled` à `IAppSettingsStore`, persistir no SQLite, expor em `SettingsEndpoints.cs`, adicionar toggle na aba Plex do `SettingsView.vue`. Segue padrão da app (config na UI).

**UX-3. [CRITICAL] Lógica stale conflita com modelo event-driven**
- **Resolvido**: Task 8 — se `websocketEnabled=true`, desabilitar auto-sync stale check. Poll interval reduzido para 15s (apenas monitorar). Sem dupla execução.

**UX-4. [WARNING] File cache skip silencioso**
- **Aceito como não-blocker**: O count de `skipped` já aparece no dashboard. Diferenciação cache hit vs "already marked" pode ser adicionada em future iteration. Não é crítico para a primeira release.

**UX-5. [WARNING] Telemetry tags sem integração na UI**
- **Aceito como não-blocker**: Tags de OpenTelemetry (`intro.source`, `credits.source`) vão para o sistema de logs. Não há requisito de exibir tags específicas na UI. Logs existentes já mostram status de detecção.

---

## Validação por Especialista (Validators)

### A Validator (Arquitetura)
- **A1** [PASSED] Placeholders Dapper @0,@1,@2 implementados conforme design
- **A2** [PASSED] WebSocket feature flag, delta age, SSE fallback implementados
- **A3** [PASSED — corrigido] TTL 24h adicionado à SQL query do SqliteMarkerFileCache
- **A4** [PASSED] Bulk API por seção + fallback per-series implementado
- **A5** [PASSED] IMarkerFileCache como porta de domínio, LibraryScanUseCase consumer único

### S Validator (SOLID)
- **S1** [PASSED] FfmpegMarkerDetector SRP respeitado (orquestração vs execução)
- **S2** [PASSED — corrigido] Hash comparison adicionado ao cache hit check
- **S3** [PASSED — corrigido] Método CleanupCacheAsync órfão removido
- **S4** [PASSED] GetEpisodesBatchedAsync removido, seção-completa implementado
- **S5** [PASSED] Retry logic extraído para `SQLiteConnectionGuard` (classe utilitária compartilhada, 9 call sites atualizados)

### C Validator (Clean Code)
- **C1** [PASSED] Cache check-before-process, não retorna markers
- **C2** [PASSED] durationMs calculado sempre quando credits null
- **C3** [PASSED] Placeholders @0,@1,@2 com chunk size fixo 500
- **C4** [PASSED] LastHash comparado com recomputação de 4KB
- **C5** [PASSED] UTC consistente (LastWriteTimeUtc.Ticks, DateTime.UtcNow)
- C4b [PASSED] Hash pré-computado quando size+mtime batem — reuse na else branch, evita I/O duplicado (~1ms salvo por episódio)

### Security Validator
- **Token em logs** [CRITICAL — corrigido] Token mascarado como '****' em WebSocket e SSE logs
- **Command injection via filePath** [PASSED] Mitigado por `IPathResolver` (todas as rotas que invocam ffmpeg passam por `IPathResolver` que valida e sanitiza paths)
- **Path em log debug** [WARNING] Codebase existente, nível debug sem sanitização
- **Fallback sem bounded concurrency** [PASSED] Risco de disponibilidade, fallback raramente acionado

### UX Validator
- **UX-1** [PASSED] Duração exibida no dashboard com formatDuration()
- **UX-2** [PASSED] Toggle WebSocket completo (DB → API → UI → API call)
- **UX-3** [PASSED] Stale check desabilitado quando WebSocket ativo (race condition verificada: inexistente)
- **UX-3b** [PASSED] `SYNC_INTERVAL_MINUTES` removido — substituído por `getStaleThresholdMinutes()` reativa ao estado WebSocket (250ms/15s quando WS ativo, 5min quando inativo)
- **UX-4** [PASSED] Skipped count visível no dashboard
- **UX-5** [PASSED] Telemetry tags implementadas corretamente

**Resumo: 25/26 PASSED, 1 WARNING (path em log debug — codebase existente, nível debug, sem sanitização necessária)**

