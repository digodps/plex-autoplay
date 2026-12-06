<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed, nextTick } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import { useTraceOrdering, type EventType } from '@/composables/useTraceOrdering'
import { useTraceFilters } from '@/composables/useTraceFilters'
import { useConsoleScroll } from '@/composables/useConsoleScroll'
import { getStatusBadgeClass } from '@/composables/useStatusBadge'
import { parseMarkerDetails, type TraceEntry } from '@/composables/useTraceItemDetail'
import TraceItemPopup from '@/components/TraceItemPopup.vue'

const authStore = useAuthStore()
const toast = useToast()
const { t } = useI18n()

const jobId = ref('')
const trace = ref<any>(null)
const traceEntries = ref<any[]>([])
const loading = ref(false)
const stopping = ref(false)
const scanMode = ref('Default')
let eventSource: EventSource | null = null

// Composables
const { statusPriority, orderEntries } = useTraceOrdering()
const { eventType, setEventType, clearEventType, hasActiveFilters: hasEventTypeFilter } = useTraceFilters()
const { autoFollowing, scrollTarget, scrollToBottom, handleScroll, resumeAutoFollow } = useConsoleScroll(true)
const scrollContainerRef = ref<HTMLElement | null>(null)

// Popup state
const selectedTraceItem = ref<TraceEntry | null>(null)
const showTraceItemPopup = ref(false)

function toEventType(value: string): '' | EventType {
  if (value === 'processing' || value === 'detected' || value === 'skipped' || value === 'error') return value as EventType
  return '' as ''
}

// Sorted and filtered entries (filter first, then sort)
const sortedAndFilteredEntries = computed(() => {
  let entries = traceEntries.value
  
  // Filter by eventType if set
  if (hasEventTypeFilter.value) {
    entries = entries.filter(entry => entry.status === eventType.value)
  }
  
  // Sort by status priority
  return orderEntries(entries, 'status')
})

// Status badges
function getMarkerBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    detected: 'badge-success',
    skipped: 'badge-info',
    error: 'badge-error',
    none: 'badge-ghost',
  }
  return classes[status] || 'badge-ghost'
}

const markerDetails = computed(() => parseMarkerDetails(trace.value?.currentMarkerDetails))
const hasIntro = computed(() => markerDetails.value && markerDetails.value.introStartMs !== null && markerDetails.value.introEndMs !== null)
const hasCredits = computed(() => markerDetails.value && markerDetails.value.creditsStartMs !== null && markerDetails.value.creditsEndMs !== null)
const creditsDuration = computed(() => hasCredits.value ? markerDetails.value!.creditsEndMs! - markerDetails.value!.creditsStartMs! : 0)
const introDuration = computed(() => hasIntro.value ? markerDetails.value!.introEndMs! - markerDetails.value!.introStartMs! : 0)

// Fetch trace entries (timeline)
async function fetchTraceEntries(id: string) {
  if (!id) {
    console.debug('[Trace] jobId vazio, pulando fetch de entries')
    return
  }
  try {
    const res = await api.sync.traceEntries(id, { limit: 25 })
    if (res.ok) {
      const data = await res.json()
      console.log(`[Trace] Entries para job ${id}:`, data.length, 'entradas', data.slice(0, 3))
      traceEntries.value = data
      
      // Auto-scroll to bottom when following
      if (autoFollowing.value) {
        scrollToBottom()
      }
    }
  } catch (err) {
    console.error('[Trace] Falha ao buscar entries:', err)
  }
}

// Sync status badge for timeline entries
function getEpisodeStatusIcon(status: string | undefined): string {
  switch (status) {
    case 'processing': return '⏳'
    case 'detected': return '✅'
    case 'skipped': return '⏭'
    case 'error': return '❌'
    default: return '📋'
  }
}

function getEpisodeStatusColor(status: string | undefined): string {
  switch (status) {
    case 'processing': return 'text-info'
    case 'detected': return 'text-success'
    case 'skipped': return 'text-text-muted'
    case 'error': return 'text-error'
    default: return 'text-text-secondary'
  }
}

async function startSync() {
  if (scanMode.value === 'ForceAll') {
    const confirmed = window.confirm(
      t('telemetry.confirmForceAll')
    )
    if (!confirmed) return
  }
  loading.value = true
  try {
    const res = await api.markers.sync('All', undefined, undefined, undefined, scanMode.value)
    if (res.ok) {
      const data = await res.json()
      jobId.value = data.jobId
      toast.success(t('telemetry.syncStarted'))
      connectStream(data.jobId)
    } else {
      toast.error(t('telemetry.syncStartFailed'))
    }
  } catch (e) {
    toast.error(t('telemetry.syncStartError'))
    console.error(e)
  } finally {
    loading.value = false
  }
}

async function stopSync() {
  stopping.value = true
  try {
    const res = await api.sync.cancel()
    if (res.ok) {
      toast.success(t('telemetry.syncStopped'))
      // Volta imediatamente para a tela com o botão "Nova Sincronização"
      resetTraceView()
    } else {
      toast.error(t('telemetry.noJobToCancel'))
    }
  } catch (e) {
    toast.error(t('telemetry.stopFailed'))
    console.error(e)
  } finally {
    stopping.value = false
  }
}

