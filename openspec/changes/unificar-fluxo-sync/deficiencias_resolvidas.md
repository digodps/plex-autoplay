# Deficiências Resolvidas — Goldfish Review

> Registro das deficiências identificadas pelos revisores Goldfish (A/S/C) e sua resolução.
> Formato: **ID**: Descrição | **Status**: aceito/rejeitado/parcial | **Ação**: O que foi feito

---

## Goldfish A — Arquitetura

### A-01: Interface IScanJobRepository não expõe RemovePendingJobsForEpisodeAsync
**Descrição:** O design propõe adicionar dedup via `RemovePendingJobsForEpisodeAsync` na interface, mas isso cria acoplamento desnecessário. O `ScanJob` já tem `CurrentSeriesKey` — pode-se usar query existente.
**Classificação:** aceito
**Resolução:** Usar método existente `RemovePendingJobsBySourceAsync` ou adicionar filtro por `CurrentSeriesKey` no repositório sem nova interface.

### A-02: SyncMode.DeltaEpisode quebraria compatibilidade com API externa
**Descrição:** Se clientes externos chamam POST /api/sync/run com `"Mode": "Episode"`, renomear o enum quebraria.
**Classificação:** aceito
**Resolução:** Manter `Episode` como alias no enum (ou deprecar com `[Obsolete]`), mas o switch no endpoint mapeia ambos para `DeltaEpisode` internamente.

### A-03: EpisodeRatingKey → SeriesRatingKey mapping para dedup
**Descrição:** Para dedup jobs da mesma série, precisa do SeriesRatingKey. O job tem CurrentSeriesKey? Se não, precisa buscar via Plex API.
**Classificação:** aceito
**Resolução:** O job já tem `CurrentSeriesKey` preenchido pelo `PlexWebSocketListener` e `MediaFileWatcherService`. Usar esse campo diretamente.

---

## Goldfish S — SOLID

### S-01: FileSystemAwareSyncUseCase viola SRP — filtro de episódio misturado com lógica de scan
**Descrição:** O filtro `if (request.Mode == SyncMode.DeltaEpisode && ...)` dentro do loop de episódios mistura responsabilidade de "saber qual episódio processar" com "como processar".
**Classificação:** aceito
**Resolução:** Extrair método `ShouldProcessEpisode(request, plexEp)` que encapsula a regra de negócio. Mantém o loop limpo.

### S-02: SynchronizationBackgroundService faz dedup — responsabilidade fora do serviço
**Descrição:** O background service não deveria saber regras de dedup de negócio; isso pertence ao repositório ou a um policy/strategy.
**Classificação:** parcial
**Resolução:** Mover lógica para `IScanJobRepository.CleanupPendingDeltaEpisodeJobsAsync(seriesKey)` — mantém no repo, background service só chama.

### S-03: Enum SyncMode com DeltaEpisode — violação de OCP se novos modos precisarem
**Descrição:** Adicionar valores ao enum força recompilação de todos consumidores. Melhor: strategy pattern.
**Classificação:** rejeitado
**Resolução:** Enum é simples e estável. OCP não justifica complexidade extra aqui. Se crescer, refatorar depois.

---

## Goldfish C — Clean Code

### C-01: EpisodeRatingKey string — magic string sem validação
**Descrição:** `EpisodeRatingKey` é string nua. Deveria ser value object `EpisodeRatingKey` com validação de formato Plex.
**Classificação:** aceito
**Resolução:** Criar `EpisodeRatingKey` record com `TryParse` ou validar no construtor do `SyncRequest`.

### C-02: Logs duplicados — Trace + Log info no mesmo ponto
**Descrição:** O código faz `_scanJobs.UpdateTrace(...)` e `_logger.LogInformation(...)` no mesmo bloco. Redundância.
**Classificação:** aceito
**Resolução:** Manter só trace (que já vai pro log via job logs). Remover logger direto duplicado.

### C-03: Variável `targetSeries` nullable sem guard clause clara
**Descrição:** Em `RunAsync`, `targetSeries` pode ser null mas é usado sem check explícito em alguns caminhos.
**Classificação:** aceito
**Resolução:** Adicionar `if (request.Mode == SyncMode.DeltaEpisode && string.IsNullOrEmpty(request.EpisodeRatingKey)) return Fail("EpisodeRatingKey required")` no início.

### C-04: Tasks.md não reflete S-01 extração de método
**Descrição:** Task 1 não menciona extração de `ShouldProcessEpisode`.
**Classificação:** aceito
**Resolução:** Atualizar Task 1 para incluir extração do método helper.

---

## Resumo de Ações

| ID | Ação | Arquivo(s) |
|----|------|------------|
| A-01 | Usar `CurrentSeriesKey` do job para dedup, não novo método interface | `SynchronizationBackgroundService.cs`, `IScanJobRepository.cs` |
| A-02 | Manter `Episode` como alias/deprecar no enum, mapear para `DeltaEpisode` | `FileSystemAwareSyncUseCase.cs`, `PlexEndpoints.cs` |
| A-03 | Usar `CurrentSeriesKey` já populado no job | `SynchronizationBackgroundService.cs` |
| S-01 | Extrair `ShouldProcessEpisode` helper | `FileSystemAwareSyncUseCase.cs` |
| S-02 | Mover dedup para repo `CleanupPendingDeltaEpisodeJobsAsync` | `IScanJobRepository.cs`, `SqliteScanJobRepository.cs` |
| C-01 | Criar value object `EpisodeRatingKey` | Novo arquivo `Domain/ValueObjects/EpisodeRatingKey.cs` |
| C-02 | Remover logs duplicados | `FileSystemAwareSyncUseCase.cs` |
| C-03 | Guard clause para EpisodeRatingKey required | `FileSystemAwareSyncUseCase.cs` |
| C-04 | Atualizar Task 1 | `tasks.md` |

