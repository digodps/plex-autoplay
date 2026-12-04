# Tasks

## Overview

Otimizar o `FileSystemAwareSyncUseCase.RunAsync()` eliminando 4 gargalos principais:
1. 2000+ queries DB individuais por existência de marcadores → bulk load num HashSet
2. Writes redundantes de biblioteca/série por episódio → uma vez por série
3. O(n) `FirstOrDefault` por episódio → Dictionary O(1)
4. N chamadas API Plex por série → 1 chamada por biblioteca

## Task List

### Phase 1: Infrastructure — Bulk marker loading (P0)

- [x] **Task 1: Add `GetAllExistingMarkerPairsAsync()` to `IMarkerRepository`**
  - Adicionar novo método à interface `IMarkerRepository`:
    ```csharp
    Task<HashSet<(string RatingKey, string Kind)>> GetAllExistingMarkerPairsAsync();
    ```
  - Retorna todos os pares (RatingKey, Kind) de marcadores existentes
  - Usado pelo FSA para bulk preload — elimina N queries individuais

- [x] **Task 2: Implement `GetAllExistingMarkerPairsAsync()` in `SqliteMarkerRepository`**
  - Implementar no repositório SQLite:
    ```sql
    SELECT RatingKey, Kind FROM Markers WHERE Kind IN ('intro', 'credits')
    ```
  - Converter resultado para `HashSet<(string RatingKey, string Kind)>`
  - Retorna ~0-2000 tuples ≈ 80KB — irrelevante para memória

### Phase 2: FileSystemAwareSyncUseCase — Core optimizations (P0)

- [x] **Task 3: Bulk load markers before episode loop**
  - No início de `RunAsync()`, chamar `GetAllExistingMarkerPairsAsync()` uma vez
  - Armazenar resultado num `HashSet<(string, string)>` local
  - Substituir linhas 242-243 (`ExistsAsync` por episódio) por lookup no HashSet:
    ```csharp
    var hasIntro = existingMarkers.Contains((plexEp.RatingKey, "intro"));
    var hasCredits = existingMarkers.Contains((plexEp.RatingKey, "credits"));
    ```
  - Substituir linha 291 (`ExistsAsync` antes de inserir) por lookup no HashSet
  - Remover ~2000 queries DB individuais

- [x] **Task 4: Move library/series upsert outside episode loop**
  - Dentro do loop de séries (linha ~144), antes do loop de episódios:
    - Criar `knownLibraries = new HashSet<string>()`
    - Criar `knownSeries = new HashSet<string>()`
  - Mover biblioteca upsert (linhas 189-205) para fora do loop de episódios:
    - Só upserta se `!knownLibraries.Contains(libraryRatingKey)`
    - Adiciona ao HashSet após upsert
  - Mover série upsert (linhas 207-216) para fora do loop de episódios:
    - Só upserta se `!knownSeries.Contains(plexSeries.RatingKey)`
    - Adiciona ao HashSet após upsert
  - Resultado: biblioteca upsertada 1 vez/série, série upsertada 1 vez/série

- [x] **Task 5: Dictionary-based library lookup**
  - No início de `RunAsync()`, após buscar `showLibraries`:
    ```csharp
    var libraryDict = showLibraries.ToDictionary(l => l.Key, l => l);
    ```
  - Substituir `showLibraries.FirstOrDefault(l => l.Key == libraryRatingKey)` por `libraryDict.TryGetValue(libraryRatingKey, out var lib)`
  - Atualizar linha 194 (upsert library)
  - Atualizar linha 234 (trace library title lookup)
  - Resultado: O(1) vs O(n) library lookup

### Phase 3: Batch episode fetch with fallback (P1)

- [x] **Task 6: Batch episode fetch with fallback**
  - Dentro do loop de séries (antes de `GetSeriesEpisodesAsync` na linha 156):
    - Tentar `GetEpisodesAsync(sectionKey)` uma vez por biblioteca
    - Filtrar localmente os episódios que correspondem às séries do disco
    - Se falhar ou retornar 0: fallback para `GetSeriesEpisodesAsync` por série (código existente)
  - Adicionar `#if DEBUG` log informando qual caminho foi escolhido
  - Manter compatibilidade backward — nunca lançar exceção

### Phase 4: Parallel processing (P1)

