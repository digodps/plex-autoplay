# Proposal

## Why

A página de Trace (`TraceView.vue`) exibe contadores em tempo real: **Processados**, **Ignorados** (Skipped), **Erros**. Estes valores vêm do stream SSE (`/api/sync/trace/{jobId}/stream`) que lê os campos `Processed`, `Skipped`, `Errors` do `ScanJob`.

**Problema:** O contador "Ignorados" (Skipped) não atualiza em tempo real durante a sincronização.

**Causa raiz:** 
- Em `FileSystemAwareSyncUseCase.RunAsync`, quando episódios são pulados (já têm marcadores, arquivo não encontrado), o código incrementa o contador local `episodesSkipped++` mas **não chama** `_scanJobs.UpdateTrace` com `skippedDelta: 1`.
- O mesmo ocorre em `UnifiedSyncUseCase`.
- O stream SSE só envia atualização quando `job.UpdatedAt > lastUpdatedAt || job.CurrentStep != lastStep`. Sem o delta, o `UpdatedAt` não reflete a mudança de contadores.

Os contadores `Processed` e `Errors` **já funcionam** em tempo real:
- `processedDelta: 1` é passado no trace "markers:episode" com status "completed" (linha 482)
- `errorsDelta: 1` é passado no trace "markers:episode" com status "error" (linha 516)

Falta apenas o `skippedDelta` para episódios pulados.

## What Changes

1. **FileSystemAwareSyncUseCase.cs**: Adicionar `skippedDelta: 1` nas chamadas `UpdateTrace` quando episódio é pulado:
   - Linha ~288: Episódio já tem marcadores (intro + credits)
   - Linha ~302: Episódio só tem intro (credits faltando)
   - Linha ~329: Arquivo não encontrado no disco

2. **UnifiedSyncUseCase.cs**: Adicionar `skippedDelta: 1` na chamada `UpdateTrace` quando episódio é pulado (linha ~242)

3. O `SyncTraceUpdater.UpdateTrace` já suporta `skippedDelta` - basta passar o parâmetro.

## Capabilities

### Modified Capabilities
- `trace-monitoring`: Contador "Ignorados" atualiza em tempo real durante sync

### New Capabilities
- (nenhuma)

## Impact

- **Arquivos modificados**: 
  - `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs`
  - `src/PlexAutoplay.Application/UseCases/UnifiedSyncUseCase.cs`
- **Traduções**: Nenhuma
- **Dependências**: Nenhuma nova dependência
- **Sistemas afetados**: Backend (.NET) - lógica de trace; Frontend (Vue) - sem mudanças (já lê `trace.skipped`)
- **Docs**: Nenhum - correção de bug

## Acceptance Criteria

1. Iniciar sincronização (qualquer modo: All, Library, Series, Episode)
2. Acompanhar página Trace em tempo real
3. Quando episódios são pulados (já têm marcadores / arquivo não encontrado), o contador "Ignorados" deve incrementar **imediatamente** no card de resumo (linha 411-417 do TraceView.vue)
4. Verificar que "Processados" e "Erros" continuam funcionando como antes