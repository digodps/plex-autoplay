<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import { useSyncStatus } from '@/composables/useSyncStatus'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'

const router = useRouter()
const authStore = useAuthStore()
const toast = useToast()
const { t } = useI18n()
const { lastProcessing, refresh: refreshSyncStatus, isSyncRunning } = useSyncStatus()

const websocketEnabled = ref(false)
let pollInterval: ReturnType<typeof setInterval> | null = null

/** Current stale threshold in minutes (reactive to WebSocket state). */
function getStaleThresholdMinutes(): number {
  return websocketEnabled.value ? 0.25 : 5 // 15s when WS on, 5min when WS off
}

function formatDateTime(iso: string): string {
  const d = new Date(iso)
  return d.toLocaleString()
}

function formatDuration(seconds: number): string {
  if (seconds < 60) return `${seconds}s`
  if (seconds < 3600) return `${Math.floor(seconds / 60)}m ${seconds % 60}s`
  return `${Math.floor(seconds / 3600)}h ${Math.floor((seconds % 3600) / 60)}m`
}

function getStatusBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    queued: 'badge-info',
    running: 'badge-warning animate-pulse',
    completed: 'badge-success',
    failed: 'badge-error',
    cancelled: 'badge-ghost',
  }
  return classes[status] || 'badge-ghost'
}

const stats = ref({
  libraries: 0,
  series: 0,
  episodes: 0,
  markers: 0,
  activeSessions: 0,
  totalSkips: 0,
  lastSyncAt: null as string | null,
})

const recentSessions = ref<any[]>([])
const recentSkips = ref<any[]>([])
const loading = ref(true)
let eventSource: EventSource | null = null

// Sync state
const syncing = ref(false)
const syncError = ref<string | null>(null)
const syncJobId = ref<string | null>(null)
let syncPollInterval: ReturnType<typeof setInterval> | null = null
let syncCancelled = false

async function loadDashboard() {
  loading.value = true
  try {
    // Summary counts + last processing + lastSyncAt
    const summaryRes = await api.dashboard.summary()
    if (!summaryRes.ok) throw new Error('Falha ao carregar resumo')
    const data = await summaryRes.json()
    stats.value.libraries = data.libraries ?? 0
    stats.value.series = data.series ?? 0
    stats.value.episodes = data.episodes ?? 0
    stats.value.markers = data.markers ?? 0
    stats.value.activeSessions = data.activeSessions ?? 0
    stats.value.lastSyncAt = data.lastSyncAt ?? null

    // Sessions and skips (fallback / initial)
    const sessionsRes = await api.sessions.list()
    if (sessionsRes.ok) {
      const sessionsData = await sessionsRes.json()
      stats.value.activeSessions = sessionsData.activeSessions?.length || stats.value.activeSessions
      recentSessions.value = sessionsData.activeSessions || []
      stats.value.totalSkips = sessionsData.recentSkips?.length || 0
      recentSkips.value = sessionsData.recentSkips?.slice(0, 5) || []
    }
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : 'Erro ao carregar dashboard')
    console.error('Failed to load dashboard:', e)
  } finally {
    loading.value = false
  }
}

function setupEventSource() {
  const apiBase = import.meta.env.VITE_API_BASE_URL || ''
  // Autenticação via cookie HttpOnly auth_token (setado no login) — token
  // nunca vai em query string. withCredentials garante o cookie mesmo em
  // deploy cross-origin.
  eventSource = new EventSource(`${apiBase}/api/sessions/stream`, { withCredentials: true })

  eventSource.onmessage = (event) => {
    try {
      const data = JSON.parse(event.data)
      if (data.activeSessions) {
        recentSessions.value = data.activeSessions
        stats.value.activeSessions = data.activeSessions.length
      }
      if (data.recentSkips) {
        recentSkips.value = data.recentSkips.slice(0, 5)
        stats.value.totalSkips = data.recentSkips.length
      }
    } catch (err) {
      console.error('Failed to parse SSE message:', err)
    }
  }

  eventSource.onerror = (err) => {
    console.debug('SSE connection error, will retry...', err)
  }
}

