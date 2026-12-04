# Design

## Context

O `FileSystemAwareSyncUseCase.RunAsync()` processa sincronização de marcadores sequencialmente. O PlexMedia Server envia notificações em tempo real via WebSocket que permitiram reduzir drasticamente a latência de sincronização. O código atual não consome esses eventos — ele re-scaneia tudo.

## Goals / Non-Goals

**Goals:**
- Eliminar 2000+ queries DB individuais por bulk loading
- Eliminar writes redundantes de biblioteca/série
- O(1) library lookup via Dictionary
- Paralelismo controlado para detecção FFmpeg
- **Real-time sync via WebSocket**: reagir a mudanças da biblioteca do Plex em < 5 segundos
- Delta sync: processar apenas items alterados, não re-scan completo
- Graceful degradation: fallback para código existente em qualquer falha

**Non-Goals:**
- Mudança de schema de banco
- Cache de longo prazo (Redis, arquivo, etc.)
- Cache de respostas Plex API (tudo é fetched por sessão de sync)
- Migrate `FileSystemAwareSyncUseCase` para novo use case (preservar compatibilidade)
- Re-implementar lógica de marker detection (reutilizar existente)

## Decisions

### D1: Bulk marker cache via HashSet<(RatingKey, Kind)>

**Decisão**: Pré-carregar todos os marcadores existentes num `HashSet<(string, string)>` em memória antes do loop de episódios.

**Rationale**:
- `UnifiedSyncUseCase` já usa `GetRatingKeysWithMarkersAsync()`
- HashSet com O(1) lookup elimina 2000+ queries individuais
- Memória: ~1000 episódios × 2 marcadores = 2000 tuples ≈ 80KB — irrelevante

### D2: Library/series upsert once per series

**Decisão**: Mover `UpsertAsync` da biblioteca e série para antes do loop de episódios, com `HashSet<string>` de já-persistidos.

### D3: Dictionary<string, PlexLibraryDto> para library lookup

**Decisão**: Construir Dictionary uma vez, substituindo `FirstOrDefault` por `TryGetValue`.

### D4: Parallel.ForEachAsync para detecção de marcadores

**Decisão**: `Parallel.ForEachAsync` com `MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount)`.
SQLite WAL mode já suporta múltiplos readers e um writer.

### D5: Batch episode fetch via GetEpisodesAsync(sectionKey)

**Decisão**: Tentar batch primeiro, fallback para per-series em caso de falha.

### D6: Cleanup fix com age gate

**Decisão**: `CleanupOldLogsAsync` usa `WHERE JobId NOT IN (...) AND CreatedAt < @Cutoff`.

---

### D7: PlexWebSocketListener — BackgroundService com conexão persistente (NOVO)

**Decisão**: Criar um `BackgroundService` chamado `PlexWebSocketListener` que:
1. Conecta a `ws://{plexUrl}:32400/:/websockets/notifications` ao iniciar
2. Mantém conexão viva com heartbeat implícito (ping do WebSocket)
3. Processa eventos `timeline` e `activity` do Plex
4. Enfileira jobs de sync seletiva ao receber eventos relevantes

**Arquitetura:**

