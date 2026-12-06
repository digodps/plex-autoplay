# Proposal

## Why

A tela de Trace (sincronização) atualmente inicia apenas um scan no modo `All`,
que processa todas as séries e episódios do disco, pulando apenas os que já têm
ambos os marcadores (intro + créditos). Não há opção de forçar um rescanner
completo (reprocessar tudo mesmo com marcadores existentes) nem de escanear
apenas os episódios novos (sem marcadores).

Quando um scan falha parcial ou o usuário precisa corrigir marcadores, é necessário
um jeito rápido de: (1) reprocessar tudo do zero, (2) ou apenas o que está
pendente de marcadores.

## What Changes

- **Novo modo `ForceAll`**: ignora marcadores existentes e processa TODOS os
  episódios novamente. Útil para corrigir marcadores detectados erroneamente.
- **Novo modo `DeltaOnly`**: processa APENAS episódios sem ambos os marcadores
  (intro e/ou créditos faltando). Pula os que já têm ambos.
- **Novo modo `PartialOnly`**: processa apenas episódios com marcador
  faltante (tem intro mas não créditos, ou vice-versa).
- **UI na tela Trace**: dropdown de modo de scan antes de iniciar:
  - `Padrão (All)` — comportamento atual
  - `Forçar tudo (Force)` — rescan completo, ignora marcadores existentes
  - `Apenas novos (Delta)` — apenas episódios sem marcadores
  - `Marcadores faltantes` — apenas episódios com marcadores parciais
- **API**: endpoint `POST /api/sync/run` aceita novo campo `ScanMode`:
  `All` (default), `ForceAll`, `DeltaOnly`, `DeltaWithExisting`.
- **Backend**: `SyncMode` enum ganha `ForceAll`, `DeltaOnly`, `DeltaWithExisting`.
  A lógica de skip no `FileSystemAwareSyncUseCase` é alterada para respeitar
  o modo (em `ForceAll` não pula nenhum; em `DeltaOnly` pula só os que têm
  ambos; em `DeltaWithExisting` pula só os que têm ambos ou nenhum).

## Capabilities

### New Capabilities
- `sync-scan-modes`: Novos modos de scan (ForceAll, DeltaOnly, PartialOnly) no backend via novo enum `ScanForceMode`.
- `trace-scan-ui`: Dropdown de modo de scan na tela Trace, com label acessível e confirmação para ForceAll.

### Modified Capabilities
- (nenhuma capability existente é alterada)

## Impact

- **Backend**: `ScanForceMode` enum novo (+4 valores), `ShouldSkipEpisode(scanForce, hasIntro, hasCredits)` no
  `FileSystemAwareSyncUseCase` (nova lógica de decisão de skip sem estado mutável), `SyncRequest`
  no `PlexEndpoints.cs` (+campo `ScanMode`).
- **Frontend**: `TraceView.vue` (+dropdown de modo, i18n), `useApi.ts` (+campo
  `scanMode` no request de sync).
- **Sem breaking changes**: modo default continua `All` (mesmo comportamento).