function resetTraceView() {
  if (eventSource) {
    eventSource.close()
    eventSource = null
  }
  trace.value = null
  traceEntries.value = []
  jobId.value = ''
}

function connectStream(id: string) {
  if (eventSource) {
    eventSource.close()
  }

  const apiBase = import.meta.env.VITE_API_BASE_URL || ''
  const url = `${apiBase}/api/sync/trace/${id}/stream`

  eventSource = new EventSource(url, { withCredentials: true })

  eventSource.onmessage = (event) => {
    try {
      const data = JSON.parse(event.data)
      trace.value = data
      jobId.value = data.jobId
      
      // Fetch timeline entries on every update
      fetchTraceEntries(data.jobId)
      
      if (data.status === 'completed' || data.status === 'failed' || data.status === 'cancelled') {
        if (eventSource) {
          eventSource.close()
          eventSource = null
        }
      }
    } catch (err) {
      console.error('Failed to parse SSE trace:', err)
    }
  }

  eventSource.onerror = (err) => {
    console.debug('SSE trace error:', err)
  }
}

async function loadActiveTrace() {
  try {
    const res = await api.sync.traceActive()
    if (!res.ok) {
      trace.value = null
      return
    }
    const data = await res.json()
    if (!data?.jobId) {
      trace.value = null
      return
    }
    trace.value = data
    jobId.value = data.jobId
    fetchTraceEntries(data.jobId)
    
    if (data.status === 'running' || data.status === 'queued') {
      connectStream(data.jobId)
    }
  } catch (e) {
    trace.value = null
    console.debug('No active trace found or error:', e)
  }
}

onMounted(() => {
  loadActiveTrace()
})

onUnmounted(() => {
  if (eventSource) {
    eventSource.close()
    eventSource = null
  }
})
</script>

