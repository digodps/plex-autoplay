# Proposal

## Why

A sincronização de marcadores está extremamente lenta (minutos a horas) porque:

- Faz milhares de queries individuais ao SQLite por existência de marcadores
- Re-escreve bibliotecas e séries no banco a cada episódio (12+ vezes por série)
- Chama a API do Plex uma vez por série em vez de batch
- Processa tudo sequencialmente sem paralelismo
- **NÃO usa o WebSocket de notificações do Plex** — re-scaneia tudo de vez em vez de reagir a mudanças em tempo real

O Plex Media Server envia eventos `timeline` via WebSocket por **cada item que muda** (criado → processado → deletado), permitindo que clientes como Tautulli e Librariarr reajam em segundos. Nós estamos polindo a cada X segundos ou escaneando tudo do zero.

## What Changes

### Performance Incrementais (otimizações existentes)
- **Bulk marker existence cache**: Pré-carrega todos os RatingKeys com marcadores num `HashSet` (uma query) antes do loop de episódios, eliminando 2000+ queries individuais
- **Persistência una vez por série**: Bibliotecas e séries são salvas uma vez por série, não por episódio
- **Dictionary de bibliotecas**: Mapeia bibliotecas por key num `Dictionary<string, PlexLibraryDto>` uma vez, substituindo O(n) `FirstOrDefault` por O(1)
- **Batch episode fetch**: Usa `GetEpisodesAsync(sectionKey)` para buscar todos os episódios de uma biblioteca num único call Plex API, filtrando localmente
- **Parallel episode processing**: Aplica `Parallel.ForEachAsync` com concurrency limit para detecção de marcadores (FFmpeg é o gargalo)
- **Parallel library iteration**: Itera bibliotecas em paralelo na indexação de série
- **In-memory disk scan cache**: Cache de resultados de scan do disco durante a execução
- **Cleanup fix**: `CleanupOldLogsAsync` agora só deleta jobs órfãos que também são antigos

### Nova Capacidade: Real-Time WebSocket Sync (o diferencial de performance)
- **PlexWebSocketListener**: BackgroundService que mantém conexão WebSocket persistente com `/:/websockets/notifications` do Plex
- **Timeline event processing**: Ao receber evento `timeline` do Plex, dispara sync seletivo do item alterado (não re-scan completo)
- **Activity event processing**: Detecta quando o Plex começa/termina um scan de biblioteca — aguarda state=5 (READY) antes de processar
- **Debounce window**: Aguarda 5 segundos sem novos eventos antes de disparar job de sync (como Librariarr faz)
- **Delta sync**: Envia `SyncMode` específico no job queue (Library/Series/Episode) para processar apenas o necessário
- **Auto-reconnect com exponential backoff**: Reconecta automaticamente se o socket fechar (1s → 2s → 4s → 8s → 16s → 30s máximo)
- **EventSource fallback**: Tenta WebSocket primeiro, se falhar conecta via SSE (`/:/eventsource/notifications`) como fallback

## Capabilities

### New Capabilities
- `sync/performance`: Otimização de performance na sincronização — bulk loads, caching in-memory, paralelismo controlado, batch API calls
- `sync/realtime`: Sincronização em tempo real via WebSocket/SSE com eventos `timeline` e `activity` do Plex, debounce window e delta sync

### Modified Capabilities
<!-- None -- este change adiciona novas capacidades de performance sem alterar requisitos existentes de comportamento observable -->

## Impact

- **Code**: `FileSystemAwareSyncUseCase.cs`, `PlexWebSocketListener.cs` (novo), `SynchronizationBackgroundService.cs`, `PlexApiClient.cs` (novos methods)
- **DB Schema**: Nenhuma mudança
- **API**: Nenhuma mudança externa — comportamento mais rápido e reativo
- **Docker**: Novas portas expostas para comunicação interna (já expostas)
- **Dependencies**: Nenhuma nova dependência — usa `System.Net.WebSockets.Client` nativo do .NET
- **Risk**: Baixo-Médio — WebSocket listener é isolado com try-catch; graceful degradation mantém sync agendada funcionando
