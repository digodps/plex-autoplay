# Design: Popup de Detalhes em Itens do Trace

## Overview

Ao clicar em qualquer item da lista de trace em `TraceView.vue`, abre um modal (popup) exibindo detalhes completos do episódio, marcadores detectados e, se aplicável, detalhes do erro.

## Architecture

```
TraceView.vue (MODIFIED)
├── Estado de popup: selectedTraceItem ref<TraceEntry | null>
├── showTraceItemPopup ref<boolean>
├── @click nos items da timeline (inline, NAO TimelinePanel.vue)
└── <TraceItemPopup> component (Teleport to body)

useStatusBadge.ts (NEW composable — extraído de TraceView.vue)
├── getStatusBadgeClass(status: string): string
├── getEpisodeStatusIcon(status: string): string
└── getMarkerBadgeClass(status: string): string

TraceItemPopup.vue (NEW)
├── Props: { item: TraceEntry | null, open: boolean }
├── Emits: { close: [] }
├── Seção 1 — Detalhes do episódio (via $t() i18n)
├── Seção 2 — Marcadores (computed parsedMarkers, se existentes)
├── Seção 3 — Erro (getErrorInfo do composable, se status==='error')
└── Seção 4 — Trace ID (se traceId presente)

useTraceItemDetail.ts (NEW composable)
├── MarkerDetail interface (exported)
├── parseMarkerDetails(details: string | undefined): MarkerDetail | null
├── formatDuration(ms: number): string
├── formatTimestamp(ms: number): string
└── getErrorInfo(entry: TraceEntry): { code: string, message: string } | null

i18n (EXTEND)
└── trace.popup.* — todas as strings traduzíveis com $t()
```

## Composable: useStatusBadge

Extraído de `TraceView.vue` para compartilhar com o popup:

```typescript
// src/PlexAutoplay.Web/src/composables/useStatusBadge.ts

export function getStatusBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    processing: 'badge-info animate-pulse',
    detected: 'badge-success',
    skipped: 'badge-ghost',
    error: 'badge-error',
    queued: 'badge-info',
    running: 'badge-warning animate-pulse',
    completed: 'badge-success',
    failed: 'badge-error',
    cancelled: 'badge-ghost',
    interrupted: 'badge-error',
  }
  return classes[status] || 'badge-ghost'
}

export function getEpisodeStatusIcon(status: string | undefined): string {
  switch (status) {
    case 'processing': return '⏳'
    case 'detected': return '✅'
    case 'skipped': return '⏭'
    case 'error': return '❌'
    default: return '📋'
  }
}

export function getMarkerBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    detected: 'badge-success',
    skipped: 'badge-info',
    error: 'badge-error',
    none: 'badge-ghost',
  }
  return classes[status] || 'badge-ghost'
}
```

## Composable: useTraceItemDetail

```typescript
// src/PlexAutoplay.Web/src/composables/useTraceItemDetail.ts

export interface MarkerDetail {
  introStartMs: number | null
  introEndMs: number | null
  creditsStartMs: number | null
  creditsEndMs: number | null
}

export interface TraceEntry {
  episodeKey?: string
  title?: string
  subtitle?: string
  libraryTitle?: string
  seriesTitle?: string
  seasonNumber?: number
  episodeNumber?: number
  status?: string
  timestamp?: string
  relativeTime?: string
  details?: string
  error?: string
  errorCode?: string
  traceId?: string
}

export function parseMarkerDetails(details: string | undefined | object): MarkerDetail | null {
  if (details === null || details === undefined) return null
  if (typeof details === 'object') return details as MarkerDetail
  try {
    const parsed = JSON.parse(details)
    return {
      introStartMs: parsed.introStartMs ?? null,
      introEndMs: parsed.introEndMs ?? null,
      creditsStartMs: parsed.creditsStartMs ?? null,
      creditsEndMs: parsed.creditsEndMs ?? null,
    } as MarkerDetail
  } catch {
    return null
  }
}

export function formatDuration(ms: number): string {
  if (ms < 1000) return `${ms}ms`
  const seconds = ms / 1000
  if (seconds < 60) return `${seconds.toFixed(1)}s`
  const mins = Math.floor(seconds / 60)
  const secs = (seconds % 60).toFixed(1)
  return `${mins}m ${secs}s`
}

export function formatTimestamp(ms: number): string {
  const seconds = Math.floor(ms / 1000)
  const mins = Math.floor(seconds / 60)
  const secs = seconds % 60
  return `${mins}:${secs.toString().padStart(2, '0')}`
}

export function getErrorInfo(entry: TraceEntry): { code: string, message: string } | null {
  if (!entry.error && !entry.errorCode) return null
  return {
    code: entry.errorCode || 'UNKNOWN',
    message: entry.error || 'Detalhes não disponíveis',
  }
}
```

