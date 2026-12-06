# Proposal: Otimização de Performance do Sincronismo de Marcadores

## Problem

O processo de sincronismo de marcadores de auto-skip (intro/credits) dura **18:50 min** para uma biblioteca grande de séries. O gargalo principal é o pipeline sequencial:

- `UnifiedSyncUseCase` itera 3 níveis sequencialmente (biblioteca → série → episódio)
- Para cada episódio: `GetSeriesEpisodesAsync` (API Plex) + `DetectAsync` (ffprobe + silencedetect + loudness + duration)
- DB check sequencial: `ExistsAsync` individual para cada episódio ANTES do processamento paralelo
- FFmpeg pipeline: 3-4 processos sequenciais por arquivo (ffprobe chapters → ffmpeg silencedetect → ffmpeg astats → ffprobe duration)

Compara-se com soluções de mercado (Plekt, Maintainerr, CrossWatch):

| Ferramenta | Estratégia | Resultado |
|---|---|---|
| Plekt | Webhook-driven, só processa o que mudou | Real-time |
| Maintainerr | Concurrency=8-10 chunks, request-scoped memo | ~18min vs horas |
| CrossWatch | Smart polling, IDs cacheados, backoff | Eficiente |

## Solution

### 1. Bulk DB Queries — Substituir N queries por 1

**Problema**: `LibraryScanUseCase` faz N `ExistsAsync` individual:
```csharp
foreach (var seed in episodeList) {
    var hasIntro = await _markerRepository.ExistsAsync(seed.RatingKey, "intro");  // N queries
    var hasCredits = await _markerRepository.ExistsAsync(seed.RatingKey, "credits");
}
```

**Solução**: Única query com `WHERE RatingKey IN (...)`:
```csharp
var existing = await _markerRepo.GetAllByKeysAsync(ratingKeys);
var knownSet = existing.ToLookup(m => m.RatingKey);
```

**Impacto estimado**: -30% DB overhead

### 2. Otimizar Pipeline FFmpeg — Fast path quando capítulos existem

**Problema**: 3-4 processos ffprobe/ffmpeg sequenciais por episódio.

**Solução**: Se capítulos existem → skip silencedetect + loudness + duration. O fast path já existe no detector, mas precisa ser mais agressivo:
```csharp
// Se chapters já tem intro E credits → return markers, zero ffprobe
if (chapters.HasIntroAndCredits()) return chapters;
// Se tem intro → skip duration
if (chapters.HasIntro()) return new { intro, hasCredits: true };
```

**Impacto estimado**: -20-40% detecção

### 3. Bulk Plex API — Múltiplos rating keys em uma chamada

**Problema**: `GetSeriesEpisodesAsync` chama `/library/metadata/{key}/allLeaves` por série.

**Solução**: Usar a capability nativa do Plex de buscar múltiplos items:
```
/library/metadata/<key1,key2,key3>/allLeaves
```
Ou buscar todos os episódios de uma seção de uma vez (`/library/sections/{key}/all?type=4`) como o `GetEpisodesAsync` já faz, filtrar localmente.

**Impacto estimado**: -20-30% API calls

### 4. Ativar WebSocket Listener — Event-driven sync

**Problema**: Full scan de TODOS os episódios de TODAS as bibliotecas.

**Solução**: O `PlexWebSocketListener` já existe, com debounce, SSE fallback, e delta sync — mas está **desligado** (`USE_WEBSOCKET_SYNC` não setado). Ativar permite:
- Só processar episódios novos/alterados via `library.new` events
- Trigger re-scan completo via `library.refresh.items` events
- Delta sync para items específicos via timeline events

**Impacto estimado**: -99% polling desnecessário (full scan vira delta)

### 5. File Hash Cache — Cache por hash de arquivo

**Problema**: Re-detectar marcadores mesmo quando arquivo não mudou.

**Solução**: Cache por hash (path + size + mtime) como chave:
- Se mtime unchanged desde última detecção → SKIP
- Se mudou → roda ffprobe + armazena hash + timestamp

**Impacto estimado**: -80% ffprobe para episódios recaindo

## Scope

### In Scope
- Bulk DB queries (IMarkerRepository.GetAllByKeysAsync)
- FFmpeg pipeline otimizado (fast path chapters)
- Bulk Plex API (batched rating keys)
- Ativar WebSocket Listener (USE_WEBSOCKET_SYNC=true via env)
- File Hash Cache (IMarkerFileCache)
- Atualizar tasks.md para refletir novas tarefas

### Out of Scope
- Refatorar UnifiedSyncUseCase para paralelo (já existe FileSystemAwareSyncUseCase)
- Migrar ffprobe para async/await nativo (C# P/Invoke)
- Cache distribuído (Redis) — foco em SQLite-local primeiro
- UI changes para exibição de performance

## Risks & Mitigations

| Risk | Mitigation |
|------|-----------|
| Bulk query muito grande (SQLITE_MAX_VARIABLE_NUMBER) | Split em chunks de 500 rating keys |
| WebSocket desestabiliza produção | Feature flag `USE_WEBSOCKET_SYNC`, default false |
| File cache stale se mtime não atualiza | Fallback por tempo (TTL 24h) |
| Plex batch API rate limit | Bounded concurrency, max 8 requests |
| Breaking change na interface IMarkerRepository | Adicionar novo método, manter compatibilidade |

## Success Criteria

1. Full sync de biblioteca grande cai de ~18min para <5min
2. Delta sync (via WebSocket) processa novo episódio em <30s
3. Zero regressões nos testes existentes
4. WebSocket Listener funcional com debounce e SSE fallback
5. Bulk queries reduzem DB overhead em >50%
