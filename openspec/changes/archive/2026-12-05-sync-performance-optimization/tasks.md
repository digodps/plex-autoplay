# Tasks

## Overview

Otimizar o `FileSystemAwareSyncUseCase.RunAsync()` eliminando 4 gargalos existentes E adicionar real-time sync via WebSocket do Plex, reduzindo latência de detecção de minutos para segundos.

## Task List

### Phase 1: Infrastructure — Bulk marker loading (P0) ✓ DONE

- [x] **Task 1: Add `GetAllExistingMarkerPairsAsync()` to `IMarkerRepository`**
- [x] **Task 2: Implement `GetAllExistingMarkerPairsAsync()` in `SqliteMarkerRepository`**

### Phase 2: FileSystemAwareSyncUseCase — Core optimizations (P0) ✓ DONE

- [x] **Task 3: Bulk load markers before episode loop**
- [x] **Task 4: Move library/series upsert outside episode loop**
- [x] **Task 5: Dictionary-based library lookup**

### Phase 3: Batch episode fetch (P1) ✓ DONE

- [x] **Task 6: Batch episode fetch with fallback**

### Phase 4: Parallel processing (P1)

- [x] **Task 7: Add SQLite retry logic for concurrent writes**
- [x] **Task 8: Parallel marker detection**
  - Dentro do loop de episódios, separar episódios que precisam de detecção em `processableEpisodes`
  - Usar `Parallel.ForEachAsync` com `ParallelOptions`:
    ```csharp
    MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount)
    ```
  - Dentro de cada tarefa: `_markerDetector.Detect(localPath)` + inserir com retry
  - Contadores thread-safe com `Interlocked.Increment`
  - Trace fire-and-forget (ignora exceptions)

### Phase 5: Disk scan caching & cleanup fix (P2) ✓ DONE

- [x] **Task 9: In-memory disk scan cache**
- [x] **Task 10: Add performance logging**
- [x] **Task 11: Cleanup fix verification**

### Phase 6: Parallel library iteration (P2) ✓ DONE

- [x] **Task 12: Parallel library iteration**

### Phase 7: Docker build & validate (P0+P1) ✓ DONE

- [x] **Task 13: Docker build and deployment**

---

### Phase 8: Real-Time WebSocket Sync — DONE

#### Task 14: Create `PlexWebSocketListener` BackgroundService skeleton ✓ DONE

- Criar nova classe `PlexWebSocketListener` em `src/PlexAutoplay.Infrastructure/Sync/PlexWebSocketListener.cs`
- Herdar de `BackgroundService`
- Injetar via DI: `IAppSettingsStore`, `IScanJobRepository`, `ILogger<PlexWebSocketListener>`
- Definir configurações por env var:
  - `USE_WEBSOCKET_SYNC` (bool, default false)
  - `WEBSOCKET_RECONNECT_MAX_ATTEMPTS` (int, default 6)
  - `WEBSOCKET_DEBOUNCE_SECONDS` (int, default 5)
- `StartAsync`: ler settings, verificar flag, iniciar conexão
- `StopAsync`: fechar conexão gracefully

#### Task 15: Implement WebSocket connection with auto-reconnect ✓ DONE

- Implementar `ConnectWebSocketAsync(CancellationToken)` dentro do `PlexWebSocketListener`:
  ```csharp
  var uri = new Uri($"{plexUrl.TrimEnd('/')}/:/websockets/notifications?X-Plex-Token={token}");
  var ws = new ClientWebSocket();
  await ws.ConnectAsync(uri, ct);
  ```
- Implementar reconnect loop com backoff exponencial:
  ```csharp
  private async Task ReconnectAsync(CancellationToken ct) {
      int attempt = 0;
      while (attempt < maxAttempts) {
          var delay = TimeSpan.FromSeconds(Math.Min(Math.Pow(2, attempt), 30));
          await Task.Delay(delay, ct);
          try {
              await ConnectWebSocketAsync(ct);
              return; // Connected, exit
          } catch {
              attempt++;
          }
      }
  }
  ```
- Re-read token das settings a cada reconnect (suporte a token refresh)
- Log de estado: connecting → connected → reconnecting → failed

#### Task 16: Implement notification message reader loop ✓ DONE

