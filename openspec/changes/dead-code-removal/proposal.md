# Proposal

## Why

O projeto `plex-autoplay` passou por várias versões e iterações. O histórico de commits mostra múltiplas abordagens para sincronização (SimpleSyncUseCase → SynchronizationUseCase → FileSystemAwareSyncUseCase → UnifiedSyncUseCase), o que resultou em código morto acumulando ao longo do tempo. Além disso, componentes Vue template e arquivos de boilerplate permanecem sem referência.

Isso aumenta a carga cognitiva, confunde desenvolvedores novatos e aumenta a superfície de manutenção.

## What Changes

### Backend (.NET)

- **Remover `SimpleSyncUseCase.cs`** — nunca registrado no DI, nunca referenciado. Substituído por `UnifiedSyncUseCase` e `FileSystemAwareSyncUseCase`.
- **Remover `Domain/ProcessInfoService.cs`** — duplicata concreta da `Infrastructure/Platform/ProcessInfoService.cs`. Apenas a do Infrastructure é registrada no DI.
- **Manter `SynchronizationUseCase.cs`** — ainda referenciado no `DashboardEndpoints.cs` para backward compatibility.

### Frontend (Vue)

- **Remover `components/SyncButton.vue`** — componente nunca importado em nenhum arquivo `.vue` ou `.ts`.
- **Remover `components/UserMenu.vue`** — componente nunca importado em nenhum arquivo `.vue` ou `.ts`.
- **Remover `src/counter.ts`** — boilerplate do template Vite, nunca importado.

## Capabilities

### Modified Capabilities
- `code-base`: Limpeza de código morto, reduzindo complexidade desnecessária.

## Impact

- **Backend**: -1 use case, -1 entity file (Domain/ProcessInfoService.cs)
- **Frontend**: -2 componentes, -1 arquivo utilitário
- **Sem breaking changes** — tudo removido é código morto (não referenciado)
- **Build**: deve passar sem alterações, já que código removido é inválido (não referenciado)