<template>
  <div class="space-y-6">
    <!-- Page Header -->
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('nav.trace') }}</h1>
        <p class="text-text-secondary">{{ t('telemetry.description') }}</p>
      </div>
    </div>

    <!-- Trace Details -->
    <Card v-if="trace">
      <!-- Header: Job ID + Status + Current Step -->
      <div class="flex items-center justify-between border-b border-border pb-4 mb-4">
        <div>
          <span class="text-xs text-text-muted font-mono">Job ID: {{ trace.jobId }}</span>
          <h2 class="text-lg font-semibold text-text-primary mt-1">
            {{ t('telemetry.step') }}: <span class="text-accent uppercase">{{ trace.currentStep || t('telemetry.waiting') }}</span>
          </h2>
        </div>
        <div class="flex items-center gap-3">
          <span class="badge" :class="getStatusBadgeClass(trace.status)">
            {{ trace.status }}
          </span>
          <span v-if="trace.updatedAt" class="text-xs text-text-secondary">
            {{ new Date(trace.updatedAt).toLocaleTimeString() }}
          </span>
          <button
            v-if="trace.status === 'running' || trace.status === 'queued'"
            @click="stopSync"
            :disabled="stopping"
            class="btn btn-danger text-xs"
          >
            {{ stopping ? t('telemetry.stopping') : t('telemetry.stop') }}
          </button>
        </div>
      </div>

      <!-- Timeline: Recent Items -->
      <div class="mb-6">
        <h3 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-3 flex items-center gap-2">
          <Icon name="List" :size="16" />
          {{ t('telemetry.itemsProcessed') }}
        </h3>

        <!-- Event Type Filter -->
        <div class="flex items-center gap-2 mb-2">
          <select
            class="input input-bordered input-sm"
            :value="eventType"
            @change="setEventType(toEventType(($event.target as HTMLSelectElement).value))"
          >
            <option value="">{{ t('telemetry.filterAll') }}</option>
            <option value="processing">{{ t('telemetry.filter.processing') }}</option>
            <option value="detected">{{ t('telemetry.filter.detected') }}</option>
            <option value="skipped">{{ t('telemetry.filter.skipped') }}</option>
            <option value="error">{{ t('telemetry.filter.error') }}</option>
          </select>
          <button v-if="eventType" class="btn btn-ghost btn-xs" @click="clearEventType">
            ✕ {{ t('telemetry.clearFilter') }}
          </button>
          <span class="text-xs text-text-muted ml-auto">
            {{ sortedAndFilteredEntries.length }} {{ t('telemetry.ofItems') }} {{ traceEntries.length }}
          </span>
        </div>
        
        <div
          ref="scrollContainerRef"
          class="space-y-2 max-h-[28rem] overflow-y-auto"
          :scroll-target="scrollContainerRef"
          @scroll="handleScroll"
        >
          <div
            v-for="(entry, idx) in sortedAndFilteredEntries"
            :key="entry.episodeKey || entry.title || idx + '-' + entry.timestamp"
            class="bg-bg-secondary rounded-lg border border-border p-3 transition-all duration-300 cursor-pointer hover:border-accent/50 hover:shadow-sm hover:shadow-accent/5"
            :class="idx === 0 ? 'border-accent/50 shadow-sm shadow-accent/5' : ''"
            @click="selectedTraceItem = entry; showTraceItemPopup = true"
          >
            <div class="flex items-start gap-3">
              <!-- Status Icon -->
              <span class="text-xl flex-shrink-0 mt-0.5" :class="getEpisodeStatusColor(entry.status)">
                {{ getEpisodeStatusIcon(entry.status) }}
              </span>
              
              <!-- Content -->
              <div class="flex-1 min-w-0 space-y-0.5">
                <!-- Library + Series -->
                <div class="flex flex-wrap gap-x-3 gap-y-0.5">
                  <span v-if="entry.libraryTitle" class="text-[11px] text-text-muted font-medium">
                    📚 {{ entry.libraryTitle }}
                  </span>
                  <span v-if="entry.seriesTitle" class="text-[11px] text-text-muted font-medium">
                    🎬 {{ entry.seriesTitle }}
                  </span>
                </div>
                
                <!-- Episode Title + S01E02 -->
                <p class="text-sm font-semibold text-text-primary leading-tight">
                  <template v-if="entry.seasonNumber && entry.episodeNumber">
                    <span class="text-accent font-mono text-xs">
                      S{{ String(entry.seasonNumber).padStart(2, '0') }}E{{ String(entry.episodeNumber).padStart(2, '0') }}
                    </span>
                    <span class="ml-1.5">·</span>
                  </template>
                  <span class="text-text-primary">{{ entry.title || entry.subtitle || t('telemetry.noName') }}</span>
                </p>
              </div>
              
              <!-- Right side: Status + Time -->
              <div class="flex flex-col items-end gap-1 flex-shrink-0">
                <span class="badge text-[10px] px-1.5 py-0.5" :class="entry.eventType === 'series' ? 'badge-info' : 'badge-ghost'">
                  {{ entry.status }}
                </span>
                <span class="text-[10px] text-text-muted">
                  {{ entry.relativeTime }}
                </span>
              </div>
            </div>
          </div>
          
          <div v-if="sortedAndFilteredEntries.length === 0 && traceEntries.length > 0" class="text-center py-6 text-text-muted text-sm">
            <p>{{ t('telemetry.noMatch') }}</p>
          </div>
          <div v-if="traceEntries.length === 0 && (trace.status === 'running' || trace.status === 'queued')" class="text-center py-6 text-text-muted text-sm">
            <p>{{ t('telemetry.processing') }}</p>
          </div>
        </div>
        <button v-if="!autoFollowing" class="btn btn-ghost btn-xs mt-2" @click="resumeAutoFollow">
          ▶ {{ t('telemetry.resume') }}
        </button>
      </div>

      <!-- Counters Summary -->
      <div class="grid grid-cols-3 gap-4 pt-4 border-t border-border text-center">
        <div class="p-3 bg-bg-secondary rounded-lg">
          <p class="text-2xl font-bold text-success">{{ trace.processed }}</p>
          <p class="text-xs text-text-secondary mt-1">{{ t('telemetry.processed') }}</p>
        </div>
        <div class="p-3 bg-bg-secondary rounded-lg">
          <p class="text-2xl font-bold text-info">{{ trace.skipped }}</p>
          <p class="text-xs text-text-secondary mt-1">{{ t('telemetry.skipped') }}</p>
        </div>
        <div class="p-3 bg-bg-secondary rounded-lg">
          <p class="text-2xl font-bold text-error">{{ trace.errors }}</p>
          <p class="text-xs text-text-secondary mt-1">{{ t('telemetry.errors') }}</p>
        </div>
      </div>
    </Card>

    <!-- Empty State -->
    <Card v-else class="text-center py-12">
      <Icon name="Activity" :size="48" class="mx-auto text-text-muted mb-4 opacity-50" />
      <h3 class="text-lg font-medium text-text-primary mb-1">{{ t('telemetry.noActiveTrace') }}</h3>
      <p class="text-text-secondary text-sm mb-6">{{ t('telemetry.noActiveTraceDesc') }}</p>
      <div class="mb-4">
        <label for="scan-mode" class="label">
          <span class="label-text">{{ t('telemetry.scanMode.label') }}</span>
        </label>
        <select id="scan-mode" v-model="scanMode" class="input input-bordered input-sm">
          <option value="Default">{{ t('telemetry.scanMode.default') }}</option>
          <option value="ForceAll">{{ t('telemetry.scanMode.force') }}</option>
          <option value="DeltaOnly">{{ t('telemetry.scanMode.delta') }}</option>
          <option value="PartialOnly">{{ t('telemetry.scanMode.partial') }}</option>
        </select>
      </div>
      <button @click="startSync" :disabled="loading" class="btn btn-primary">
        {{ t('telemetry.newSync') }}
      </button>
    </Card>

    <!-- Trace Item Detail Popup -->
    <TraceItemPopup :item="selectedTraceItem" :open="showTraceItemPopup" @close="showTraceItemPopup = false" />
  </div>
</template>
