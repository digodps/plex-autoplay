# Design

## Context

O `FileSystemAwareSyncUseCase.RunAsync()` processa sincronização de marcadores sequencialmente, com 4 gargalos principais:
1. **N+1 queries DB** — `ExistsAsync("intro")` + `ExistsAsync("credits")` por episódio
2. **Writes redundantes** — biblioteca/série upsertadas por episódio (12+ vezes por série)
3. **O(n) library lookup** — `FirstOrDefault` na lista de bibliotecas por episódio
4. **N chamadas API Plex** — `GetSeriesEpisodesAsync` uma vez por série

O SQLite já está em WAL mode (já mitigando conflitos de write concorrente). A interface `IMarkerRepository` já tem `GetRatingKeysWithMarkersAsync()` usado no `UnifiedSyncUseCase`, mas não no FSA.

## Goals / Non-Goals

**Goals:**
- Eliminar 2000+ queries DB individuais por bulk loading
- Eliminar writes redundantes de biblioteca/série
- O(1) library lookup via Dictionary
- Paralelismo controlado para detecção FFmpeg (maior gargalo)
- Graceful degradation: fallback para código existente em qualquer falha

**Non-Goals:**
- Mudança de schema de banco
- Cache de longo prazo ( Redis, arquivo, etc.)
- Parallelismo para matching de títulos (CPU-bound, low benefit)
- Cache de respostas Plex API (tudo já é fetched por sessão de sync)
- Migrate de `FileSystemAwareSyncUseCase` para novo uso case (preservar compatibilidade)

## Decisions

### D1: Bulk marker cache via HashSet<(RatingKey, Kind)>

**Decisão**: Pré-carregar todos os marcadores existentes num `HashSet<(string, string)>` em memória antes do loop de episódios.

**Rationale**:
- `UnifiedSyncUseCase` já usa `GetRatingKeysWithMarkersAsync()` — mesmo padrão pode ser replicado
- HashSet com O(1) lookup elimina 2000+ queries individuais
- Memória: ~1000 episódios × 2 marcadores = 2000 tuples ≈ 80KB — irrelevante

**Alternativas consideradas**:
- Bulk query no repository: `GetAllExistingMarkersAsync()` retorna `List<(string, string)>` → precisa converter para HashSet internamente
- Query por biblioteca: `GetExistingMarkerKindAsync(RatingKey)` retorna ambas intro/credits em uma query → menos queries mas ainda O(n) series

**Escolhido**: HashSet em memória porque é zero custo extra no repository (reusa `GetRatingKeysWithMarkersAsync` existente).

### D2: Library/series upsert once per series

**Decisão**: Mover `UpsertAsync` da biblioteca e série para antes do loop de episódios, com um `HashSet<string>` de já-persistidos por série.

**Rationale**:
- Atual: linha 189-228 do FileSystemAwareSyncUseCase — biblioteca e série upsertadas DENTRO do loop de episódios
- Para uma série com 12 episódios = 12 writes redundantes de biblioteca + 12 de série
- Novo: biblioteca upsertada 1 vez por série, série upsertada 1 vez por série

**Implementação**:
```csharp
// Antes do loop de episódios, dentro do loop de séries:
var knownLibraries = new HashSet<string>();
var knownSeries = new HashSet<string>();

foreach (var diskEp in scan.EpisodePaths) {
    // Library persist
    if (!knownLibraries.Contains(libraryRatingKey)) {
        await _libraryRepo.UpsertAsync(...);
        knownLibraries.Add(libraryRatingKey);
    }
    // Series persist
    if (!knownSeries.Contains(plexSeries.RatingKey)) {
        await _seriesRepo.UpsertAsync(...);
        knownSeries.Add(plexSeries.RatingKey);
    }
}
```

### D3: Dictionary<string, PlexLibraryDto> para library lookup

**Decisão**: Construir um Dictionary das bibliotecas SHOW uma vez, substituindo `showLibraries.FirstOrDefault(l => l.Key == key)`.

**Rationale**:
- `FirstOrDefault` é O(n) — executado ~1000+ vezes (uma por episódio)
- Dictionary é O(1)
- Memória: ~10 bibliotecas × 200 bytes ≈ 2KB — irrelevante

### D4: Parallel.ForEachAsync para detecção de marcadores

