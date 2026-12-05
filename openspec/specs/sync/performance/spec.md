# sync/performance Specification

## Purpose

Define performance and real-time requirements for the marker synchronization process: bulk loading, in-memory caching, parallel execution, batch API calls, and real-time sync via WebSocket/SSE — all while preserving data consistency under SQLite WAL mode.

## Requirements

### Requirement: Bulk marker existence cache

A sincronização deve pré-carregar todos os RatingKeys que já possuem marcadores de intro e credits num HashSet em memória antes de iniciar o loop de episódios, eliminando queries individuais por episódio.

#### Scenario: Bulk load markers before episode processing
- **GIVEN** uma biblioteca com 1000 episódios cadastrados
- **GIVEN** 600 episódios já possuem marcadores de intro e/ou credits
- **WHEN** o usuário inicia uma sincronização completa
- **THEN** o sistema executa exatamente UMA query ao banco para obter todos os RatingKeys com marcadores
- **THEN** o sistema armazena o resultado num `HashSet<(string RatingKey, string Kind)>` em memória
- **THEN** para cada episódio, a verificação de existência é feita contra o HashSet (O(1))
- **THEN** nenhuma query adicional ao banco é feita para verificar existência de marcadores

### Requirement: Series/library persistence once per series

Bibliotecas e séries devem ser salvas no banco de dados uma única vez por série, não por episódio.

#### Scenario: Library upserted once per sync
- **GIVEN** uma série com 12 episódios num arquivo
- **GIVEN** a biblioteca "Animes" não está no banco
- **WHEN** a sincronização processa a série
- **THEN** a biblioteca é upsertada exatamente uma vez durante o processamento da série
- **THEN** o upsert da biblioteca NÃO ocorre novamente para os outros 11 episódios

#### Scenario: Series upserted once per series
- **GIVEN** uma série não está no banco
- **WHEN** a sincronização processa seus episódios
- **THEN** a série é upsertada exatamente uma vez durante o processamento dos episódios
- **THEN** o upsert da série NÃO ocorre para cada episódio individualmente

### Requirement: Dictionary-based library lookup

A lookup de bibliotecas por key deve usar um Dictionary<string, PlexLibraryDto> construído uma vez, com busca O(1).

#### Scenario: O(1) library lookup via dictionary
- **GIVEN** 10 bibliotecas no Plex
- **WHEN** a sincronização é iniciada
- **THEN** todas as bibliotecas são carregadas num Dictionary<string, PlexLibraryDto>
- **WHEN** um episódio precisa resolver sua biblioteca
- **THEN** a lookup usa dictionary[key] com complexidade O(1)
- **THEN** nenhum FirstOrDefault na lista é executado

### Requirement: Batch episode fetch from library section

O sistema deve usar `GetEpisodesAsync(sectionKey)` para buscar todos os episódios de uma biblioteca num único call de API Plex, filtrando localmente.

#### Scenario: Single API call per library for all episodes
- **GIVEN** uma biblioteca com 50 séries
- **GIVEN** cada série tem em média 10 episódios
- **WHEN** o sistema precisa buscar episódios
- **THEN** ele chama `GetEpisodesAsync(sectionKey)` uma vez por biblioteca
- **THEN** o sistema filtra localmente os episódios que correspondem às séries do disco
- **THEN** o total de chamadas API Plex é O(number_of_libraries) em vez de O(number_of_series)

#### Scenario: Fallback when episodes not available in section
- **GIVEN** GetEpisodesAsync falha para uma biblioteca
- **THEN** o sistema faz graceful degradation para a chamada per-series
- **THEN** nenhuma exceção não tratada é lançada

### Requirement: Parallel episode processing

A detecção de marcadores (FFmpeg) deve ser executada em paralelo com concurrency limit configurável (padrão: `Environment.ProcessorCount`).