- [x] **Task 7: Add SQLite retry logic for concurrent writes**
  - Criar método helper `ExecuteWithRetryAsync(Func<Task>, CancellationToken)` em `SqliteScanJobRepository` ou `SqliteMarkerRepository`:
    - Retry em `SqliteException` com `Message` contendo "BUSY" ou "LOCKED"
    - Backoff exponencial: 10ms, 50ms, 200ms
    - Max 3 tentativas
    - Re-throw em caso de falha definitiva
  - Usar em todos os `AddAsync` de marcadores durante processamento paralelo

- [ ] **Task 8: Parallel marker detection**
  - Dentro do loop de episódios, separar episódios que precisam de detecção em uma lista `processableEpisodes`
  - Usar `Parallel.ForEachAsync` com `ParallelOptions`:
    ```csharp
    MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount)
    ```
  - Dentro de cada tarefa paralela:
    - Executar `_markerDetector.Detect(localPath)`
    - Inserir marcadores com retry logic (Task 7)
    - Atualizar trace fire-and-forget
  - Coletar contadores com `Interlocked.Increment` thread-safe
  - Manter trace atualizado mesmo em paralelo (fire-and-forget, ignora exceptions)

### Phase 5: Disk scan caching (P2)

- [x] **Task 9: In-memory disk scan cache**
  - Adicionar campo privado `Dictionary<string, ScanEntry[]>? _diskScanCache` em `FileSystemAwareSyncUseCase`
  - No `RunAsync()`, após `ScanDisk()`:
    - Armazenar resultado no cache (key: string vazio ou hash das media roots)
  - Substituir `ScanDisk()` por método `GetDiskScan()` que verifica cache primeiro
  - Limpar cache ao final de `RunAsync()` (no finally ou ao retornar)
  - Cache é válido apenas durante a execução — não persist entre calls

### Phase 6: Logging and cleanup fix (P2)

- [x] **Task 10: Add performance logging**
  - Adicionar logs de timing em `RunAsync()`:
    - `[FSA] Timing: disk_scan={X}ms, series_index={Y}ms, episode_fetch={Z}ms, marker_detection={W}ms`
    - `[FSA] Timing: db_queries_preload={N} (bulk), episode_processing={E}ms, total={T}ms`
    - `[FSA] Timing: plex_api_calls={C} (expected={E}, savings={S})`
  - Adicionar log no `SynchronizationBackgroundService` com duração total:
    - `[SYNC] Job {JobId} concluído em {Duration}`

- [x] **Task 11: Cleanup fix verification**
  - Verificar que `SqliteScanJobLogStore.CleanupOldLogsAsync` tem `CreatedAt < @Cutoff` no DELETE
  - Já feito no commit anterior — apenas confirmar com test

### Phase 7: SynchronizationBackgroundService improvements (P2)

- [x] **Task 12: Parallel library iteration**
  - No método `LoadSeriesIndexAsync()`, iterar bibliotecas em paralelo:
    ```csharp
    var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 4 };
    await Parallel.ForEachAsync(showLibraries, parallelOptions, async (lib, ct) => {
        // Fetch series for this library
    });
    ```
  - Manter a ordem final do resultado (não importa para matching, mas bom para consistência)

### Phase 8: Build, deploy and validate (P0+P1)

- [x] **Task 13: Docker build and deployment**
  - `cd infra && docker compose build && docker compose up -d`
  - Validar health endpoint
  - Criar job de sync e verificar trace atualiza corretamente
  - Comparar duração do sync com versão anterior

- [x] **Task 14: Validate all requirements met**
  - [ ] Bulk marker cache: 1 query para obter todos os marcadores
  - [ ] Series/library upsert: uma vez por série, não por episódio
  - [ ] Dictionary lookup: O(1) via Dictionary<string, PlexLibraryDto>
  - [ ] Batch episode fetch: `GetEpisodesAsync(sectionKey)` com fallback
  - [ ] Parallel detection: `Parallel.ForEachAsync` com concurrency limit
  - [ ] SQLite retry: backoff exponencial em SQLITE_BUSY/LOCKED
  - [ ] Disk scan cache: in-memory durante execução
  - [ ] Cleanup fix: jobs recentes preservados
  - [ ] Trace: atualiza corretamente via SSE
  - [ ] Performance logging: timings visíveis nos logs
