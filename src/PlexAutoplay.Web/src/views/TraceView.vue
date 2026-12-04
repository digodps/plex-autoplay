<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed, nextTick } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'

const authStore = useAuthStore()
const toast = useToast()
const { t } = useI18n()

const jobId = ref('')
const trace = ref<any>(null)
const traceEntries = ref<any[]>([])
const loading = ref(false)
let eventSource: EventSource | null = null

// Status badges
function getStatusBadgeClass(status: string): string {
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

function getMarkerBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    detected: 'badge-success',
    skipped: 'badge-info',
    error: 'badge-error',
    none: 'badge-ghost',
  }
  return classes[status] || 'badge-ghost'
}

function parseMarkerDetails(details: string | undefined): any {
  if (!details) return null
  if (typeof details === 'object') return details
  try {
    return JSON.parse(details)
  } catch {
    return null
  }
}

const markerDetails = computed(() => parseMarkerDetails(trace.value?.currentMarkerDetails))
const hasIntro = computed(() => markerDetails.value && markerDetails.value.introStartMs !== null && markerDetails.value.introEndMs !== null)
const hasCredits = computed(() => markerDetails.value && markerDetails.value.creditsStartMs !== null && markerDetails.value.creditsEndMs !== null)
const creditsDuration = computed(() => hasCredits.value ? markerDetails.value!.creditsEndMs! - markerDetails.value!.creditsStartMs! : 0)
const introDuration = computed(() => hasIntro.value ? markerDetails.value!.introEndMs! - markerDetails.value!.introStartMs! : 0)

function formatMs(ms: number): string {
  const seconds = Math.floor(ms / 1000)
  const mins = Math.floor(seconds / 60)
  const secs = seconds % 60
  return `${mins}:${secs.toString().padStart(2, '0')}`
}

function formatDurationMs(ms: number): string {
  if (ms < 1000) return `${ms}ms`
  const seconds = ms / 1000
  if (seconds < 60) return `${seconds.toFixed(1)}s`
  const mins = Math.floor(seconds / 60)
  const secs = (seconds % 60).toFixed(1)
  return `${mins}m ${secs}s`
}

// Fetch trace entries (timeline)
async function fetchTraceEntries(id: string) {
  try {
    const res = await api.sync.traceEntries(id, { limit: 25 })
    if (res.ok) {
      const data = await res.json()
      traceEntries.value = data
    }
  } catch {
    // Non-critical
  }
}

// Sync status badge for timeline entries
function getEpisodeStatusIcon(status: string): string {
  switch (status) {
    case 'processing': return '⏳'
    case 'detected': return '✅'
    case 'skipped': return '⏭'
    case 'error': return '❌'
    default: return '📋'
  }
}

function getEpisodeStatusColor(status: string): string {
  switch (status) {
    case 'processing': return 'text-info'
    case 'detected': return 'text-success'
    case 'skipped': return 'text-text-muted'
    case 'error': return 'text-error'
    default: return 'text-text-secondary'
  }
}

