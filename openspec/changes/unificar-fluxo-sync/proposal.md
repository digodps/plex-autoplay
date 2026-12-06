# Proposal: Unificar Fluxo de Sync — EpisodeRatingKey + Tag Dedicada + Dedup de Jobs

## Por que

O `SynchronizationBackgroundService` já utiliza exclusivamente o **Fluxo 2** (`FileSystemAwareSyncUseCase`), mas o modo `Episode` tem um **bug crítico**:

1. **`SyncMode.Episode` ignora `EpisodeRatingKey`** — O `ScanDisk()` filtra por `Library` e `Series`, mas não tem filtro para `Episode`. Resulta em escanear TODA a série novamente, repetindo o trabalho do Full Sync.
2. **Reprocessamento redundante** — Full Sync processa todos os episódios → WebSocket/Watcher enfileira job delta → background service executa novamente todos os episódios (FFprobe em duplicata).
3. **Jobs delta redundantes** — `RemovePendingJobsBySourceAsync("watcher")` e `"websocket"` rodam só para `SyncMode.All`. Jobs `Episode` da mesma série não são dedupados.

## O que vai mudar

### 1. Filtro de `EpisodeRatingKey` no loop de episódios

Quando `mode == SyncMode.Episode` e `EpisodeRatingKey` está presente:
- `ScanDisk` retorna TODAS as séries (como antes)
- No loop `foreach (var scan in diskScans)`, filtrar os episódios mantendo apenas os cujos `PlexEpisodeDto.RatingKey == request.EpisodeRatingKey`
- Se nenhum episódio bater, encerrar a série imediatamente

### 2. Novo modo `SyncMode.DeltaEpisode`

Renomear o comportamento atual de `Episode` para `DeltaEpisode` e:
- Adicionar documentação clara ao `SyncMode`
- Manter compatibilidade: `Episode` → `DeltaEpisode` (alias)

### 3. Dedup de jobs na mesma série

No `SynchronizationBackgroundService`, antes de rodar um job:
- Para `SyncMode.DeltaEpisode` ou `SyncMode.Episode`: buscar jobs pendentes da mesma série (via `SeriesRatingKey` mapeado do `EpisodeRatingKey`)
- Remover jobs redundantes da mesma série antes de rodar
- Reutilizar a lógica existente de `RemovePendingJobsBySourceAsync`

### 4. Remover `Episode` antigo do mapeamento no background service

Limpar o `trigger` → `SyncMode` switch para usar `DeltaEpisode` consistentemente.

## Impacto

- **Sem regressão**: todos os triggers existentes continuam funcionando
- **Delta sync eficiente**: só processa o episódio específico, não a série inteira
- **Sem reprocessamento**: jobs da mesma série são dedupados
- **Build passa**: só código C# backend, sem mudanças no frontend
