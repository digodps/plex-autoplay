# Deficiências Resolvidas — Goldfish A + S Reviews

## Goldfish A — Arquitetura (aceitos e corrigidos)

### 1. DbSyncWorker cria N conexões SQLite por evento (CRITICAL)
**Arquivo:** design.md:210 (original) / design.md:seção 5 revisada
**Problema:** Cada evento criava um novo DI scope, injetando um novo `SQLiteConnection`, revertendo para o padrão problemático de corrupção.
**Correção:** `DbSyncWorker` agora usa **um DI scope por evento** (não por sub-operação) e envolve o processamento com `SQLiteConnectionGuard.ExecuteWithGuard()`. Isso garante que apenas uma conexão SQLite esteja ativa por vez dentro do worker.

### 2. InMemorySyncEventStore bloqueia ao invés de evictar (CRITICAL)
**Arquivo:** design.md:149 (original) / design.md:seção 4 revisada
**Problema:** `Channel.CreateBounded<SyncEvent>(1000)` por padrão usa `FullMode.Blocking`, travando os triggers sob carga.
**Correção:** Alterado para `Channel.CreateBounded<SyncEvent>(new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.DropOlder })`, que evicta eventos mais antigos ao invés de bloquear.

### 3. Evento perdido se worker crashar (CRITICAL)
**Arquivo:** design.md:203 (original) / design.md:seção 5 revisada
**Problema:** Evento era apenas logado em caso de erro, sem re-enfileiramento. Sem retry count, risco de perda total.
**Correção:** Implementado `ProcessEventWithRetryAsync` com:
- Retry count no `SyncEvent` (campo `RetryCount` adicionado ao record)
- Push-back para a fila com `RetryCount + 1`
- Max retries = 3
- Backoff exponencial
- Após max retries: event é descartado e job é marcado como "failed"

## Goldfish S — SOLID (aceitos e corrigidos)

### 4. DbSyncWorker viola SRP — 4 responsabilidades acopladas (HIGH)
**Arquivo:** design.md:224-312 (original) / design.md:seção 5+5b+5c revisada
**Problema:** `DbSyncWorker` acumula: (a) polling do queue, (b) orquestração de retry, (c) execução do sync, (d) atualização de status de jobs.
**Correção:** Extração de responsabilidade em 3 classes separadas (Single Responsibility Principle):
- `DbSyncWorker`: apenas lifecycle e polling do queue
- `SyncEventProcessor`: retry, processamento e falha permanente
- `SyncRequestFactory`: construção de `SyncRequest` a partir de `SyncEvent`

### 5. InMemorySyncEventStore DropOlder contradiz retry count (HIGH)
**Arquivo:** design.md:151-155 (original) / design.md:seção 4 revisada
**Problema:** `DropOlder` descarta eventos antigos, violando contrato de "max 3 retries" — retry events mais novos empurram retry events anteriores.
**Correção:** Alterado para `BoundedChannelFullMode.DropNewer` — eventos retry (mais novos) são preservados; eventos originais são descartados se o buffer estourar.

### 6. `ISyncEventStore` viola ISP com `TryInitializeAsync` (MEDIUM)
**Arquivo:** design.md:97 (original) / design.md:seção 2 revisada
**Problema:** Interface mistura contrato de fila (push/pop/count) com health check.
**Correção:** Criada interface separada `IEventStoreHealthCheck` com método `IsAvailableAsync()`. Implementações (`RedisSyncEventStore`, `InMemorySyncEventStore`) implementam ambas as interfaces.

### 7. Baixa coesão em `ProcessEventAsync` (MEDIUM)
**Arquivo:** design.md:270-294 (original) / design.md:seção 5c revisada
**Problema:** Lógica de construção de `SyncRequest`, resolução de configuração e invocação estão acopladas no worker.
**Correção:** Extraída `ISyncRequestFactory` / `SyncRequestFactory` para coesão por abstração.

### 8. Gateway fire-and-forget sem feedback (MEDIUM)
**Arquivo:** design.md:332-343 (original) / design.md:seção 6 revisada
**Problema:** `TriggerAsync` não retorna nada — caller não sabe se push foi aceito.
**Correção:** Implementado `EnqueueResult` record com `Success`/`EventId`/`Error`. Gateway captura exceções e retorna failure result.

## Goldfish C — Clean Code (aceitos e corrigidos)

