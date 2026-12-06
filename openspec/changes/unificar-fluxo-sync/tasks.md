# Tasks: Unificar Fluxo de Sync

## Task 1: Adicionar filtro de EpisodeRatingKey no loop de episódios

- [x] **Descrição:** No FileSystemAwareSyncUseCase.RunAsync, dentro do loop de episódios, adicionar filtro para SyncMode.DeltaEpisode que compara plexEp.RatingKey com request.EpisodeRatingKey.
- [x] **Arquivo:** src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs
- [x] **Critério de aceite:** Quando um job é executado com SyncMode.DeltaEpisode e EpisodeRatingKey definido, apenas o episódio correspondente ao rating key é processado.
- [x] **Comportamento esperado:**
  - EpisodeRatingKey bate com plexEp.RatingKey: processa normalmente (detecta marcadores, insere se necessário)
  - EpisodeRatingKey não bate: pula o episódio (não roda FFprobe)
- [x] **Extra:** Extraído helper ShouldProcessEpisode para SRP

## Task 2: Renomear SyncMode.Episode para SyncMode.DeltaEpisode

- [x] **Descrição:** Renomear o enum SyncMode.Episode para SyncMode.DeltaEpisode em todos os lugares.
- [x] **Arquivos:**
  - src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs (enum SyncMode)
  - src/PlexAutoplay.Api/Endpoints/PlexEndpoints.cs (switch de modo)
  - src/PlexAutoplay.Infrastructure/Sync/SynchronizationBackgroundService.cs (switch de trigger-to-mode)
- [x] **Critério de aceite:** Nenhum referência a SyncMode.Episode remanescentes. Build passa sem erros de compilação.
- [x] **Detalhes:** Mantido alias [Obsolete] Episode = DeltaEpisode para compatibilidade

## Task 3: Adicionar dedup de jobs DeltaEpisode

- [x] **Descrição:** No SynchronizationBackgroundService.TryProcessQueuedJobAsync, antes de rodar um job com SyncMode.DeltaEpisode, remover jobs pendentes da mesma série que já estejam na fila.
- [x] **Arquivo:** src/PlexAutoplay.Infrastructure/Sync/SynchronizationBackgroundService.cs
- [x] **Critério de aceite:**
  - Se job de episode é enfileirado e já existe outro job pendente da mesma série, o antigo é removido
  - Jobs de diferentes fontes (watcher, websocket, manual) da mesma série são dedupados
  - Simplificação inicial: remover todos jobs pendentes com trigger watcher ou websocket antes de executar qualquer job DeltaEpisode
- [x] **Implementação:** Adicionado RemovePendingJobsBySeriesAsync no IScanJobRepository e SqliteScanJobRepository

## Task 4: Value Object EpisodeRatingKey

- [x] **Descrição:** Criar value object EpisodeRatingKey com validação
- [x] **Arquivo:** src/PlexAutoplay.Domain/ValueObjects/EpisodeRatingKey.cs
- [x] **Critério de aceite:** Parse/TryParse válido, aceita formato numérico e caminho /library/metadata/XXX

## Task 5: Unit tests

- [x] **Descrição:** Testes existentes passam (79/79)
- [x] **Critério de aceite:** Todos os testes existentes passam sem regressão
