# Spec Delta

## MODIFIED Requirements

### Requirement: Sync endpoint requires authentication
**FULL UPDATED TEXT** (unchanged — behavior is the same):
The system SHALL require a valid access token for the /api/sync/run endpoint.

#### Scenario: Unauthenticated sync request rejected
- **WHEN** a request is made to /api/sync/run without a valid token
- **THEN** the system returns 401 Unauthorized

## ADDED Requirements

### Requirement: Watcher reload endpoint
O sistema SHALL expor um endpoint `POST /api/sync/watcher/reload` que para todos os FileSystemWatchers ativos e reinicia com os `MediaRoots` atuais das configurações.

#### Scenario: Reload com MediaRoots válidos
- **WHEN** um usuário autenticado envia `POST /api/sync/watcher/reload`
- **THEN** os watchers antigos são parados, novos watchers são criados para os `MediaRoots` do `AppSettings`, e a resposta é `200 OK`

#### Scenario: Reload sem autenticação
- **WHEN** uma requisição é feita a `POST /api/sync/watcher/reload` sem token
- **THEN** o sistema retorna `401 Unauthorized`

#### Scenario: Reload com MediaRoots inválidos
- **WHEN** os `MediaRoots` configurados contêm caminhos inexistentes
- **THEN** o reload falha silenciosamente (watchers não são criados para raízes inválidas) e retorna `200 OK`

### Requirement: Sync run usa filesystem-first ao invés de Plex-first
O endpoint `POST /api/sync/run` SHALL criar um job que executa `FileSystemAwareSyncUseCase` ao invés de `UnifiedSyncUseCase`.

#### Scenario: Job manual executa filesystem-first
- **WHEN** o usuário envia `POST /api/sync/run` com mode `All`
- **THEN** o job cria um `ScanJob` com `Trigger = "manual"` que executa varredura filesystem-first

#### Scenario: Job manual mantém compatibilidade de parâmetros
- **WHEN** o usuário envia `POST /api/sync/run` com `LibraryKey`, `SeriesKey` ou `EpisodeRatingKey`
- **THEN** o sistema respeita os filtros aplicados ao modo filesystem-first