- Implementar `ReadMessagesAsync(ClientWebSocket, CancellationToken)`:
  ```csharp
  var buffer = new ArraySegment<byte>(new byte[8192]);
  while (!ct.IsCancellationRequested) {
      var result = await ws.ReceiveAsync(buffer, ct);
      if (result.MessageType == WebSocketMessageType.Close) break;
      var json = Encoding.UTF8.GetString(buffer.ToArray(), 0, result.Count);
      ProcessNotification(json);
  }
  ```
- Parser simples de JSON: extrair `type` do `NotificationContainer`
- Router: `type=timeline` → `ProcessTimelineEntry()`, `type=activity` → `ProcessActivity()`, `type=playing` → `ProcessPlaying()`
- Try-catch em cada mensagem: erro de parsing não quebra a conexão

#### Task 17: Implement Timeline event processing ✓ DONE

- Implementar `ProcessTimelineEntry(string json)`:
  ```csharp
  // Parse: itemID, state, metadataState, libraryKey
  if (state == 5 && metadataState in ["created", "updated"]) {
      // Item pronto para processamento
      DebounceManager.AddOrReset(itemID, libraryKey, "timeline");
  } else if (state == 9 && metadataState == "deleted") {
      // Item removido — marcar marcadores como removidos
      // (implementar depois: mark markers removed)
  }
  ```
- Mapear `itemID` (ex: `"/library/metadata/217448"`) para `ratingKey` (ex: `"217448"`)
- Para `state=5`: enfileirar delta sync após debounce
- Log: `[WS] Timeline: ratingKey={key} state={state} metadataState={metadataState}`

#### Task 18: Implement Activity event processing ✓ DONE

- Implementar `ProcessActivity(string json)`:
  ```csharp
  // Parse: type, event (started/updated/ended), cancellable
  if (type == "library.refresh.items" || type == "library.refresh.local") {
      if (event == "ended") {
          // Plex terminou scan — disparar full sync ou delta por library
          EnqueueFullSyncAfterPlexScan();
      }
  }
  ```
- `event=updated` com progress: opcionalmente atualizar job status (trace)
- Log: `[WS] Activity: type={type} event={event} progress={progress}%`

#### Task 19: Implement Playing event processing (optional, for future auto-skip) ✓ DONE

- Implementar `ProcessPlaying(string json)`:
  - Extraindo `sessionKey`, `ratingKey`, `state` (playing/paused/stopped), `viewOffset`
  - Apenas logar por enquanto (útil para auto-skip, não para marker sync)
- Log: `[WS] Playing: sessionKey={key} state={state} ratingKey={ratingKey}`

#### Task 20: Implement DebounceManager for event aggregation ✓ DONE

- Criar classe `DebounceManager` em `src/PlexAutoplay.Infrastructure/Sync/DebounceManager.cs`:
  ```csharp
  public class DebounceManager {
      private readonly ConcurrentDictionary<string, DebounceEntry> _entries = new();
      private readonly TimeSpan _window;
      
      public void AddOrReset(string id, string libraryKey, string eventType) {
          var entry = _entries.AddOrUpdate(id,
              _ => new DebounceEntry(libraryKey, eventType),
              (_, existing) => { existing.LastEvent = eventType; return existing; });
          entry.Timer.Change(_window, Timeout.InfiniteTimeSpan);
      }
      
      private void OnTimeout(string id, DebounceEntry entry) {
          // Enqueue delta sync job
          EnqueueDeltaSync(entry.LibraryKey, entry.LastEvent);
          _entries.TryRemove(id, out _);
      }
  }
  ```
- Timer por item ID — reseta em cada evento novo
- Timeout dispara enfileiramento de job delta sync
- `DebounceEntry`: mantém `LibraryKey` e `LastEvent`

#### Task 21: Enqueue delta sync jobs from WebSocket events ✓ DONE

- Implementar `EnqueueDeltaSync(string libraryKey, string eventType)`:
  ```csharp
  var jobId = Guid.NewGuid().ToString("N");
  var job = new ScanJob {
      JobId = jobId,
      Status = "queued",
      Trigger = "websocket",
      CurrentLibraryKey = libraryKey,
      CurrentStep = eventType,
      CreatedAt = DateTime.UtcNow,
      UpdatedAt = DateTime.UtcNow
  };
  await _scanJobs.AddAsync(job);
  ```
