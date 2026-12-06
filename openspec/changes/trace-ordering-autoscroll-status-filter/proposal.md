# Proposal

## Why

A visualização de trace (`TraceView.vue` + componentes `TimelinePanel`, `TablePanel`, `ConsolePanel`) exibe entradas de sincronização mas apresenta problemas de usabilidade:

1. **Ordenação inconsistente**: Os itens do trace aparecem apenas por timestamp, sem possibilidade de ordenar pelo status (ex.: erros primeiro).
2. **Sem auto-scroll**: No modo Timeline, o usuário precisa rolar manualmente para ver novos itens em tempo real — não há auto-scroll como no Console (`ConsolePanel.vue` já tem).
3. **Sem ordenação por status**: Itens críticos (error) se perdem entre processados/skipped — difícil diagnóstico rápido.
4. **Sem filtro por teste**: Não há como filtrar o trace por tipo de evento/teste (processing, detected, skipped, error) — só filtros genéricos de nível/traceId.

Para melhorar a experiência de monitoramento de sincronização, precisamos de ordenação por status, auto-scroll no timeline, e filtro por tipo de teste.

## What Changes

- **Ordenação por status**: Novo seletor no FilterBar para ordenar por status (`error → processing → detected → skipped`).
- **Auto-scroll no Timeline**: `TimelinePanel` adquire auto-scroll via `useConsoleScroll` — acompanha novos itens automaticamente.
- **Ordenação de itens do trace**: Timeline ordena por status crítico primeiro, depois por timestamp.
- **Filtro por teste**: Novo campo de filtro no FilterBar para filtrar por `EventType` (processing/detected/skipped/error).

## Capabilities

### Modified Capabilities
- `trace-monitoring`: Ordenação por status, auto-scroll no timeline, filtro por tipo de teste

### New Capabilities
- (nenhuma — melhorias em capacidades existentes)

## Impact

- **Novos arquivos**: `src/PlexAutoplay.Web/src/composables/useTraceOrdering.ts`, `src/PlexAutoplay.Web/src/composables/useTraceFilters.ts`
- **Arquivos estendidos**: `src/PlexAutoplay.Web/src/composables/useConsoleScroll.ts`, `src/PlexAutoplay.Web/src/composables/useTelemetryFilters.ts`, `src/PlexAutoplay.Web/src/components/TimelinePanel.vue`, `src/PlexAutoplay.Web/src/components/FilterBar.vue`, `src/PlexAutoplay.Web/src/components/TablePanel.vue`, `src/PlexAutoplay.Web/src/views/TraceView.vue`, `src/PlexAutoplay.Web/src/views/TelemetryView.vue`
- **Traduções**: `pt-BR.json`, `en.json`, `es.json`
- **Dependências**: Nenhuma nova dependência
- **Sistemas afetados**: apenas SPA Vue 3 (frontend) — camada de API inalterada
- **Docs**: Nenhum — melhoria de UX