async function startSync() {
  loading.value = true
  try {
    const res = await api.markers.sync('All')
    if (res.ok) {
      const data = await res.json()
      jobId.value = data.jobId
      toast.success('Sincronização iniciada com trace em tempo real')
      connectStream(data.jobId)
    } else {
      toast.error('Falha ao iniciar sincronização')
    }
  } catch (e) {
    toast.error('Erro ao iniciar sincronização')
    console.error(e)
  } finally {
    loading.value = false
  }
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
        <h1 class="text-2xl font-bold text-text-primary">Trace</h1>
        <p class="text-text-secondary">Acompanhe a varredura em tempo real</p>
      </div>
    </div>

    <!-- Trace Details -->
    <Card v-if="trace">
      <!-- Header: Job ID + Status + Current Step -->
      <div class="flex items-center justify-between border-b border-border pb-4 mb-4">
        <div>
          <span class="text-xs text-text-muted font-mono">Job ID: {{ trace.jobId }}</span>
          <h2 class="text-lg font-semibold text-text-primary mt-1">
            Etapa: <span class="text-accent uppercase">{{ trace.currentStep || 'Aguardando...' }}</span>
          </h2>
        </div>
        <div class="flex items-center gap-3">
          <span class="badge" :class="getStatusBadgeClass(trace.status)">
            {{ trace.status }}
          </span>
          <span v-if="trace.updatedAt" class="text-xs text-text-secondary">
            {{ new Date(trace.updatedAt).toLocaleTimeString() }}
          </span>
        </div>
      </div>

      <!-- Timeline: Recent Items -->
      <div class="mb-6">
        <h3 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-3 flex items-center gap-2">
          <Icon name="List" :size="16" />
          Itens Processando / Processados
        </h3>
        
        <div class="space-y-1.5 max-h-96 overflow-y-auto">
          <div
            v-for="(entry, idx) in traceEntries"
            :key="entry.EpisodeKey + '-' + entry.Timestamp"
            class="flex items-center gap-3 px-3 py-2 rounded-lg transition-all duration-300"
            :class="idx === 0 ? 'bg-accent/10 border border-accent/30' : 'hover:bg-bg-secondary'"
          >
            <!-- Status Icon -->
            <span class="text-lg flex-shrink-0" :class="getEpisodeStatusColor(entry.Status)">
              {{ getEpisodeStatusIcon(entry.Status) }}
            </span>
            
            <!-- Title + Subtitle -->
            <div class="flex-1 min-w-0">
              <p class="text-sm font-medium text-text-primary truncate">
                {{ entry.Title || '—' }}
              </p>
              <p class="text-xs text-text-muted truncate">
                <span v-if="entry.SeriesTitle">{{ entry.SeriesTitle }} · </span>
                <span v-if="entry.SeasonNumber && entry.EpisodeNumber">S{{ entry.SeasonNumber.padStart(2, '0') }}E{{ entry.EpisodeNumber.padStart(2, '0') }}</span>
              </p>
            </div>
            
            <!-- Status Badge -->
            <span class="badge text-xs" :class="entry.EventType === 'series' ? 'badge-info' : 'badge-ghost'">
              {{ entry.Status }}
            </span>
            
            <!-- Relative Time -->
            <span class="text-xs text-text-muted flex-shrink-0">
              {{ entry.RelativeTime }}
            </span>
          </div>
          
          <div v-if="traceEntries.length === 0 && (trace.status === 'running' || trace.status === 'queued')" class="text-center py-6 text-text-muted text-sm">
            <p>Processando...</p>
          </div>
        </div>
      </div>

      <!-- Current Episode Detail (if episode processing) -->
      <div v-if="trace.currentStep && trace.currentStep.startsWith('markers:')" class="mb-6 p-4 bg-bg-secondary rounded-lg space-y-3">
        <h3 class="text-sm font-medium text-text-muted uppercase tracking-wider">Detalhes Atuais</h3>
        
        <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
          <!-- Library & Series -->
          <div>
            <p class="text-xs text-text-muted">Biblioteca</p>
            <p class="text-sm font-semibold text-text-primary">{{ trace.currentLibraryTitle || '--' }}</p>
            <p class="text-xs text-text-muted mt-1">Série</p>
            <p class="text-sm font-semibold text-text-primary">{{ trace.currentSeriesTitle || '--' }}</p>
          </div>
          
          <!-- Episode -->
          <div>
            <p class="text-xs text-text-muted">Episódio</p>
            <p class="text-sm font-semibold text-text-primary">
              <span v-if="trace.currentSeasonNumber !== null && trace.currentEpisodeNumber !== null">
                S{{ String(trace.currentSeasonNumber).padStart(2, '0') }}E{{ String(trace.currentEpisodeNumber).padStart(2, '0') }} ·
              </span>
              {{ trace.currentEpisodeTitle || '--' }}
            </p>
            <p class="mt-2">
              <span class="badge" :class="getMarkerBadgeClass(trace.currentMarkerStatus || 'none')">
                {{ trace.currentMarkerStatus || '—' }}
              </span>
            </p>
          </div>
        </div>
        
        <!-- Marker Details -->
        <div v-if="markerDetails" class="space-y-2 pt-2 border-t border-border">
          <div v-if="hasIntro" class="p-2 bg-success/10 border border-success/20 rounded">
            <span class="badge badge-success text-xs">Intro</span>
            <span class="text-xs text-text-muted ml-2">{{ formatMs(markerDetails.introStartMs!) }} — {{ formatMs(markerDetails.introEndMs!) }} ({{ formatDurationMs(introDuration) }})</span>
          </div>
          <div v-if="hasCredits" class="p-2 bg-info/10 border border-info/20 rounded">
            <span class="badge badge-info text-xs">Créditos</span>
            <span class="text-xs text-text-muted ml-2">{{ formatMs(markerDetails.creditsStartMs!) }} — {{ formatMs(markerDetails.creditsEndMs!) }} ({{ formatDurationMs(creditsDuration) }})</span>
          </div>
        </div>
      </div>

      <!-- Counters Summary -->
      <div class="grid grid-cols-3 gap-4 pt-4 border-t border-border text-center">
        <div class="p-3 bg-bg-secondary rounded-lg">
          <p class="text-2xl font-bold text-success">{{ trace.processed }}</p>
          <p class="text-xs text-text-secondary mt-1">Processados</p>
        </div>
        <div class="p-3 bg-bg-secondary rounded-lg">
          <p class="text-2xl font-bold text-info">{{ trace.skipped }}</p>
          <p class="text-xs text-text-secondary mt-1">Ignorados</p>
        </div>
        <div class="p-3 bg-bg-secondary rounded-lg">
          <p class="text-2xl font-bold text-error">{{ trace.errors }}</p>
          <p class="text-xs text-text-secondary mt-1">Erros</p>
        </div>
      </div>
    </Card>

    <!-- Empty State -->
    <Card v-else class="text-center py-12">
      <Icon name="Activity" :size="48" class="mx-auto text-text-muted mb-4 opacity-50" />
      <h3 class="text-lg font-medium text-text-primary mb-1">Nenhum Trace Ativo</h3>
      <p class="text-text-secondary text-sm mb-6">Clique em "Nova Sincronização" para acompanhar o progresso.</p>
      <button @click="startSync" :disabled="loading" class="btn btn-primary">
        Nova Sincronização
      </button>
    </Card>
  </div>
</template>