## Componente TraceItemPopup.vue

```vue
<script setup lang="ts">
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import { parseMarkerDetails, formatDuration, formatTimestamp, type TraceEntry, getErrorInfo } from '@/composables/useTraceItemDetail'
import { getStatusBadgeClass } from '@/composables/useStatusBadge'

interface Props {
  item: TraceEntry | null
  open: boolean
}

const props = defineProps<Props>()
const emit = defineEmits<{ close: [] }>()
const { t } = useI18n()

function close() {
  emit('close')
}

function handleOverlayClick() {
  close()
}

function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Escape') close()
}

function copyTraceId(traceId: string) {
  navigator.clipboard.writeText(traceId)
}

const parsedMarkers = computed(() => props.item ? parseMarkerDetails(props.item.details) : null)
const errorInfo = computed(() => props.item ? getErrorInfo(props.item) : null)

import { watch } from 'vue'
watch(() => props.open, (val) => {
  if (val) {
    document.addEventListener('keydown', handleKeydown)
    document.body.style.overflow = 'hidden'
  } else {
    document.removeEventListener('keydown', handleKeydown)
    document.body.style.overflow = ''
  }
})
</script>

<template>
  <Teleport to="body">
    <Transition name="modal-fade">
      <div
        v-if="open && item"
        class="fixed inset-0 z-50 flex items-center justify-center"
        @click.self="handleOverlayClick"
        role="dialog"
        aria-modal="true"
        :aria-label="t('trace.popup.episodeDetails')"
      >
        <div class="fixed inset-0 bg-black/40" />
        <div class="relative bg-bg-primary rounded-xl shadow-2xl w-full max-w-xl mx-4 overflow-hidden">
          <!-- Header -->
          <div class="flex items-center justify-between p-4 border-b border-border">
            <h2 class="text-lg font-semibold text-text-primary truncate">
              {{ item.title || item.subtitle || t('trace.popup.episodeDetails') }}
            </h2>
            <button class="btn btn-ghost btn-sm btn-square" @click="close" aria-label="Fechar">
              <Icon name="X" :size="20" />
            </button>
          </div>

          <!-- Body -->
          <div class="p-4 space-y-4 max-h-[60vh] overflow-y-auto">
            <!-- Seção: Detalhes do Episódio -->
            <div>
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="Film" :size="14" /> {{ t('trace.popup.episodeDetails') }}
              </h4>
              <div class="bg-bg-secondary rounded-lg p-3 space-y-1 text-sm">
                <div v-if="item.libraryTitle" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.library') }}:</span>
                  <span class="text-text-primary">{{ item.libraryTitle }}</span>
                </div>
                <div v-if="item.seriesTitle" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.series') }}:</span>
                  <span class="text-text-primary">{{ item.seriesTitle }}</span>
                </div>
                <div v-if="item.seasonNumber != null && item.episodeNumber != null" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.episode') }}:</span>
                  <span class="text-accent font-mono">
                    S{{ String(item.seasonNumber).padStart(2, '0') }}E{{ String(item.episodeNumber).padStart(2, '0') }}
                  </span>
                </div>
                <div class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.status') }}:</span>
                  <span class="badge" :class="getStatusBadgeClass(item.status || '')">{{ item.status }}</span>
                </div>
                <div v-if="item.relativeTime" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.relativeTime') }}:</span>
                  <span class="text-text-primary">{{ item.relativeTime }}</span>
                </div>
              </div>
            </div>

            <!-- Seção: Marcadores -->
            <div v-if="parsedMarkers">
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="ListChecks" :size="14" /> {{ t('trace.popup.markers') }}
              </h4>
              <div class="bg-bg-secondary rounded-lg p-3 space-y-2">
                <div v-if="parsedMarkers.introStartMs != null && parsedMarkers.introEndMs != null" class="flex justify-between text-sm">
                  <span class="text-text-muted">{{ t('trace.popup.intro') }}:</span>
                  <span class="text-warning font-mono text-xs">
                    {{ formatTimestamp(parsedMarkers.introStartMs) }} → {{ formatTimestamp(parsedMarkers.introEndMs) }}
                    ({{ formatDuration(parsedMarkers.introEndMs - parsedMarkers.introStartMs) }})
                  </span>
                </div>
                <div v-if="parsedMarkers.creditsStartMs != null && parsedMarkers.creditsEndMs != null" class="flex justify-between text-sm">
                  <span class="text-text-muted">{{ t('trace.popup.credits') }}:</span>
                  <span class="text-info font-mono text-xs">
                    {{ formatTimestamp(parsedMarkers.creditsStartMs) }} → {{ formatTimestamp(parsedMarkers.creditsEndMs) }}
                    ({{ formatDuration(parsedMarkers.creditsEndMs - parsedMarkers.creditsStartMs) }})
                  </span>
                </div>
                <div v-if="!parsedMarkers.introStartMs && !parsedMarkers.creditsStartMs" class="text-text-muted text-sm text-center py-2">
                  {{ t('trace.popup.noMarkers') }}
                </div>
              </div>
            </div>

            <!-- Seção: Erro -->
            <div v-if="errorInfo">
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="AlertCircle" :size="14" class="text-error" /> {{ t('trace.popup.errors') }}
              </h4>
              <div class="bg-error/10 border border-error/30 rounded-lg p-3 space-y-2">
                <div v-if="errorInfo.code" class="flex gap-2">
                  <span class="text-error font-mono text-xs">Código:</span>
                  <code class="text-error text-xs">{{ errorInfo.code }}</code>
                </div>
                <div class="font-mono text-xs text-error whitespace-pre-wrap break-all">
                  {{ errorInfo.message }}
                </div>
              </div>
            </div>

            <!-- Seção: Trace ID -->
            <div v-if="item.traceId">
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="Link" :size="14" /> {{ t('trace.popup.traceId') }}
              </h4>
              <div class="flex items-center gap-2">
                <code class="text-xs bg-bg-secondary p-2 rounded flex-1 break-all font-mono">{{ item.traceId }}</code>
                <button class="btn btn-xs btn-ghost" @click="copyTraceId(item.traceId!)" :title="t('trace.popup.copy')">
                  <Icon name="Copy" :size="14" />
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
```

