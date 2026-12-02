<script setup lang="ts">
import { ref, onMounted, onUnmounted, computed } from 'vue'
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
const loading = ref(false)
let eventSource: EventSource | null = null

function getStatusBadgeClass(status: string): string {
  const classes: Record<string, string> = {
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

function parseMarkerDetails(details: string | undefined): { markerType: string; introStartMs: number | null; introEndMs: number | null; creditsStartMs: number | null; creditsEndMs: number | null } | null {
  if (!details) return null
  // Aceita string JSON ou objeto já parseado (caso o backend envie direto)
  if (typeof details === 'object') return details as any
  try {
    return JSON.parse(details)
  } catch {
    console.warn('Falha ao parsear markerDetails:', details)
    return null
  }
}

const markerDetails = computed(() => parseMarkerDetails(trace.value?.currentMarkerDetails))
const parseFailed = computed(() => trace.value?.currentMarkerDetails && !markerDetails.value)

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

  // EventSource suporta comCredentials: o navegador envia o auth_token cookie
  eventSource = new EventSource(url, { withCredentials: true })

  eventSource.onmessage = (event) => {
    try {
      const data = JSON.parse(event.data)
      trace.value = data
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
    // Resposta 200 com objeto vazio (sem jobId) = sem trace ativo
    if (!data?.jobId) {
      trace.value = null
      return
    }
    trace.value = data
    jobId.value = data.jobId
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
        <p class="text-text-secondary">Acompanhe a varredura unificada de bibliotecas, séries, episódios e marcadores</p>
      </div>
    </div>

    <!-- Trace Details Card -->
    <Card v-if="trace">
      <div class="flex items-center justify-between border-b border-border pb-4 mb-4">
        <div>
          <span class="text-xs text-text-muted font-mono">Job ID: {{ trace.jobId }}</span>
          <h2 class="text-lg font-semibold text-text-primary mt-1">
            Etapa Atual: <span class="text-accent uppercase">{{ trace.currentStep || 'Aguardando...' }}</span>
          </h2>
        </div>
        <div class="flex items-center gap-3">
          <span class="badge" :class="getStatusBadgeClass(trace.status)">
            {{ trace.status }}
          </span>
          <span v-if="trace.updatedAt" class="text-xs text-text-secondary">
            Atualizado: {{ new Date(trace.updatedAt).toLocaleTimeString() }}
          </span>
        </div>
      </div>

      <!-- Current Items Hierarchy -->
      <div class="grid grid-cols-1 md:grid-cols-2 gap-4 mb-6">
        <!-- Library & Series -->
        <div class="p-4 bg-bg-secondary rounded-lg space-y-3">
          <h3 class="text-sm font-medium text-text-muted uppercase tracking-wider">Biblioteca & Série</h3>
          <div>
            <p class="text-xs text-text-muted">Biblioteca:</p>
            <p class="text-base font-semibold text-text-primary">
              {{ trace.currentLibraryTitle || '--' }} <span v-if="trace.currentLibraryKey" class="text-xs text-text-muted font-mono">({{ trace.currentLibraryKey }})</span>
            </p>
          </div>
          <div>
            <p class="text-xs text-text-muted">Série:</p>
            <p class="text-base font-semibold text-text-primary">
              {{ trace.currentSeriesTitle || '--' }} <span v-if="trace.currentSeriesKey" class="text-xs text-text-muted font-mono">({{ trace.currentSeriesKey }})</span>
            </p>
          </div>
        </div>

        <!-- Episode & Marker Status -->
        <div class="p-4 bg-bg-secondary rounded-lg space-y-3">
          <h3 class="text-sm font-medium text-text-muted uppercase tracking-wider">Episódio & Marcador</h3>
          <div>
            <p class="text-xs text-text-muted">Episódio:</p>
            <p class="text-base font-semibold text-text-primary">
              <span v-if="trace.currentSeasonNumber !== null && trace.currentEpisodeNumber !== null">
                S{{ String(trace.currentSeasonNumber).padStart(2, '0') }}E{{ String(trace.currentEpisodeNumber).padStart(2, '0') }} ·
              </span>
              {{ trace.currentEpisodeTitle || '--' }}
            </p>
          </div>
          
          <!-- Individual Markers -->
          <div v-if="markerDetails" class="space-y-3 pt-2 border-t border-border">
            <div v-if="hasIntro" class="p-3 bg-success/10 border border-success/30 rounded-lg">
              <div class="flex items-center justify-between mb-1">
                <span class="badge badge-success">Intro</span>
                <span class="text-xs text-text-muted">{{ markerDetails.markerType }}</span>
              </div>
              <div class="grid grid-cols-3 gap-2 text-sm">
                <div>
                  <p class="text-xs text-text-muted">Início</p>
                  <p class="font-mono text-text-primary">{{ formatMs(markerDetails.introStartMs!) }}</p>
                </div>
                <div>
                  <p class="text-xs text-text-muted">Fim</p>
                  <p class="font-mono text-text-primary">{{ formatMs(markerDetails.introEndMs!) }}</p>
                </div>
                <div>
                  <p class="text-xs text-text-muted">Duração</p>
                  <p class="font-mono text-text-primary">{{ formatDurationMs(introDuration) }}</p>
                </div>
              </div>
            </div>
            
            <div v-if="hasCredits" class="p-3 bg-info/10 border border-info/30 rounded-lg">
              <div class="flex items-center justify-between mb-1">
                <span class="badge badge-info">Créditos</span>
                <span class="text-xs text-text-muted">{{ markerDetails.markerType }}</span>
              </div>
              <div class="grid grid-cols-3 gap-2 text-sm">
                <div>
                  <p class="text-xs text-text-muted">Início</p>
                  <p class="font-mono text-text-primary">{{ formatMs(markerDetails.creditsStartMs!) }}</p>
                </div>
                <div>
                  <p class="text-xs text-text-muted">Fim</p>
                  <p class="font-mono text-text-primary">{{ formatMs(markerDetails.creditsEndMs!) }}</p>
                </div>
                <div>
                  <p class="text-xs text-text-muted">Duração</p>
                  <p class="font-mono text-text-primary">{{ formatDurationMs(creditsDuration) }}</p>
                </div>
              </div>
            </div>
            
            <div v-if="!hasIntro && !hasCredits" class="p-3 bg-bg-tertiary rounded-lg text-center text-text-muted text-sm">
              Nenhum marcador detectado ({{ markerDetails.markerType || 'none' }})
            </div>
          </div>
          
          <div class="flex items-center justify-between">
            <div>
              <p class="text-xs text-text-muted">Status do Marcador:</p>
              <span class="badge mt-1" :class="getMarkerBadgeClass(trace.currentMarkerStatus || 'none')">
                {{ trace.currentMarkerStatus || 'none' }}
              </span>
            </div>
            <!-- Detalhes brutos só se parse falhou E não for status "detected" -->
            <div v-if="parseFailed && trace.currentMarkerStatus !== 'detected'" class="text-right">
              <p class="text-xs text-text-muted">Detalhes brutos (parse falhou):</p>
              <p class="text-sm font-mono text-text-primary">{{ trace.currentMarkerDetails }}</p>
            </div>
            <!-- Parse falhou mas status é detected -> aviso amigável -->
            <div v-if="parseFailed && trace.currentMarkerStatus === 'detected'" class="text-right text-warning text-xs">
              Falha ao parsear detalhes do marcador detectado
            </div>
          </div>
          <div v-if="trace.currentMarkerError" class="p-2 bg-error/10 text-error text-xs rounded">
            Erro: {{ trace.currentMarkerError }}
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

    <Card v-else class="text-center py-12">
      <Icon name="Activity" :size="48" class="mx-auto text-text-muted mb-4 opacity-50" />
      <h3 class="text-lg font-medium text-text-primary mb-1">Nenhum Trace Ativo</h3>
      <p class="text-text-secondary text-sm mb-6">Clique em "Nova Sincronização" para acompanhar o progresso em tempo real.</p>
      <button @click="startSync" :disabled="loading" class="btn btn-primary">
        Nova Sincronização
      </button>
    </Card>
  </div>
</template>