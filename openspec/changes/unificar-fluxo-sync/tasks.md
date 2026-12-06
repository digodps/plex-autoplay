# Tasks: Unificar Fluxo de Sync

## Task 1: Adicionar filtro de EpisodeRatingKey no loop de episódios

- [ ] **Descrição:** No FileSystemAwareSyncUseCase.RunAsync, dentro do loop de episódios, adicionar filtro para SyncMode.Episode que compara plexEp.RatingKey com request.EpisodeRatingKey.
- [ ] **Arquivo:** src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs
- [ ] **Critério de aceite:** Quando um job é executado com SyncMode.Episode e EpisodeRatingKey definido, apenas o episódio correspondente ao rating key é processado.
- [ ] **Comportamento esperado:**
  - EpisodeRatingKey bate com plexEp.RatingKey: processa normalmente (detecta marcadores, insere se necessário)
  - EpisodeRatingKey não bate: pula o episódio (não roda FFprobe)

## Task 2: Renomear SyncMode.Episode para SyncMode.DeltaEpisode

- [ ] **Descrição:** Renomear o enum SyncMode.Episode para SyncMode.DeltaEpisode em todos os lugares.
- [ ] **Arquivos:**
  - src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs (enum SyncMode)
  - src/PlexAutoplay.Api/Endpoints/PlexEndpoints.cs (switch de modo)
  - src/PlexAutoplay.Infrastructure/Sync/SynchronizationBackgroundService.cs (switch de trigger-to-mode)
- [ ] **Critério de aceite:** Nenhum referência a SyncMode.Episode remanescentes. Build passa sem erros de compilação.

## Task 3: Adicionar dedup de jobs DeltaEpisode

- [ ] **Descrição:** No SynchronizationBackgroundService.TryProcessQueuedJobAsync, antes de rodar um job com SyncMode.DeltaEpisode, remover jobs pendentes da mesma série que já estejam na fila.
- [ ] **Arquivo:** src/PlexAutoplay.Infrastructure/Sync/SynchronizationBackgroundService.cs
- [ ] **Critério de aceite:**
  - Se job de episode é enfileirado e já existe outro job pendente da mesma série, o antigo é removido
  - Jobs de diferentes fontes (watcher, websocket, manual) da mesma série são dedupados
  - Simplificação inicial: remover todos jobs pendentes com trigger watcher ou websocket antes de executar qualquer job DeltaEpisode

## Task 4: Unit tests

- [ ] **Descrição:** Adicionar testes unitários para o novo comportamento
- [ ] **Arquivo:** tests/PlexAutoplay.Tests/EpisodeFilteringTests.cs
- [ ] **Testes:**
  - EpisodeRatingKey bate: episodio processado
  - EpisodeRatingKey nao bate: episodio ignorado
  - DeltaEpisode: only processa target episode
