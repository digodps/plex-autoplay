# Tasks: trace-ordering-autoscroll-status-filter

## 1. New Composables & Types

- [x] 1.1 Criar `src/PlexAutoplay.Web/src/composables/useTraceOrdering.ts`
  - `EventType` type: `'processing' | 'detected' | 'skipped' | 'error'`
  - `STATUS_PRIORITY: Record<string, number>` — explicit map com console.warn para status não mapeados
  - `statusPriority(status)`: retorna prioridade numérica
  - `orderEntries(entries, sortBy)`: pré-computa timestamps (`Date.parse`) para performance, ordena por status priority + timestamp desc
  - Exportar `STATUS_PRIORITY` e `orderEntries` para reuso em TablePanel

- [x] 1.2 Criar `src/PlexAutoplay.Web/src/composables/useTraceFilters.ts`
  - `useTraceFilters(initialEventType)`: SRP separation — filtra por eventType
  - `setEventType(value)`, `clearEventType()`, `hasActiveFilters`
  - Tipado com `EventType` (não string raw)

## 2. Extend useTelemetryFilters

- [x] 2.1 Importar `EventType` de `useTraceOrdering`
- [x] 2.2 Adicionar `eventType: EventType` à interface `TelemetryFilters` (tipada, não raw string)
- [x] 2.3 Adicionar `eventType` ref, watch, reset, setFilter em `useTelemetryFilters.ts`
- [x] 2.4 Atualizar `hasActiveFilters` para incluir `eventType`
- [x] 2.5 Debounce de 300ms para `eventType` (mesmo padrão do `text`)

## 3. Extend useConsoleScroll

- [x] 3.1 Adicionar `scrollThreshold` param (default 50) e debounce de 100ms em `handleScroll()`
- [x] 3.2 Exportar interface `UseConsoleScrollReturn` para tipagem de props
- [x] 3.3 Manter compatibilidade com ConsolePanel existente

## 4. TraceView.vue — Ordenação + Filtro + Auto-Scroll

- [x] 4.1 Importar e usar `useTraceOrdering` para ordenar `traceEntries` por status antes de renderizar
- [x] 4.2 Importar e usar `useTraceFilters` para gerenciar eventTypeFilter (SRP)
- [x] 4.3 Integrar `useConsoleScroll(true)` para auto-scroll na timeline
  - Adicionar `scrollTarget` ref para a div scrollável (do composable)
  - Chamar `scrollToBottom()` após cada SSE update quando `autoFollowing.value`
  - Chamar `handleScroll()` no evento `@scroll` do container
- [x] 4.4 Adicionar botão "Retomar" quando auto-follow pausado (mesmo padrão do ConsolePanel)
- [x] 4.5 Aplicar filtro de eventType + ordenação por status (filtro primeiro, depois ordenação)
- [x] 4.6 Contador de itens visíveis atualiza ao filtrar

## 5. FilterBar.vue — Novo Filtro EventType

- [x] 5.1 Importar `EventType` type de `useTraceOrdering`
- [x] 5.2 Adicionar campo `eventType` na interface `TelemetryFilters` (via import)
- [x] 5.3 Adicionar dropdown de tipo de evento no template:
  - Opções: Todos, processing, detected, skipped, error
  - Responsivo: min-w-[150px], flex-wrap
- [x] 5.4 Emit `changed` ao alterar filtro
- [x] 5.5 Limpar filtro aparece no botão de reset existente

## 6. TelemetryView.vue — Integrar Filtros

- [x] 6.1 Importar `useTraceFilters` e usar para gerenciar eventType (SRP — não filtra diretamente)
- [x] 6.2 Passar `eventType` ao `FilterBar` via `setEventType` do composable
- [x] 6.3 Aplicar filtro de `eventType` localmente nos `logs` antes de repassar para `TimelinePanel`
- [x] 6.4 Passar props de auto-scroll para `TimelinePanel`:
  - `autoFollowing`, `scrollTarget`, `@scroll`, `@resume-auto-follow`
- [x] 6.5 Garantir que reconnect do SSE respeite `eventType` filter aplicado localmente

## 7. TimelinePanel.vue — Auto-Scroll

- [x] 7.1 Adicionar props: `autoFollowing: boolean`, `scrollTarget: Ref<HTMLElement | null>`, `onScroll: () => void`
- [x] 7.2 Adicionar container scrollável interno com `ref` e classe `overflow-y-auto max-h-[32rem]`
- [x] 7.3 `watch(() => logs.value.length)` → `scrollToBottom()` via `requestAnimationFrame`
- [x] 7.4 `@scroll="onScroll"` para chamar handler do composable que pausa auto-follow
- [x] 7.5 Badge "Auto-scroll pausado" quando `autoFollowing` é false
- [x] 7.6 Manter comportamento atual de trace ID connector (dashed line)

## 8. TablePanel.vue — Ordenação por Status

- [x] 8.1 Importar `STATUS_PRIORITY` e `orderEntries` de `useTraceOrdering` (single source of truth)
- [x] 8.2 Adicionar coluna "Status" na tabela com ícones (❌/⏳/✅/⏭)
- [x] 8.3 `sortColumn` state: `'none' | 'status' | 'timestamp' | 'level'`
  - Click cycle: none → status (error first) → timestamp desc → nível asc → loop
  - Primeiro click ativa ordenação (inicia com `none`)
- [x] 8.4 `orderEntries()` do composable aplicado quando sortColumn é 'status'
- [x] 8.5 Paginação funciona corretamente após ordenação

## 9. i18n — Traduções

- [x] 9.1 Adicionar ao `pt-BR.json`:
  - `telemetry.filter.eventType`: "Tipo de evento"
  - `telemetry.filter.allEventTypes`: "Todos"
  - `telemetry.autoScroll.paused`: "Auto-scroll pausado"
  - `telemetry.autoScroll.resume`: "Retomar"
- [x] 9.2 Adicionar ao `en.json` (mesmas chaves em inglês)
- [x] 9.3 Adicionar ao `es.json` (traduções em espanhol)

## 10. Build & Validation

- [x] 10.1 Rodar `npm run build` no frontend — zero errors
- [x] 10.2 Verificar TypeScript types estão consistentes
- [x] 10.3 Verificar que `data-testid` attributes funcionais para e2e tests
- [x] 10.4 Validar responsividade em mobile (filters colapsam)
- [x] 10.5 Testar manualmente: ordenação, auto-scroll, filtros
