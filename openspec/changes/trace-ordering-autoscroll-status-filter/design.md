# Design: Trace Ordering, Auto-Scroll, Status Filter

## Overview

This change enhances the sync trace display (both `TraceView.vue` and `TelemetryView.vue`) with:
1. Status-based ordering of trace items
2. Auto-scroll in the timeline panel
3. Event type filter in the filter bar

## Architecture

```
TraceView.vue
├── useTraceOrdering.ts (NEW composable)
│   ├── STATUS_PRIORITY: Record<string, number> — explicit map
│   ├── EventType: type alias — 'processing' | 'detected' | 'skipped' | 'error'
│   ├── useTraceFilters() — NEW: filtrar logs por eventType (SRP separation)
│   ├── statusPriority() — retorna prioridade, console.warn para valores desconhecidos
│   └── orderEntries(entries, sortBy) — pré-computa timestamps para performance
├── useConsoleScroll.ts (EXTEND)
│   ├── Exporta interface UseConsoleScrollReturn
│   ├── handleScroll() com debounce de 100ms
│   └── scrollThreshold configurável (default 50px)
├── Timeline list
│   ├── Usa composable useConsoleScroll (fonte única de verdade — não há duplo ownership)
│   ├── scrollTarget ref do composable
│   ├── autoFollowing state do composable
│   └── scrollToBottom() via rAF
├── eventTypeFilter (via useTraceFilters composable)
└── useTelemetryFilters.ts (EXTEND)
    └── eventType: EventType (tipado)
```

## New Composable: useTraceOrdering

```typescript
// src/PlexAutoplay.Web/src/composables/useTraceOrdering.ts
export type EventType = 'processing' | 'detected' | 'skipped' | 'error'

export const STATUS_PRIORITY: Record<string, number> = {
  error: 0,
  processing: 1,
  running: 1,
  detected: 2,
  skipped: 3,
}

export function useTraceOrdering() {
  function statusPriority(status?: string): number {
    const normalized = status?.toLowerCase() ?? ''
    const priority = STATUS_PRIORITY[normalized]
    if (priority === undefined) {
      console.warn(`[useTraceOrdering] Status não mapeado: "${status}", usando prioridade padrão (99)`)
    }
    return priority ?? 99
  }

  function orderEntries<T extends { status?: string; timestamp?: string }>(
    entries: T[],
    sortBy: 'status' | 'timestamp' | 'none' = 'status'
  ): T[] {
    const sorted = entries.map(e => ({
      ...e,
      _ts: Date.parse(e.timestamp ?? '0')
    }))
    if (sortBy === 'status') {
      sorted.sort((a, b) => {
        const priorityA = statusPriority(a.status)
        const priorityB = statusPriority(b.status)
        if (priorityA !== priorityB) return priorityA - priorityB
        return (b as any)._ts - (a as any)._ts
      })
    }
    // Remove internal field after sorting
    return sorted.map(({ _ts, ...rest }) => rest as T)
  }

  return { statusPriority, orderEntries }
}
```

## New Composable: useTraceFilters

```typescript
// src/PlexAutoplay.Web/src/composables/useTraceFilters.ts
import { ref, computed } from 'vue'
import type { EventType } from './useTraceOrdering'

export function useTraceFilters(initialEventType: EventType = '') {
  const eventType = ref<EventType | ''>(initialEventType)

  const hasActiveFilters = computed(() => Boolean(eventType.value))

  function setEventType(value: EventType | '') {
    eventType.value = value
  }

  function clearEventType() {
    eventType.value = ''
  }

  return { eventType, hasActiveFilters, setEventType, clearEventType }
}
```

## TraceView.vue Changes

### Auto-scroll integration
- Add `useConsoleScroll(true)` for the timeline container
- Wrap the scrollable area with the ref
- On SSE update → `scrollToBottom()` when `autoFollowing.value`
- On user scroll → `handleScroll()` to pause/resume
- Add resume button when auto-follow is paused

### Status-based ordering
- Sort `traceEntries` by status priority before rendering
- Use `useTraceOrdering` composable
- Maintain reverse insertion order within same status

### Event type filter
- Add `eventTypeFilter` ref
- Filter `traceEntries` before display
- Clear button includes event type

## FilterBar.vue Changes

