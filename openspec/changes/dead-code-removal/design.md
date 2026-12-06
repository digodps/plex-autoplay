# Design Document: dead-code-removal

## Objective

Remover código morto acumulado ao longo de múltiplas versões do projeto plex-autoplay, sem alterar comportamento externo.

## Dead Code Inventory

### Backend (.NET)

| Arquivo | Motivo | Verificação |
|---------|--------|-------------|
| `src/PlexAutoplay.Application/UseCases/SimpleSyncUseCase.cs` | Nunca registrado no DI, nunca referenciado por nenhum outro arquivo | `grep -rl SimpleSyncUseCase` retorna apenas o próprio arquivo |
| `src/PlexAutoplay.Domain/ProcessInfoService.cs` | Duplicata concreta de `Infrastructure/Platform/ProcessInfoService.cs`. Apenas a do Infrastructure é registrada no DI (`ServiceCollectionExtensions.cs:190`) | DI registra `Infrastructure.Platform.ProcessInfoService`, nunca `Domain.ProcessInfoService` |

### Frontend (Vue)

| Arquivo | Motivo | Verificação |
|---------|--------|-------------|
| `src/PlexAutoplay.Web/src/components/SyncButton.vue` | Nenhum import encontrado | `grep -rl SyncButton` sem matches |
| `src/PlexAutoplay.Web/src/components/UserMenu.vue` | Nenhum import encontrado | `grep -rl UserMenu` sem matches |
| `src/PlexAutoplay.Web/src/counter.ts` | Boilerplate do template Vite, nunca importado | `grep -rl counter` sem matches fora do próprio arquivo |

### Mantidos (não são mortos)

- `SynchronizationUseCase.cs` — Referenciado em `DashboardEndpoints.cs:101` e registrado no DI
- `CatalogSyncUseCase.cs` — Referenciado em `SynchronizationUseCase.cs` e registrado no DI

## Execution Plan

1. Remover cada arquivo identificado individualmente
2. Após cada remoção, validar que `grep -rl` não retorna referências
3. Rodar `dotnet build` após remoções backend
4. Rodar `npm run build` após remoções frontend
5. Executar `openspec validate dead-code-removal --strict`

## Expanded Verification (Goldfish Review Complementar)

Busca estendida complementando `grep -rl` para cobrir falsos negativos:

| Arquivo | `grep -rl` | Testes (.cs/.ts/.vue) | Vue dynamic import | Router | Main entry | Resultado |
|---------|-----------|----------------------|-------------------|--------|------------|-----------|
| SimpleSyncUseCase | 0 refs | 0 refs em ./tests | N/A (C#) | N/A | N/A | **MORTO ✅** |
| Domain/ProcessInfoService | 0 refs (DI registra Infrastructure) | 0 refs em ./tests | N/A | N/A | N/A | **MORTO ✅** |
| SyncButton.vue | 0 refs | 0 refs | 0 refs | 0 refs | 0 refs | **MORTO ✅** |
| UserMenu.vue | 0 refs | 0 refs | 0 refs | 0 refs | 0 refs | **MORTO ✅** |
| counter.ts | 0 refs | 0 refs | 0 refs | 0 refs | 0 refs | **MORTO ✅** |

Busca complementar executada: `grep -rn "SimpleSync\|SyncButton\|UserMenu\|counter\.ts\|Domain\.ProcessInfoService"` em todos os arquivos .cs, .ts, .vue, .js do projeto. **Zero referências dinâmicas encontradas.**

## Risk Assessment

**Baixo risco** — Todos os arquivos removidos são não referenciados. Build irá falhar se qualquer referência for esquecida, funcionando como gate de segurança.