**Decisão**: Usar `Parallel.ForEachAsync` com `MaxDegreeOfParallelism = Environment.ProcessorCount` para o bloco `Detect(localPath)`.

**Rationale**:
- `LibraryScanUseCase` já faz isso corretamente (linhas 140-170)
- FFmpeg é CPU-bound — paralelismo dá speedup proporcional ao número de cores
- SQLite WAL mode já suporta múltiplos readers e um writer — detectores são readers, writes são sequenciais

**Implementação**:
```csharp
var parallelOptions = new ParallelOptions {
    MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount),
    CancellationToken = ct
};

await Parallel.ForEachAsync(processableEpisodes, parallelOptions, async (ep, token) => {
    var markers = _markerDetector.Detect(localPath).ToList();
    // ... insert markers (serialized via transaction)
});
```

**Risks**:
- Race conditions em `ExistsAsync` + `AddAsync` — mitigado com retry e `SQLITE_BUSY` handling
- Writes concorrentes ao SQLite — mitigado com WAL mode + serialize writes num único thread via semaphore

### D5: Batch episode fetch via GetEpisodesAsync(sectionKey)

**Decisão**: Tentar `GetEpisodesAsync(sectionKey)` primeiro, fazer fallback para `GetSeriesEpisodesAsync` por série em caso de falha.

**Rationale**:
- Uma chamada API Plex para 50 séries vs 50 chamadas — ~50x redução
- O endpoint `/library/sections/{key}/allLeaves` retorna todos os episódios da biblioteca
- Fallback garante backward compatibility

**Implementação**:
```csharp
var episodesResult = await _plexClient.GetEpisodesAsync(sectionKey);
if (episodesResult.Failed || episodesResult.Episodes.Count == 0) {
    // Fallback per-series
    episodesResult = await _plexClient.GetSeriesEpisodesAsync(plexSeries.RatingKey);
}
```

### D6: Cleanup fix com age gate

**Decisão**: `CleanupOldLogsAsync` agora usa `WHERE JobId NOT IN (SELECT DISTINCT JobId FROM ScanJobLog) AND CreatedAt < @Cutoff` — jobs órfãos recentes são preservados.

**Rationale**:
- Bug atual: `DELETE FROM ScanJob WHERE JobId NOT IN (SELECT DISTINCT JobId FROM ScanJobLog)` — subquery vazia retorna 0 rows, NOT IN de qualquer coisa contra empty retorna TRUE, deletando TUDO
- Fix: adicionar `CreatedAt < cutoff` — só deleta jobs que são antigos E órfãos
- Jobs ativos recentes são sempre preservados

## Risks / Trade-offs

| Risk | Mitigação |
|------|-----------|
| Race conditions em write concorrente ao SQLite | Retry com backoff exponencial (3 tentativas) + WAL mode já ativo |
| Memória excessiva para HashSet de marcadores | 1000 episódios × 2 marcadores = ~80KB — irrelevante |
| Parallel FFmpeg sobrecarrega CPU | `MaxDegreeOfParallelism = ProcessorCount` — usa todas as cores mas não excede |
| Batch episode fetch pode ser lento (large response) | Timeout de 30s por request; fallback automático para per-series |
| Incompatibilidade com versões antigas do Plex | GetEpisodesAsync pode falhar silenciosamente; fallback para per-series |
| Trace update fire-and-forget pode perder dados | UpdateTrace é fire-and-forget (ignora exceptions) — trace é otimista, não-crítico |

## Migration Plan

1. **Deploy**: Novo build Docker — sem mudança de schema, zero downtime
2. **Rollback**: Reverter para imagem anterior — código anterior continua funcional, apenas mais lento
3. **Validação**: Executar sync em biblioteca de teste, comparar contadores (processed/skipped/errors) com versão anterior
4. **Monitoramento**: Log de performance — tempo total de sync, número de queries DB, chamadas API Plex

## Open Questions

1. **Qual o MaxDegreeOfParallelism ideal?** — `ProcessorCount` é seguro, mas em servers com muitos cores (>16) poderia ser `min(ProcessorCount, 8)`. Decisão: usar `ProcessorCount` (padrão do .NET para I/O bound) + ajuste manual via config se necessário.

2. **Cache de disk scan por quantos segundos?** — In-memory (durante a execução) é suficiente para este change. Future optimization: persistir com invalidation por filesystem watcher.