```
┌─────────────────────────────────────────────────────────────┐
│                     PlexMedia Server                         │
│                                                             │
│  WebSocket /:/websockets/notifications                      │
│  ┌──────────────┐  ┌──────────────────┐  ┌───────────────┐ │
│  │ timeline     │  │ activity         │  │ playing       │ │
│  │ (item changes)│ │ (scan progress) │  │ (sessions)    │ │
│  └──────────────┘  └──────────────────┘  └───────────────┘ │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│              PlexWebSocketListener (BackgroundService)        │
│                                                             │
│  ConnectWebSocketAsync()                                    │
│  ├── ws://{url}/:/websockets/notifications                  │
│  ├── Filter: filters=activity,timeline,playing              │
│  └── Auto-reconnect: 1s → 2s → 4s → 8s → 16s → 30s max    │
│                                                             │
│  ProcessNotification(Notification)                           │
│  ├── type=timeline → OnTimelineEntry(TimelineEntry)         │
│  │   ├── state=0 → item criado, ignora (ainda não pronto)   │
│  │   ├── state=5 → item pronto, enqueue delta sync          │
│  │   └── state=9 → item deletado, mark markers as removed   │
│  ├── type=activity → OnActivity(ActivityNotification)        │
│  │   ├── isLibraryScan=true + event="ended" → trigger full  │
│  │   └── progress events → update job status (opt)          │
│  └── type=playing → OnPlaySession(PlaySessionNotification)   │
│      └── Apenas log (útil para auto-skip, não para markers) │
│                                                             │
│  DebounceManager(folder/key)                                │
│  ├── Timer 5s sem novos eventos → process batch             │
│  ├── Timer reset em cada evento novo para mesma pasta       │
│  └── Agrega eventos da mesma pasta em um único job           │
│                                                             │
│  Fallback: EventSource (SSE)                                │
│  ├── Se WebSocket falhar após N tentativas                  │
│  ├── Tenta GET /:/eventsource/notifications                 │
│  ├── EventSourceReader → mesmo ProcessNotification           │
│  └── Reverte para WebSocket após retry backoff              │
└─────────────────────────────────────────────────────────────┘
                            │
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                 ScanJobRepository (Queue)                    │
│                                                             │
│  AddAsync(SyncRequest(Mode=Episode/Library, key=...))       │
│  └── SynchronizationBackgroundService processa fila          │
│      └── FileSystemAwareSyncUseCase.Executa delta sync       │
└─────────────────────────────────────────────────────────────┘
```

**Rationale:**
- Tautulli e Librariarr já usam esse padrão com sucesso
- WebSocket é nativo do Plex, documentado em developer.plex.tv
- Não requer Plex Pass (diferente de webhooks)
- `SSE` como fallback para ambientes com proxy que bloqueia WS
- Isolated em `BackgroundService` — falha não afeta o app principal

**Eventos que disparam sync:**

| Event | Field | Action |
|-------|-------|--------|
| `timeline` | `state=5`, `metadataState=created/updated` | Enqueue delta sync do item |
| `timeline` | `state=9`, `metadataState=deleted` | Marcar marcadores como removidos |
| `activity` | `type=library.refresh.items`, `event=ended` | Trigger full sync (após scan do Plex) |
| `activity` | `type=library.refresh.local` | Aguardar + trigger delta sync |

**Debounce window (5 segundos):**
- Ao receber evento timeline, marca a pasta/item para processamento
- Se novo evento na mesma pasta nos próximos 5s, reseta o timer
- Após 5s sem eventos → processa batch de uma vez
- Isso evita criar 10 jobs para 10 arquivos de uma série que acabou de ser baixada

**Reconnect logic:**
```
Attempt 1 → wait 1s → try
Attempt 2 → wait 2s → try
Attempt 3 → wait 4s → try
Attempt 4 → wait 8s → try
Attempt 5 → wait 16s → try
Attempt 6+ → wait 30s → try (capped)
```

**Token validation:**
- WebSocket verifica token a cada ~10-30s
- Se token revogado: socket fecha, tenta reconectar
- Se reconectar falhar N vezes: entra modo fallback/SSE
- Se fallback também falhar: retry a cada 60s

### D8: Delta Sync via FileSystemAwareSyncUseCase (extensão)

**Decisão**: Estender o `SyncMode` existente (`All`, `Library`, `Series`, `Episode`) para suportar `Episode` com `EpisodeRatingKey` específico e `Library` com `LibraryKey`.

**Rationale:**
- Quando evento `timeline` traz um `ratingKey` específico, criamos um job com `SyncMode.Episode`
- `FileSystemAwareSyncUseCase` já suporta `SyncMode.Episode` com `EpisodeRatingKey`
- O filtro por rating key faz com que ele busque apenas aquela série/episódio

### D9: EventSource (SSE) Fallback