function formatTime(ms: number) {
  const hours = Math.floor(ms / 3600000)
  const minutes = Math.floor((ms % 3600000) / 60000)
  return `${hours}h ${minutes}m`
}

/**
 * Poll a sync job until it completes, fails, or is cancelled.
 */
async function pollJob(jobId: string) {
  const apiBase = import.meta.env.VITE_API_BASE_URL || ''
  const url = `${apiBase}/api/sync/jobs/${jobId}`

  return new Promise<void>((resolve) => {
    syncPollInterval = setInterval(async () => {
      if (syncCancelled) {
        stopPolling()
        resolve()
        return
      }
      try {
        const res = await fetch(url, { credentials: 'include' })
        if (!res.ok) {
          // If poll fails (e.g., server down), stop and accept current state
          stopPolling()
          resolve()
          return
        }
        const job = await res.json()

        if (job.status === 'completed') {
          stopPolling()
          syncJobId.value = null
          syncError.value = null
          syncing.value = false
          await loadDashboard()
          await refreshSyncStatus()
          toast.success(t('toast.scanCompleted'))
          resolve()
        } else if (job.status === 'failed') {
          stopPolling()
          syncJobId.value = null
          syncing.value = false
          syncError.value = job.errorMessage ?? t('toast.scanFailed')
          resolve()
        } else if (job.status === 'cancelled') {
          stopPolling()
          syncJobId.value = null
          syncing.value = false
          resolve()
        }
        // Otherwise keep polling (queued / running)
      } catch {
        stopPolling()
        resolve()
      }
    }, 2000)
  })
}

function stopPolling() {
  syncCancelled = true
  if (syncPollInterval) {
    clearInterval(syncPollInterval)
    syncPollInterval = null
  }
}

/**
 * Trigger sync (manual or auto).
 */
async function startSync() {
  syncCancelled = false
  syncing.value = true
  syncError.value = null
  try {
    const response = await api.dashboard.refresh()
    if (response.ok) {
      const data = await response.json()
      syncJobId.value = data.jobId
      toast.info(t('dashboard.syncing'))
      await pollJob(data.jobId)
    } else {
      const body = await response.json().catch(() => null)
      throw new Error(body?.error || t('toast.scanFailed'))
    }
  } catch (e: unknown) {
    syncing.value = false
    syncJobId.value = null
    syncError.value = e instanceof Error ? e.message : t('toast.scanFailed')
    toast.error(syncError.value)
  }
}

/**
 * Relative time from now: "agora" or "há X minutos".
 */
function relativeTime(iso: string | null): string {
  if (!iso) return ''
  const now = Date.now()
  const then = new Date(iso).getTime()
  const diffMs = now - then
  const diffMin = Math.floor(diffMs / 60000)
  if (diffMin < 1) return t('dashboard.justNow')
  return `${diffMin} ${diffMin === 1 ? 'minuto' : 'minutos'}`
}

/**
 * Check if last sync data is stale (threshold based on WebSocket state).
 */
function isStale(): boolean {
  if (!stats.value.lastSyncAt) return true
  const now = Date.now()
  const then = new Date(stats.value.lastSyncAt).getTime()
  const diffMin = (now - then) / 60000
  return diffMin > getStaleThresholdMinutes()
}

/**
 * Load websocket-enabled setting from backend.
 */
async function loadSettings() {
  try {
    const response = await api.settings.get()
    if (response.ok) {
      const data = await response.json()
      websocketEnabled.value = data.websocket_enabled ?? false
    }
  } catch {
    // Ignore errors
  }
}

/**
 * Start polling with interval based on WebSocket status.
 */
function startStatusPolling() {
  if (pollInterval) clearInterval(pollInterval)
  const interval = websocketEnabled.value ? 15000 : 5000
  pollInterval = setInterval(fetchSyncStatus, interval)
}