- Para evento timeline: extrair `ratingKey` do item → definir `CurrentEpisodeKey` ou `CurrentSeriesKey`
- Para evento activity scan-ended: sem rating key específico → trigger full ou library-level
- Log: `[WS] Enqueued job {JobId} mode={mode} key={key}`

#### Task 22: Register PlexWebSocketListener in DI ✓ DONE

- Em `ServiceCollectionExtensions.cs` (API project):
  ```csharp
  var useWebSocket = bool.Parse(settings.UseWebSocketSync ?? "false");
  if (useWebSocket) {
      services.AddHostedService<PlexWebSocketListener>();
  }
  ```
- Configuração via env var `USE_WEBSOCKET_SYNC` ou settings do banco

#### Task 23: Implement EventSource (SSE) fallback ✓ DONE

- Implementar fallback no `PlexWebSocketListener`:
  - Se WebSocket falhar após N tentativas, conectar via `HttpClient.GetStreamAsync()`
  - Ler stream de eventos SSE: `event: {type}\ndata: {json}\n\n`
  - Parser SSE: extrair `event` (tipo) e `data` (JSON)
  - Processar com os mesmos handlers (`ProcessTimelineEntry`, `ProcessActivity`, etc.)
  - Após 60s sem eventos, testar reconexão WebSocket
- Log: `[WS] SSE fallback activated for {url}`
- Log: `[WS] SSE reconnected to WebSocket`

#### Task 24: Handle timeline event for episode-level delta sync ✓ DONE

- Estender `EnqueueDeltaSync` para extrair `ratingKey` completo do timeline event
- Mapear `itemID` path (`/library/metadata/217448`) → `ratingKey` string (`217448`)
- No job, definir:
  - `CurrentEpisodeKey` = rating key do item timeline (se for episódio/season/series)
  - `CurrentSeriesKey` = parent rating key (se for episode)
  - `CurrentLibraryKey` = library key (do evento timeline)
- O `SynchronizationBackgroundService` usa esses campos para definir `SyncMode`

#### Task 25: Update SynchronizationBackgroundService to handle websocket trigger ✓ DONE

- No método `TryProcessQueuedJobAsync`, estender switch de `trigger`:
  ```csharp
  var mode = trigger switch {
      "watcher" => FileSystemAwareSyncUseCase.SyncMode.Episode,
      "websocket" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
      "websocket" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
      "websocket" => FileSystemAwareSyncUseCase.SyncMode.All,
      "manual" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
      "manual" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
      _ => FileSystemAwareSyncUseCase.SyncMode.All
  };
  ```
- Log: `[SYNC] WebSocket job {JobId} → mode={mode}`

---

### Phase 9: Build, deploy and validate real-time sync (P0)

- [ ] **Task 26: Build Docker image with WebSocket support**
  - `cd infra && docker compose build && docker compose up -d`
  - Health check passes
  - `USE_WEBSOCKET_SYNC=true` no .env

- [ ] **Task 27: Validate WebSocket connection**
  - Verificar nos logs: `[WS] Connected to plex websocket`
  - Adicionar novo episódio ao disco
  - Verificar evento timeline recebido no log
  - Verificar job enfileirado com trigger=`websocket`
  - Verificar job processado com `SyncMode.Episode`
  - Confirmar marcador detectado em < 30s

- [ ] **Task 28: Validate debounce aggregation**
  - Adicionar 5 episódios de uma série simultaneamente
  - Verificar apenas 1 job enfileirado (não 5)
  - Verificar tempo total < 2x tempo de um episódio individual

- [ ] **Task 29: Validate auto-reconnect**
  - Parar Plex container temporariamente
  - Verificar reconnect attempts nos logs com backoff exponencial
  - Reiniciar Plex
  - Verificar reconexão bem-sucedida
  - Verificar eventos continuam sendo recebidos

- [ ] **Task 30: Performance comparison benchmark**
  - Executar full sync: medir duração total
  - Adicionar 1 episódio novo via WebSocket: medir latência (evento → marker)
  - Comparar: antes (polling) vs depois (WebSocket delta)
  - Registar resultados no PR