**Decisão**: Se WebSocket falhar após 3 tentativas, conectar via EventSource (`GET /:/eventsource/notifications`).

**Rationale:**
- EventSource é mais suportado por proxies (HTTP upgrade vs WebSocket upgrade)
- `ping` event a cada 10s mantém conexão viva
- Mesma estrutura de evento, diferente transport layer
- Reverter para WebSocket após 60s sem eventos (testar reconexão WS)

## Risks / Trade-offs

| Risk | Mitigação |
|------|-----------|
| WebSocket connection instability | Auto-reconnect com backoff exponencial; SSE fallback; graceful degradation mantém sync agendada |
| Token revogado fecha socket | Reconecta com novo token se disponível; log de aviso |
| Proxy bloqueia WS | SSE fallback automático; configurações de proxy documentadas |
| Demais eventos timeline geram spam | Debounce window de 5s; aggregation por pasta |
| Full sync trigger em cada activity ended | Só dispara full sync após `activity` de scan (type=`library.refresh.items` ou `library.refresh.local`) |
| Race condition: arquivo muda no disco E no Plex | Debounce do watcher (5s) + debounce do WS (5s) → o último ganha; job deduplication por `RemovePendingWatcherJobsAsync` |

## Migration Plan

1. **Deploy incremental**: WebSocket listener começa com flag `USE_WEBSOCKET_SYNC=false` (via env var)
2. **Monitorar**: Log de eventos recebidos, jobs enfileirados, conexões abertas
3. **Ativar**: `USE_WEBSOCKET_SYNC=true` após validação
4. **Rollback**: Desativar flag — sync agendada continua funcionando normalmente
5. **Validar**: Comparar latência de detecção de novo episódio (de minutos para segundos)

## Architecture Diagram

```
┌─────────────┐     ws://     ┌──────────────────────┐     queue     ┌───────────────────────┐
│  Plex Media  │ ◄───────────► │  PlexWebSocket       │ ────────────► │  FileSystemAwareSync    │
│    Server    │  notifications│  Listener            │                 │  UseCase (delta)      │
│              │               │  (BackgroundService) │                 │                       │
│  timeline    │               │                      │                 │  S01E01 → detect only │
│  activity    │               │  Auto-reconnect      │                 │  state=5 → process    │
│  playing     │               │  SSE fallback        │                 │  debounce 5s          │
└─────────────┘               └──────────────────────┘                 └───────────────────────┘
                                    │                                        │
                                    ▼                                        ▼
┌──────────────────────────────────────────────────────────────────────────────────────┐
│  SynchronizationBackgroundService (Job Processor)                                     │
│                                                                                       │
│  ├── Poll queue every 10s                                                             │
│  ├── Remove duplicate pending watcher jobs                                            │
│  ├── Dispatch to FileSystemAwareSyncUseCase.RunAsync()                                │
│  │   ├── SyncMode.All: full sync (scheduled)                                          │
│  │   ├── SyncMode.Library: delta sync da biblioteca inteira (after Plex scan)         │
│  │   ├── SyncMode.Series: delta sync de uma série (timeline event)                    │
│  │   └── SyncMode.Episode: delta sync de episódio específico                          │
│  └── Update job trace/status in real-time                                             │
└──────────────────────────────────────────────────────────────────────────────────────┘
```

## Open Questions

1. **Debounce window ideal: 3s ou 5s?** — 5s é o padrão do Librariarr. 3s seria mais rápido mas arrisca processar em cima de scan incompleto. Decisão: 5s configurável via env `SYNC_DEBOUNCE_SECONDS`.
2. **Full sync trigger após scan do Plex:** — Aguardar `activity event=ended` é correto, mas alguns scans não disparam `activity`. Decisão: full sync agendada continua sendo source of truth (ex: a cada 4h), WebSocket complementa.
3. **Token refresh automático:** — Token Plex expira periodicamente. Decisão: ler token das settings a cada reconnect; se token inválido, log error e retry com backoff.
