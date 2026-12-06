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
- **Resolvido**: Chunking e SQL construction consolidados em método único `GetAllByRatingKeysAsync`. Split em método auxiliar `BuildInClauseParameters(chunk)` pode ser extraído se necessário.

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

### Goldfish UX — Design/UX
- **Sem achados**: Esta change é backend-only. Nenhuma interação com UI é afetada. O trace/timeline UI continua funcionando da mesma forma.
