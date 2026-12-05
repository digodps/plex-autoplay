# Deficiências Resolvidas — Goldfish Review

> Consolidado da revisão Goldfish A (Arquitetura), S (SOLID) e C (Clean Code).

---

## Aceitos — Devem ser resolvidos na implementação

### A2 / CRITICAL — ScanJobRepository sem limite de capacidade
- **Problema**: Fila sem tamanho máximo, risco de memory leak sob eventos contínuos massivos
- **Resolução**: Implementar tamanho máximo na fila (`MAX_QUEUE_SIZE = 100`). Quando cheia, remover jobs mais antigos (`OldestFirst`) antes de adicionar novo. Adicionar log de advertência quando jobs forem descartados.
- **Arquivo alvo**: `ScanJobRepository.cs`

### A4 / WARNING — Race condition WS vs scheduled sync sem coordenação
- **Problema**: `RemovePendingWatcherJobsAsync` só remove jobs do watcher, não jobs do WebSocket. Full sync agendada pode processar itens que jobs delta já estão processando.
- **Resolução**: Adicionar `RemovePendingJobsBySourceAsync()` genérico ao `ScanJobRepository`. No disparo de full sync, remover jobs pendentes de **qualquer** origem.
- **Arquivo alvo**: `ScanJobRepository.cs`, `SynchronizationBackgroundService.cs`

### A5 / WARNING — SyncMode extension sem backward-compatibility
- **Problema**: Novos valores de `SyncMode` podem ser ignorados silenciosamente por versões antigas do use case.
- **Resolução**: No `SynchronizationBackgroundService`, adicionar fallback para `SyncMode.All` quando `SyncMode` não é reconhecido. Adicionar log de warning.
- **Arquivo alvo**: `SynchronizationBackgroundService.cs`

### S1 / CRITICAL — SRP violado: `PlexWebSocketListener` é God Component
- **Problema**: 7 responsabilidades em uma classe: conexão, reconnect, parsing 3 tipos, debounce, fallback SSE, job queuing, token validation.
- **Resolução**: Manter classe principal mas extrair responsabilidades para classes internas/nested ou arquivos co-localizados:
  - `PlexWebSocketListener` → gerenciamento de ciclo de vida, injeção de dependência
  - `NotificationDispatcher` → parsing e routing por tipo de evento
  - `DebounceManager` → já definido como Task 20 (classe separada)
  - `ReconnectStrategy` → backoff exponencial (pode ser método utilitário)
  - Fallback SSE dentro do listener (Task 23), mas com parser isolado
- **Arquivo alvo**: `PlexWebSocketListener.cs` (split de responsabilidades internas)

### S2 / CRITICAL — Contrato frágil de extensão SyncMode
- **Problema**: Extensão de enum `SyncMode` depende de switch implícito no use case. Novo modo sem implementação = erro silencioso.
- **Resolução**: Não criar interface para cada modo (overkill). Adicionar switch expression com `=> throw new NotSupportedException(...)` para casos desconhecidos. Documentar contrato: "todo novo SyncMode DEVE ter implementação correspondente".
- **Arquivo alvo**: `FileSystemAwareSyncUseCase.cs`, `SynchronizationBackgroundService.cs`

### S5 / WARNING — Race entre dois debounces independentes
- **Problema**: FileSystemWatcher (5s) e WebSocket (5s) disparam o mesmo repositório sem dedup unificado.
- **Resolução**: Adicionar `HasPendingJobAsync(string triggerType, string identifier)` ao repositório. Antes de enfileirar novo job, verificar se já existe job pendente do mesmo tipo com o mesmo identifier. Isso resolve overlap WS+watcher.
- **Arquivo alvo**: `ScanJobRepository.cs`

### C1 / CRITICAL — Thread Safety SQLite sem proteção explícita
- **Problema**: `Parallel.ForEachAsync` com FFmpeg + writes ao SQLite WAL sem mutex/concurrency token.
- **Resolução**: Usar `SemaphoreSlim` (MaxCount=1) para proteger operações de INSERT/UPSERT no DB. FFmpeg (leitura) pode ser totalmente paralelo, mas writes devem ser serializados. O SemaphoreSlim deve ser injetado no `SqliteMarkerRepository` ou no `FileSystemAwareSyncUseCase`.
- **Arquivo alvo**: `SqliteMarkerRepository.cs` ou `FileSystemAwareSyncUseCase.cs`

### C2 / CRITICAL — Debounce sem ordenação de eventos
- **Problema**: Evento `state=9` (deleted) pode chegar antes de `state=5` (created), gerando processamento de item inexistente.
- **Resolução**: Antes de processar `state=9` (deleted), verificar se item existe no disco ou no banco. Se não existe, ignorar silenciosamente. Adicionar log: `[WS] Timeline: skipping delete, item {key} not found`.
- **Arquivo alvo**: `PlexWebSocketListener.cs`

### C5 / CRITICAL — Testabilidade zero sem interfaces
- **Problema**: Nenhuma interface abstrata para parsing, enqueue, ou transporte. Testes unitários impossíveis sem servidor Plex simulado.
- **Resolução**: Definir interfaces mínimas:
  - `INotificationParser` — `TimelineEvent? ParseTimeline(string json)`
  - `IJobEnqueueService` — `Task EnqueueDeltaSyncAsync(string key, SyncMode mode)`
  - O `PlexWebSocketListener` injeta essas interfaces (adapters implícitas no mesmo assembly)
- **Arquivo alvo**: `PlexWebSocketListener.cs`, interfaces em `src/PlexAutoplay.Infrastructure/Sync/`

---

## Aceitos Parciais — Melhorias sugeridas mas não críticas para este change

### A1 / CRITICAL — Acoplamento WS→Job→UseCase no mesmo change
- **Decisão**: O delta sync pode ser mais lento sem as otimizações (Tasks 1-13 já completas = OK). Task 8 (parallel marker detection) ainda pendente, mas isso é pior que full sync apenas se o banco não tiver índices. Validar existência de índices adequados como pré-condição.
- **Mitigação**: Adicionar verificação de índices no `SynchronizationBackgroundService.StartAsync`.

### S3 / WARNING — Acoplamento excessivo WS+Debounce+Fallback
- **Decisão**: `DebounceManager` já é Task 20 (classe separada). Fallback SSE será dentro do listener, mas com parser isolado. Aceitável para este change.

### C3 / WARNING — Token expiration loop sem stop
- **Decisão**: `CancellationToken` já é passado para todos os loops. Adicionar verificação de validade do token a cada reconnect (chamar endpoint simples de validation antes de conectar).

---

## Rejeitados — Não aplicáveis ou over-engineering para este change

### A3 / WARNING — Fallback SSE parser customizado
- **Motivo**: D9 já define parser simples. Problemas de formato podem ser abordados em follow-up PR quando o formato real do Plex for observado.

### S4 / WARNING — Parsing acoplado ao dispatch
- **Motivo**: Switch para 3 tipos de evento é legível e suficiente. Command/Strategy é overkill para este escopo.

### C4 / WARNING — SSE fallback transição WS→SSE
- **Motivo**: D9 define reverter para WebSocket após 60s sem eventos. Pode ser melhorado em follow-up.

---

## Impacto no Design

Nenhuma mudança estrutural nos artefatos de design é necessária. Todas as deficiências aceitas podem ser resolvidas durante a implementação das Tasks 8, 14-29 existentes, sem alterar:
- A arquitetura geral (BackgroundService → Job Queue → UseCase)
- O plano de migração (flag `USE_WEBSOCKET_SYNC`)
- O escopo das specs existentes