### 9. Service Locator anti-pattern em SyncEventProcessor (HIGH)
**Arquivo:** design.md:276 (original) / design.md:seção 5b revisada
**Problema:** `SyncEventProcessor` recebe `IServiceProvider` direto no construtor — viola DIP e torna impossível testar sem container DI.
**Correção:** Injeção direta de todas as dependências: `IAppSettingsStore`, `FileSystemAwareSyncUseCase`, `ISyncRequestFactory`, `IScanJobRepository`. Sem `IServiceProvider`.

### 10. Mismatch EventId vs ScanJob PK (HIGH)
**Arquivo:** design.md:345 (original) / design.md:seções 1 e 5b revisadas
**Problema:** `@event.EventId` é GUID hex, mas `IScanJobRepository.GetByIdAsync` espera `JobId`.
**Correção:** 
- `SyncEvent` agora inclui campo `string? JobId` opcional
- `SyncTriggerGateway.TriggerAsync` aceita parâmetro `jobId`
- `HandlePermanentFailureAsync` usa `@event.JobId` para lookup (não `@event.EventId`)

### 11. Contradição DropStrategy (MEDIUM)
**Arquivo:** design.md:seção Error Handling (original) / design.md:seção Error Handling revisada
**Problema:** Documentação descrevia `DropOlder` para ambos Redis e InMemory, mas código usa `DropNewer` no InMemory.
**Correção:** Seção Error Handling atualizada com rationale para cada estratégia:
- Redis `DropOlder`: FIFO — eventos mais antigos são os mais urgentes
- InMemory `DropNewer`: retry events (novos) são preservados, originais podem ser evitados

### 12. Fallback estático Redis→InMemory (HIGH)
**Arquivo:** design.md:seção 8 (original) / design.md:seção 8 revisada
**Problema:** Fallback decidido uma vez na startup — se Redis cai durante execução, worker falha em loop infinito.
**Correção:** Implementado `DynamicFallbackEventStore` que verifica saúde do Redis em **cada operação pop**. Se Redis fica indisponível em runtime, switch automático para InMemory.

### 13. EnqueueResult sem semantic richness (MEDIUM)
**Decisão:** Aceito com ressalva. `EnqueueResult` com `bool Success` é suficiente para o contexto. Consumidores devem verificar `Success` antes de usar `EventId` — documentação no XML comment deve orientar. Não adicionado Either pattern (overkill para este caso).

## Bulk Insert — Correção da Raiz do Problema (CRITICAL)

### 14. Upserts individuais causam SQLite corruption (CRITICAL — RAIZ DO PROBLEMA)
**Arquivo:** `CatalogSyncUseCase.cs`, `EpisodeMarkerSyncUseCase.cs`, `LibraryScanUseCase.cs`
**Problema:** Cada entidade é upsertada individualmente com `INSERT OR REPLACE` em conexão separada.
Sob concorrência (múltiplos triggers: WebSocket, file watcher, manual, scheduled), isso causa:
- "file is not a database" — múltiplas conexões escritas simultaneamente ao .db
- Corrupção de dados — transações implícitas não atômicas
- SQLITE_BUSY/LOCKED — contenção no arquivo SQLite
**Correção:** Implementado `IBulkInsertService` / `SqliteBulkInsertService`:
- Coleta todas as mudanças em memória durante o processamento (zero DB writes durante iteração)
- Cada método usa 1 `SqliteConnection` + 1 `BeginTransaction()` + `Dapper.Execute(items)`
- `tx.Commit()` após todos os inserts — atomicidade garantida
- `tx.Rollback()` em qualquer falha — zero partial updates
- `SQLiteConnectionGuard` envolve cada chamada do worker (defense in depth)

**Resultado:** N inserts em 1 transação com 1 conexão → zero corrupção garantida

## Achado Parcial — SQLiteConnectionGuard órfão (WARNING)
**Arquivo:** proposal.md:62-63
**Problema:** Se `SynchronizationUseCase` for refatorado, o guard fica sem uso.
**Decisão:** Parcial — aceito manter o `SQLiteConnectionGuard` no código de repositórios existente como camada de defesa em profundidade durante a migração. No `DbSyncWorker`, o guard é usado para serializar cada evento. Após a migração completa, o guard será marcado com `[Obsolete]` e removido em um PR separado.
**Correção:** Adicionada seção "SQLiteConnectionGuard Removal" no design.md:Error Handling.