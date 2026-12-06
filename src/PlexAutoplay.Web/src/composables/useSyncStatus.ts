import { ref, onMounted, onUnmounted } from 'vue'
import { api } from '@/composables/useApi'

interface LastProcessing {
  status: string
  processed: number
  skipped: number
  errors: number
  durationSeconds?: number
  startedAt: string
  finishedAt: string
}

const isSyncRunning = ref(false)
const lastProcessing = ref<LastProcessing | null>(null)
let pollInterval: ReturnType<typeof setInterval> | null = null

async function fetchSyncStatus() {
  try {
    const response = await api.dashboard.summary()
    if (response.ok) {
      const data = await response.json()
      lastProcessing.value = data.lastProcessing ?? null
      isSyncRunning.value = data.lastProcessing?.status === 'running' || data.lastProcessing?.status === 'queued'
    }
  } catch {
    // Ignore errors, keep previous state
  }
}

export function useSyncStatus(isWebSocketActive = false) {
  onMounted(() => {
    fetchSyncStatus()
    // WebSocket active → 15s poll (monitor only); inactive → 5s poll
    const interval = isWebSocketActive ? 15000 : 5000
    pollInterval = setInterval(fetchSyncStatus, interval)
  })

  onUnmounted(() => {
    if (pollInterval) {
      clearInterval(pollInterval)
      pollInterval = null
    }
  })

  return {
    isSyncRunning,
    lastProcessing,
    refresh: fetchSyncStatus
  }
}