#### Scenario: Parallel marker detection with controlled concurrency
- **GIVEN** Environment.ProcessorCount é 4
- **WHEN** 20 episódios precisam de detecção de marcadores
- **THEN** até 4 episódios são processados em paralelo
- **THEN** a detecção de marcadores para cada episódio ocorre de forma concorrente
- **THEN** todos os episódios são eventualmente processados sem perda de dados

#### Scenario: Graceful degradation on SQLite concurrency conflict
- **GIVEN** múltiplas tarefas paralelas escrevem no SQLite simultaneamente
- **WHEN** um `SQLITE_BUSY` ou `SQLITE_LOCKED` ocorre
- **THEN** o sistema faz retry com backoff exponencial (até 3 tentativas)
- **THEN** nenhuma exceção é lançada ao chamador

### Requirement: Disk scan result caching

Resultados de scan do disco devem ser cacheados em memória durante a execução da sincronização.

#### Scenario: In-memory disk scan cache
- **GIVEN** um disco com 75 séries
- **WHEN** a sincronização executa ScanDisk()
- **THEN** o resultado é armazenado num cache em memória
- **THEN** chamadas subsequentes ao mesmo diretório retornam do cache
- **THEN** o cache é limpo automaticamente ao final da sincronização

### Requirement: Atomic cleanup with age gate

A limpeza de logs antigos deve preservar jobs ativos ou recentes.

#### Scenario: Old logs cleanup preserves recent orphaned jobs
- **GIVEN** um job criado há 5 minutos sem registros de log
- **GIVEN** a retenção de logs é de 30 dias
- **WHEN** a limpeza de logs executa CleanupOldLogsAsync()
- **THEN** o job com 5 minutos NÃO é deletado

### Requirement: Parallel library iteration

A indexação de séries por biblioteca deve processar bibliotecas em paralelo.

#### Scenario: Parallel library series indexing
- **GIVEN** 5 bibliotecas SHOW
- **WHEN** o sistema carrega o índice de séries
- **THEN** bibliotecas são processadas em paralelo com concurrency limit
- **THEN** o resultado final é um índice completo de todas as séries

---

### Requirement: PlexWebSocketListener connects to Plex notifications WebSocket

O sistema deve estabelecer uma conexão WebSocket persistente com o endpoint de notificações do Plex Media Server.

#### Scenario: WebSocket connection on startup
- **GIVEN** o PlexMedia Server está configurado e acessível
- **GIVEN** a flag `USE_WEBSOCKET_SYNC` está habilitada
- **WHEN** a aplicação inicia
- **THEN** o `PlexWebSocketListener` conecta a `ws://{plexUrl}:32400/:/websockets/notifications`
- **THEN** o token de autenticação é enviado via query parameter `X-Plex-Token`
- **THEN** o filtro de eventos é configurado para `filters=activity,timeline,playing`
- **THEN** a conexão é mantida aberta até a aplicação ser parada

#### Scenario: Auto-reconnect on connection loss
- **GIVEN** a conexão WebSocket está estabelecida
- **WHEN** a conexão é fechada (network issue, server restart)
- **THEN** o sistema reconecta automaticamente com backoff exponencial
- **THEN** o backoff escala: 1s → 2s → 4s → 8s → 16s → 30s (máximo)
- **THEN** se reconectar dentro de 6 tentativas, o estado é preservado

#### Scenario: EventSource (SSE) fallback when WebSocket fails
- **GIVEN** o WebSocket falhou após 3 tentativas de reconexão
- **WHEN** o sistema tenta recuperar a conexão
- **THEN** ele tenta conectar via EventSource a `GET /:/eventsource/notifications`
- **THEN** eventos recebidos pelo SSE são processados pelo mesmo handler
- **THEN** após 60s sem eventos no SSE, o sistema tenta reconectar via WebSocket novamente

#### Scenario: Token invalidation handling
- **GIVEN** a conexão WebSocket está estabelecida
- **WHEN** o token Plex é revogado ou expira
- **THEN** o servidor fecha a conexão
- **THEN** o sistema tenta reconectar com o token atualizado das settings
- **THEN** se o token ainda for inválido, loga warning e continua tentando