async function fetchSyncStatus() {
  try {
    const response = await api.dashboard.summary()
    if (response.ok) {
      const data = await response.json()
      lastProcessing.value = data.lastProcessing ?? null
      isSyncRunning.value = data.lastProcessing?.status === 'running' || data.lastProcessing?.status === 'queued'
    }
  } catch {
    // Ignore errors
  }
}

onMounted(async () => {
  await Promise.all([loadDashboard(), loadSettings()])

  // Auto-sync only when WebSocket is NOT active (event-driven when WebSocket is on)
  if (!websocketEnabled.value && isStale()) {
    startSync()
  }

  // Start status polling with correct interval for WebSocket state
  startStatusPolling()

  setupEventSource()
})

onUnmounted(() => {
  if (eventSource) {
    eventSource.close()
    eventSource = null
  }
  stopPolling()
  if (pollInterval) {
    clearInterval(pollInterval)
    pollInterval = null
  }
})

// Restart status polling interval when WebSocket setting changes
watch(websocketEnabled, () => startStatusPolling())

async function scanLibraries() {
  toast.info(t('toast.scanStarted'))
  try {
    // Single synchronous sync: libraries → episodes → markers
    const response = await api.markers.sync('All')
    if (response.ok) {
      toast.success(t('toast.scanCompleted'))
      await loadDashboard()
      await refreshSyncStatus()
    } else {
      toast.error(t('toast.scanFailed'))
    }
  } catch {
    toast.error(t('toast.scanFailed'))
  }
}

</script>

