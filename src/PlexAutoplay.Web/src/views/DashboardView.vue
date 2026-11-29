<script setup lang="ts">
import { ref, onMounted, onUnmounted } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import { useSyncStatus } from '@/composables/useSyncStatus'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import SyncButton from '@/components/SyncButton.vue'

const router = useRouter()
const authStore = useAuthStore()
const toast = useToast()
const { t } = useI18n()
const { lastProcessing, refresh: refreshSyncStatus } = useSyncStatus()

function formatDateTime(iso: string): string {
  const d = new Date(iso)
  return d.toLocaleString()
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
})

const recentSessions = ref<any[]>([])
const recentSkips = ref<any[]>([])
const loading = ref(true)
let eventSource: EventSource | null = null

async function loadDashboard() {
  loading.value = true
  try {
    // Summary counts + last processing
    const summaryRes = await api.dashboard.summary()
    if (!summaryRes.ok) throw new Error('Falha ao carregar resumo')
    const data = await summaryRes.json()
    stats.value.libraries = data.libraries ?? 0
    stats.value.series = data.series ?? 0
    stats.value.episodes = data.episodes ?? 0
    stats.value.markers = data.markers ?? 0
    stats.value.activeSessions = data.activeSessions ?? 0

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
  const token = authStore.token
  const apiBase = import.meta.env.VITE_API_BASE_URL || ''
  // EventSource não suporta header Authorization diretamente, passamos via query string se necessário ou endpoint aberto. Como o endpoint /api/sessions/stream exige auth se aplicável, vamos passar token na query string se o backend suportar, ou conectar diretamente. Vamos verificar se AuthMiddleware protege SSE.
  // Como o JwtAuthenticationMiddleware intercepta /api, vamos passar o token via param `access_token` ou usar fetch streaming se necessário.
  // Vamos usar EventSource com o token na query string ou simplificar.
  const url = `${apiBase}/api/sessions/stream${token ? `?access_token=${encodeURIComponent(token)}` : ''}`
  eventSource = new EventSource(url)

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

onMounted(() => {
  loadDashboard()
  setupEventSource()
})

onUnmounted(() => {
  if (eventSource) {
    eventSource.close()
    eventSource = null
  }
})

function formatTime(ms: number) {
  const hours = Math.floor(ms / 3600000)
  const minutes = Math.floor((ms % 3600000) / 60000)
  return `${hours}h ${minutes}m`
}

async function scanLibraries() {
  toast.info(t('toast.scanStarted'))
  try {
    const libsRes = await api.plex.libraries()
    if (libsRes.ok) {
      const libs = await libsRes.json()
      for (const lib of libs) {
        await api.plex.scanLibrary(lib.key)
      }
      toast.success(t('toast.scanCompleted'))
    }
  } catch {
    toast.error(t('toast.scanFailed'))
  }
}

async function syncPlex() {
  toast.info(t('toast.syncStarted'))
  try {
    // Sync Plex libraries
    const libsRes = await api.plex.libraries()
    if (libsRes.ok) {
      const libs = await libsRes.json()
      for (const lib of libs) {
        await api.plex.scanLibrary(lib.key)
      }
    }
    // Sync markers
    await api.markers.sync()
    toast.success(t('toast.syncCompleted'))
    await loadDashboard()
    await refreshSyncStatus()
  } catch {
    toast.error(t('toast.syncFailed'))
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
            <SyncButton
            :action="syncPlex"
            icon="RotateCcw"
            label=""
            variant="secondary"
            size="sm"
            :title="t('dashboard.syncAll')"
            test-id="sync-btn"
          />
          </div>
        </div>
        <div v-if="lastProcessing" class="text-sm text-text-secondary">
          {{ t('dashboard.processed') }}: {{ lastProcessing.processed }} ·
          {{ t('dashboard.skipped') }}: {{ lastProcessing.skipped }} ·
          {{ t('dashboard.errors') }}: {{ lastProcessing.errors }}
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