### Requirement: Timeline event processing triggers delta sync

Eventos `timeline` do WebSocket devem disparar sincronização seletiva dos itens alterados.

#### Scenario: New item processing (state=5)
- **GIVEN** um novo episódio é adicionado ao Plex e processado (state=5)
- **GIVEN** o evento timeline chega via WebSocket com `ratingKey` do episódio
- **WHEN** o `PlexWebSocketListener` processa o evento
- **THEN** o sistema aplica um debounce de 5 segundos (espera sem novos eventos)
- **THEN** após o debounce, um job de sync é enfileirado com `SyncMode.Episode`
- **THEN** o job contém o `EpisodeRatingKey` do item alterado
- **THEN** apenas o episódio específico é processado (marker detection + DB update)

#### Scenario: Deleted item processing (state=9)
- **GIVEN** um episódio é removido do Plex (state=9, metadataState=deleted)
- **WHEN** o evento timeline chega via WebSocket
- **THEN** os marcadores do item são marcados como removidos no banco

#### Scenario: Timeline event aggregation (debounce)
- **GIVEN** 5 episódios da mesma série são adicionados simultaneamente
- **GIVEN** os 5 eventos timeline chegam em rápida sucessão (menos de 5s)
- **WHEN** o primeiro evento é recebido
- **THEN** um timer de debounce de 5s é iniciado
- **WHEN** eventos adicionais chegam durante o debounce
- **THEN** o timer é resetado a cada novo evento
- **THEN** após 5s sem novos eventos, um ÚNICO job é enfileirado (não 5)

#### Scenario: Activity scan completion triggers full sync
- **GIVEN** o PlexMedia Server inicia um scan de biblioteca (`activity.type=library.refresh.items`)
- **GIVEN** o evento activity `event=ended` chega via WebSocket
- **WHEN** o listener processa o evento
- **THEN** um job de sync full é enfileirado (ou delta sync por library)
- **THEN** o job é processado após o scan do Plex ter terminado completamente

### Requirement: SynchronizationBackgroundService supports delta sync modes

O job processor deve suportar modos de sincronização seletiva (Library/Series/Episode) além do full sync.

#### Scenario: Episode-level delta sync
- **GIVEN** um job é enfileirado com `SyncMode.Episode` e `EpisodeRatingKey="217468"`
- **WHEN** o `SynchronizationBackgroundService` processa o job
- **THEN** ele invoca `FileSystemAwareSyncUseCase.RunAsync()` com o modo correto
- **THEN** apenas o episódio com o rating key específico é processado

#### Scenario: Library-level delta sync
- **GIVEN** um job é enfileirado com `SyncMode.Library` e `LibraryKey="2"`
- **WHEN** o job é processado
- **THEN** apenas episódios da biblioteca especificada são escaneados
- **THEN** o índice do disco é filtrado para a biblioteca correspondente

#### Scenario: Full sync still works as fallback
- **GIVEN** um job é enfileirado com `SyncMode.All` (modo padrão)
- **WHEN** o job é processado
- **THEN** todas as bibliotecas do disco são escaneadas (comportamento existente preservado)

### Requirement: Performance improvement measurable

A sincronização deve ser mensuravelmente mais rápida com as otimizações aplicadas.

#### Scenario: Bulk load reduces DB queries
- **GIVEN** 1000 episódios com 600 já marcados
- **WHEN** uma sincronização completa é executada
- **THEN** o número de queries DB para verificação de marcadores é ≤ 2 (1 bulk preload + 1 insert)
- **THEN** antes das otimizações eram ~4000 queries (2 por episódio)

#### Scenario: Delta sync latency under 5s
- **GIVEN** um novo arquivo de vídeo é adicionado ao disco ou detectado via Plex timeline
- **WHEN** o evento de mudança é capturado (debounce incluso)
- **THEN** o marcador é detectado e persistido em até 30 segundos
- **THEN** a latência total (evento → marker no banco) é < 30s
