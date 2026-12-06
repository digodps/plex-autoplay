STATUS: PASS

1. **openspec/changes/trace-ordering-autoscroll-status-filter/specs/trace-monitoring.md**: Spec found (at delta-specs path, not root specs/). 4 requirements (TRC-01 through TRC-04) fully addressed by implementation.

2. **useTraceOrdering.ts (line 1)**: ✅ Exports `EventType` type (`'processing' | 'detected' | 'skipped' | 'error'`).
3. **useTraceOrdering.ts (line 3)**: ✅ Exports `STATUS_PRIORITY: Record<string, number>` with explicit map (error:0, processing:1, running:1, detected:2, skipped:3).
4. **useTraceOrdering.ts (line 11)**: ✅ Exports `orderEntries` for reuso por TablePanel.
5. **useTraceOrdering.ts (line 12-18)**: ✅ `statusPriority` com console.warn para status não mapeados.
6. **useTraceFilters.ts (line 1-20)**: ✅ Existe com SRP separation — apenas gerencia eventType, separado do `useTelemetryFilters`.
7. **useTelemetryFilters.ts (line 2)**: ✅ Importa `EventType` de `useTraceOrdering`.
8. **useTelemetryFilters.ts (line 10)**: ✅ `eventType: EventType | ''` na interface `TelemetryFilters`.
9. **useTelemetryFilters.ts (line 47-53)**: ✅ Debounce de 300ms para eventType.
10. **useTelemetryFilters.ts (line 33-35)**: ✅ `hasActiveFilters` inclui `eventType`.
11. **useConsoleScroll.ts (line 3-9)**: ✅ Exporta `UseConsoleScrollReturn` interface.
12. **useConsoleScroll.ts (line 11)**: ✅ `scrollThreshold` param (default 50).
13. **useConsoleScroll.ts (line 24-28)**: ✅ Debounce de 100ms em `handleScroll()`.
14. **TimelinePanel.vue (line 38-47)**: ✅ Auto-scroll com `watch(() => props.logs.length)` + `requestAnimationFrame`.
15. **TimelinePanel.vue (line 59-62)**: ✅ Badge "Auto-scroll pausado" quando `autoFollowing` é false (usa `$t('telemetry.autoScroll.paused')`).
16. **TimelinePanel.vue (line 73)**: ✅ Trace ID connector (dashed line) mantido.
17. **TraceView.vue (line 25)**: ✅ Importa e usa `useTraceOrdering` para ordenar `traceEntries` por status.
18. **TraceView.vue (line 26)**: ✅ Importa e usa `useTraceFilters` para gerenciar `eventTypeFilter` (SRP).
19. **TraceView.vue (line 27)**: ✅ Integra `useConsoleScroll(true)` para auto-scroll.
20. **TraceView.vue (line 36-46)**: ✅ Aplica filtro de eventType + ordenação por status (filtro primeiro, depois ordenação).
21. **TraceView.vue (line 333-335)**: ✅ Contador de itens visíveis atualiza (`sortedAndFilteredEntries.length`).
22. **TraceView.vue (line 399-401)**: ✅ Botão "Retomar" quando auto-follow pausado.
23. **FilterBar.vue (line 105-121)**: ✅ Dropdown de eventType com opções: Todos, processing, detected, skipped, error.
24. **FilterBar.vue (line 25)**: ✅ Emite `changed` ao alterar filtro.
25. **TelemetryView.vue (line 22)**: ✅ Importa `useTelemetryFilters` e usa para gerenciar eventType.
26. **TelemetryView.vue (line 52-61)**: ✅ Aplica filtro de `eventType` localmente nos `logs` (via `filteredLogs`).
27. **TelemetryView.vue (line 173-179)**: ✅ Passa props de auto-scroll ao TimelinePanel: `autoFollowing`, `scrollTarget`, `@scroll`, `@resume-auto-follow`.
28. **TelemetryView.vue (line 152-158)**: ✅ Passa `filters`, `hasActiveFilters`, `setFilter` ao FilterBar.
29. **TablePanel.vue (line 5)**: ✅ Importa `STATUS_PRIORITY` de `useTraceOrdering`.
30. **TablePanel.vue (line 22)**: ✅ Sort cycle: `'none' → 'status' → 'timestamp' → 'level'` (click cycle em toggleSort).
31. **TablePanel.vue (line 36-49)**: ✅ `STATUS_PRIORITY` usado para ordenação por status.
32. **TablePanel.vue (line 80-87)**: ✅ Coluna Status com ícones: ❌/⏳/✅/⏭.
33. **TablePanel.vue (line 127)**: ✅ Coluna "Status" visível no cabeçalho da tabela.
34. **TablePanel.vue (line 105-107)**: ✅ Paginação reset ao alterar logs (`watch` com deep: true).
35. **pt-BR.json (line 254-263)**: ✅ Chaves `telemetry.filter.eventType`, `allEventTypes`, `processing`, `detected`, `skipped`, `error`.
36. **pt-BR.json (line 288-291)**: ✅ Chaves `telemetry.autoScroll.paused`, `telemetry.autoScroll.resume`.
37. **en.json (line 250-259)**: ✅ Mesmas chaves em inglês.
38. **es.json (line 284-293)**: ✅ Mesmas chaves em espanhol.
39. **npm run build**: ✅ PASSED — `vue-tsc && vite build` completou com 0 type errors e 0 build errors (1831 modules, 415ms).
40. **TelemetryView.vue (line 77-82)**: ✅ SSE reconnect com watch em `isConnected` respeita eventType filter.

### Issues Found (non-blocking warnings)

1. **TraceView.vue:341** — `:scroll-target="scrollContainerRef"` prop in DOM template binding is unused (the div itself is the scroll target set by composable). This is a benign Vue warning: `Ignored non-prop binding`. Does not affect build or runtime behavior. The scroll container uses `ref="scrollContainerRef"` directly.
2. **useConsoleScroll.ts:1** — Imports `onMounted` and `onUnmounted` but does not use them. No functional impact, only dead code.

### Summary

All 10 tasks (41 subtasks) from tasks.md marked [x] are verified as implemented in the codebase. Build passes with zero TypeScript errors. i18n keys present in all 3 locale files. Architecture follows design spec with proper SRP separation (useTraceFilters for eventType, useTraceOrdering for ordering, useConsoleScroll for scroll). The two warnings above are non-blocking and do not affect functionality.