## Integração em TraceView.vue

### Estado de popup
```typescript
const selectedTraceItem = ref<TraceEntry | null>(null)
const showTraceItemPopup = ref(false)
```

### Template — click no item da timeline
```html
<div
  v-for="(entry, idx) in sortedAndFilteredEntries"
  :key="entry.episodeKey || entry.title || idx + '-' + entry.timestamp"
  class="bg-bg-secondary rounded-lg border border-border p-3 transition-all duration-300 cursor-pointer hover:border-accent/50 hover:shadow-sm hover:shadow-accent/5"
  :class="idx === 0 ? 'border-accent/50 shadow-sm shadow-accent/5' : ''"
  @click="selectedTraceItem = entry; showTraceItemPopup = true"
>
```

### Renderizar popup
```html
<TraceItemPopup :item="selectedTraceItem" :open="showTraceItemPopup" @close="showTraceItemPopup = false" />
```

### O que NÃO remover do TraceView
- `hasIntro` e `hasCredits` computed: usados na seção superior do card trace (markerDetails, introDuration, creditsDuration) — NÃO são usados pelo popup. **DEVEM SER MANTIDOS**.
- `getStatusBadgeClass` e `getEpisodeStatusIcon`: usadas na lista da timeline — **DEVEM SER MANTIDAS**.

### O que remover do TraceView
- `parseMarkerDetails`, `formatMs`, `formatDurationMs` — movidos para composable
- `markerDetails` computed — pode ser removido se não usado em outras seções (verificar)
- Remover `any` → tipar como `TraceEntry`

## i18n — Todas as strings via $t()

**Nenhuma string em português hardcoded no componente.** Todas as strings usam `$t('trace.popup.*')`.

Chaves a adicionar em pt-BR.json, en.json, es.json:
- `trace.popup.episodeDetails`, `trace.popup.markers`, `trace.popup.noMarkers`
- `trace.popup.errors`, `trace.popup.library`, `trace.popup.series`
- `trace.popup.episode`, `trace.popup.status`, `trace.popup.relativeTime`
- `trace.popup.intro`, `trace.popup.credits`, `trace.popup.traceId`
- `trace.popup.copy`

## Acessibilidade

- `role="dialog"`, `aria-modal="true"`, `aria-label` no root
- Fechar com ESC via `keydown` listener (via `watch(open, ...)`)
- Fechar com click no backdrop (`@click.self`)
- `body.style.overflow = 'hidden'` via `watch(open, ...)` — padrão consistente com `Modal.vue`
- `aria-label="Fechar"` no botão X