<template>
  <div class="space-y-6">
    <!-- Page Header -->
    <div>
      <h1 class="text-2xl font-bold text-text-primary">{{ t('dashboard.title') }}</h1>
      <p class="text-text-secondary">{{ t('app.tagline') }}</p>
    </div>

    <!-- Sync Banner (during auto/manual sync) -->
    <div
      v-if="syncing"
      class="flex items-center gap-3 p-4 rounded-lg bg-accent/10 border border-accent/20"
      data-testid="syncing-banner"
    >
      <span class="loading-spinner" />
      <span class="text-text-primary font-medium">{{ t('dashboard.syncingBanner') }}</span>
    </div>

    <!-- Sync Error Banner -->
    <div
      v-if="syncError"
      class="flex items-center justify-between p-4 rounded-lg bg-error/10 border border-error/20"
      data-testid="sync-error-banner"
    >
      <div class="flex items-center gap-3">
        <Icon name="AlertCircle" :size="20" class="text-error" />
        <span class="text-error">{{ syncError }}</span>
      </div>
      <button
        class="px-3 py-1 rounded-md bg-error/20 text-error hover:bg-error/30 transition-colors text-sm font-medium"
        @click="startSync"
      >
        {{ t('dashboard.retry') }}
      </button>
    </div>

    <!-- Stats Grid -->
    <div class="grid-cards" data-testid="stats-cards">
      <Card class="min-h-[140px] flex flex-col justify-center" data-testid="stat-libraries">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-lg bg-accent/10 text-accent">
            <Icon name="Database" :size="24" />
          </div>
          <div>
            <p class="text-3xl font-bold text-text-primary">{{ stats.libraries }}</p>
            <p class="text-text-secondary">{{ t('dashboard.stats.libraries') }}</p>
          </div>
        </div>
      </Card>

      <Card class="min-h-[140px] flex flex-col justify-center" data-testid="stat-series">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-lg bg-accent/10 text-accent">
            <Icon name="ListVideo" :size="24" />
          </div>
          <div>
            <p class="text-3xl font-bold text-text-primary">{{ stats.series }}</p>
            <p class="text-text-secondary">{{ t('dashboard.stats.series') }}</p>
          </div>
        </div>
      </Card>

      <Card class="min-h-[140px] flex flex-col justify-center" data-testid="stat-episodes">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-lg bg-accent/10 text-accent">
            <Icon name="Film" :size="24" />
          </div>
          <div>
            <p class="text-3xl font-bold text-text-primary">{{ stats.episodes }}</p>
            <p class="text-text-secondary">{{ t('dashboard.stats.episodes') }}</p>
          </div>
        </div>
      </Card>

      <Card class="min-h-[140px] flex flex-col justify-center" data-testid="stat-markers">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-lg bg-accent/10 text-accent">
            <Icon name="Bookmark" :size="24" />
          </div>
          <div>
            <p class="text-3xl font-bold text-text-primary">{{ stats.markers }}</p>
            <p class="text-text-secondary">{{ t('dashboard.stats.markers') }}</p>
          </div>
        </div>
      </Card>

      <Card class="min-h-[140px] flex flex-col justify-center" data-testid="stat-activeSessions">
        <div class="flex items-center gap-4">
          <div class="p-3 rounded-lg bg-accent/10 text-accent">
            <Icon name="Users" :size="24" />
          </div>
          <div>
            <p class="text-3xl font-bold text-text-primary">{{ stats.activeSessions }}</p>
            <p class="text-text-secondary">{{ t('dashboard.stats.activeSessions') }}</p>
          </div>
        </div>
      </Card>

      <!-- Last Processing + Sync Info Card -->
      <Card class="min-h-[140px] flex flex-col justify-center" data-testid="last-processing">
        <div class="flex items-center justify-between mb-4">
          <div class="flex items-center gap-4">
            <div class="p-3 rounded-lg bg-accent/10 text-accent flex-shrink-0">
              <Icon name="Clock" :size="24" />
            </div>
            <div>
              <p class="text-lg font-bold text-text-primary">
                {{ lastProcessing ? formatDateTime(lastProcessing.finishedAt) : t('dashboard.neverProcessed') }}
              </p>
              <p class="text-text-secondary">{{ t('dashboard.stats.lastProcessing') }}</p>
            </div>
          </div>
          <div class="flex items-center gap-2">
            <span
              v-if="lastProcessing"
              class="badge"
              :class="getStatusBadgeClass(lastProcessing.status)"
              data-testid="status-badge"
            >
              {{ t(`dashboard.status.${lastProcessing.status}`) }}
            </span>
          </div>
        </div>
        <div v-if="lastProcessing" class="text-sm text-text-secondary">
          {{ t('dashboard.processed') }}: {{ lastProcessing.processed }} ·
          {{ t('dashboard.skipped') }}: {{ lastProcessing.skipped }} ·
          {{ t('dashboard.errors') }}: {{ lastProcessing.errors }}
        </div>
        <div v-if="lastProcessing?.durationSeconds" class="text-sm text-text-tertiary mt-1">
          <Icon name="Timer" :size="14" class="inline mr-1" />
          {{ formatDuration(lastProcessing.durationSeconds) }}
        </div>

        <!-- Sync Info: lastSyncAt + Sync Now button -->
        <div class="mt-4 pt-3 border-t border-border">
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2 text-sm">
              <Icon name="RefreshCw" :size="14" class="text-text-muted" />
              <span class="text-text-muted">
                {{ t('dashboard.lastSyncAt') }}:
                <span class="text-text-secondary">
                  {{ stats.lastSyncAt ? `há ${relativeTime(stats.lastSyncAt)}` : t('dashboard.neverSynced') }}
                </span>
              </span>
            </div>
            <button
              class="px-3 py-1.5 rounded-md bg-accent/10 text-accent hover:bg-accent/20 transition-colors text-sm font-medium flex items-center gap-1.5 disabled:opacity-50 disabled:cursor-not-allowed"
              :disabled="syncing"
              data-testid="sync-now-btn"
              @click="startSync"
            >
              <span v-if="syncing" class="loading-spinner loading-spinner-sm" />
              <Icon v-else name="RefreshCw" :size="14" />
              {{ syncing ? t('dashboard.syncing') : t('dashboard.syncNow') }}
            </button>
          </div>
        </div>
      </Card>
    </div>

    <!-- Recent Activity -->
    <div class="grid-cards md:grid-cols-2">
      <!-- Recent Sessions -->
      <Card data-testid="sessions-table">
        <div class="flex items-center justify-between mb-4">
          <h2 class="text-lg font-semibold text-text-primary">{{ t('dashboard.recentSessions') }}</h2>
          <span class="badge badge-neutral">{{ recentSessions.length }}</span>
        </div>

        <div v-if="loading" class="flex justify-center py-8">
          <span class="loading-spinner" />
        </div>

        <div v-else-if="recentSessions.length === 0" class="empty-state py-8">
          <Icon :name="'Users'" class="empty-state-icon" />
          <p>{{ t('dashboard.noSessions') }}</p>
        </div>

        <div v-else class="space-y-3">
          <div
            v-for="session in recentSessions"
            :key="session.machineIdentifier"
            class="flex items-center justify-between p-3 bg-bg-secondary rounded-lg"
            data-testid="session-row"
          >
            <div class="flex items-center gap-3">
              <div class="w-10 h-10 rounded-full bg-accent/10 flex items-center justify-center">
                <Icon :name="session.isMovie ? 'Film' : (session.product === 'Plex Web' ? 'Monitor' : 'Tv')" :size="20" class="text-accent" />
              </div>
              <div>
                <p class="font-medium text-text-primary">
                  {{ session.product }}
                  <span v-if="session.platform && session.platform !== 'Desconhecido'"> ({{ session.platform }})</span>
                  <span v-else-if="session.machineIdentifier"> ({{ session.machineIdentifier.slice(0, 8) }})</span>
                </p>
                <p class="text-sm text-text-secondary">
                  <span v-if="session.isMovie" class="font-medium">{{ session.movieTitle }}</span>
                  <span v-else>{{ session.seriesTitle }} — S{{ String(session.seasonNumber).padStart(2, '0') }}E{{ String(session.episodeNumber).padStart(2, '0') }} · {{ session.episodeTitle }}</span>
                </p>
              </div>
            </div>
            <div class="text-right">
              <p class="text-sm font-medium text-text-primary">{{ session.positionMs ? formatTime(session.positionMs) : '--' }}</p>
              <p class="text-xs text-text-muted">{{ session.state }}</p>
            </div>
          </div>
        </div>
      </Card>

      <!-- Recent Skips -->
      <Card>
        <div class="flex items-center justify-between mb-4">
          <h2 class="text-lg font-semibold text-text-primary">{{ t('dashboard.recentSkips') }}</h2>
          <span class="badge badge-neutral">{{ recentSkips.length }}</span>
        </div>

        <div v-if="loading" class="flex justify-center py-8">
          <span class="loading-spinner" />
        </div>

        <div v-else-if="recentSkips.length === 0" class="empty-state py-8">
          <Icon :name="'SkipForward'" class="empty-state-icon" />
          <p>{{ t('dashboard.noSkips') }}</p>
        </div>

        <div v-else class="space-y-3">
          <div
            v-for="skip in recentSkips"
            :key="skip.timestamp + skip.ratingKey"
            class="flex items-center justify-between p-3 bg-bg-secondary rounded-lg"
          >
            <div class="flex items-center gap-3">
              <div class="p-2 rounded-lg" :class="skip.markerKind === 'intro' ? 'bg-info-soft text-info' : 'bg-warning-soft text-warning'">
                <Icon :name="skip.markerKind === 'intro' ? 'SkipForward' : 'SkipBack'" :size="18" />
              </div>
              <div>
                <p class="font-medium text-text-primary">{{ skip.markerKind === 'intro' ? 'Intro' : 'Créditos' }} pulado</p>
                <p class="text-sm text-text-secondary">
                  {{ skip.product }} • {{ new Date(skip.timestamp).toLocaleString() }}
                </p>
              </div>
            </div>
            <div class="text-right">
              <p class="text-sm font-medium text-text-primary">{{ formatTime(skip.skippedToMs - skip.skippedFromMs) }} pulados</p>
            </div>
          </div>
        </div>
      </Card>
    </div>
  </div>
</template>