Add a new dropdown:
```html
<div class="flex-1 min-w-[150px]">
  <label class="label">
    <span class="label-text">{{ t('telemetry.filter.eventType') }}</span>
    <select
      class="input input-bordered input-sm w-full"
      :value="filters.eventType"
      @change="setFilter('eventType', value); handleChange()"
    >
      <option value="">{{ t('telemetry.filter.allEventTypes') }}</option>
      <option value="processing">{{ t('telemetry.filter.processing') }}</option>
      <option value="detected">{{ t('telemetry.filter.detected') }}</option>
      <option value="skipped">{{ t('telemetry.filter.skipped') }}</option>
      <option value="error">{{ t('telemetry.filter.error') }}</option>
    </select>
  </label>
</div>
```

## useTelemetryFilters.ts Changes

```typescript
export type EventType = 'processing' | 'detected' | 'skipped' | 'error'

export interface TelemetryFilters {
  level: string
  traceId: string
  text: string
  from: string
  to: string
  eventType: EventType  // NEW — typed, not raw string
}
```

## useConsoleScroll.ts Changes

```typescript
export interface UseConsoleScrollReturn {
  autoFollowing: Ref<boolean>
  scrollTarget: Ref<HTMLElement | null>
  scrollToBottom: () => void
  handleScroll: () => void
  resumeAutoFollow: () => void
}

export function useConsoleScroll(autoFollow = true, scrollThreshold = 50) {
  const autoFollowing = ref(autoFollow)
  const scrollTarget = ref<HTMLElement | null>(null)
  let scrollTimer: ReturnType<typeof setTimeout> | null = null

  function scrollToBottom() {
    if (!autoFollowing.value || !scrollTarget.value) return
    scrollTarget.value.scrollTop = scrollTarget.value.scrollHeight
  }

  function handleScroll() {
    if (!scrollTarget.value) return
    // Debounce 100ms to avoid jitter
    if (scrollTimer) clearTimeout(scrollTimer)
    scrollTimer = setTimeout(() => {
      const el = scrollTarget.value!
      const distanceFromBottom = el.scrollHeight - el.scrollTop - el.clientHeight
      autoFollowing.value = distanceFromBottom < scrollThreshold
    }, 100)
  }

  function resumeAutoFollow() {
    autoFollowing.value = true
    scrollToBottom()
  }

  return { autoFollowing, scrollTarget, scrollToBottom, handleScroll, resumeAutoFollow }
}
```

## TelemetryView.vue Changes

- Import `useTraceFilters` composable para gerenciar eventType (SRP — separa responsabilidade de filtro da view)
- Passar `eventType` ao `FilterBar` via `setEventType` do composable
- Aplicar filtro de `eventType` localmente nos `logs` antes de repassar para `TimelinePanel`
- Passar props de auto-scroll para `TimelinePanel` (estado vem do composable, não da view)
- Reconnect do SSE respeita `eventType` filter aplicado localmente após reconexão

## TimelinePanel.vue Changes

Add scroll and auto-follow support (fonte única de verdade — estado vem do composable via props):
- Props: `autoFollowing: boolean`, `scrollTarget: Ref<HTMLElement | null>`, `onScroll: () => void`
- Add internal scroll container com `ref` e classe `overflow-y-auto max-h-[32rem]`
- `watch(() => logs.value.length)` → `scrollToBottom()` via `requestAnimationFrame`
- `@scroll="onScroll"` para chamar handler do composable que pausa auto-follow
- Badge "Auto-scroll pausado" quando `autoFollowing` é false
- Manter comportamento atual de trace ID connector (dashed line)

## TablePanel.vue Changes

Add status sorting (reusa `STATUS_PRIORITY` e `orderEntries` do composable):
- Import `STATUS_PRIORITY` e `orderEntries` de `useTraceOrdering`
- Adicionar coluna "Status" com ícone por prioridade (❌/⏳/✅/⏭)
- `sortColumn` state: `'none' | 'status' | 'timestamp' | 'level'`
- Click cycle: none → status (error first) → timestamp desc → nível asc → loop
- `orderEntries()` do composable aplicado quando sortColumn é 'status'
- Paginação funciona corretamente após ordenação

## i18n Updates

Add translations for:
- `telemetry.filter.eventType` / `telemetry.filter.eventTypeLabel`
- `telemetry.filter.allEventTypes`
- `telemetry.filter.processing`
- `telemetry.filter.detected`
- `telemetry.filter.skipped`
- `telemetry.filter.error`
- `telemetry.autoScroll.paused` ("Auto-scroll pausado")
- `telemetry.autoScroll.resume` ("Retomar auto-scroll") — if not existing

## No Breaking Changes

- All new features are opt-in/enhancements
- Existing scroll behavior unchanged for ConsolePanel
- Default sort remains by timestamp
- New filters have empty defaults (show all)
