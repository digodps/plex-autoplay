import { ref } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'

export { type TelemetryLogEntry } from '@/services/api'

export interface TelemetrySseConfig {
  onLog?: (entry: TelemetryLogEntry) => void
  onConnected?: () => void
  onError?: (error: Event) => void
  level?: string
  since?: string
}

export function useTelemetrySse(config: TelemetrySseConfig = {}) {
  const isConnected = ref(false)
  const isStreaming = ref(false)
  let eventSource: EventSource | null = null

  function connect() {
    if (eventSource) {
      eventSource.close()
    }

    const params = new URLSearchParams()
    if (config.level) params.set('level', config.level)
    if (config.since) params.set('since', config.since)
    const query = params.toString() ? `?${params.toString()}` : ''
    const apiBase = import.meta.env.VITE_API_BASE_URL || ''
    eventSource = new EventSource(`${apiBase}/api/telemetry/logs/stream${query}`, { withCredentials: true })

    eventSource.onopen = () => {
      isConnected.value = true
      isStreaming.value = true
    }

    eventSource.addEventListener('connected', () => {
      isConnected.value = true
      config.onConnected?.()
    })

    eventSource.addEventListener('log', (event) => {
      const data = JSON.parse(event.data)
      config.onLog?.(data.data)
    })

    eventSource.addEventListener('heartbeat', () => {
      // Heartbeat received, connection alive
    })

    eventSource.onerror = (err) => {
      isConnected.value = false
      config.onError?.(err)
    }
  }

  function disconnect() {
    if (eventSource) {
      eventSource.close()
      eventSource = null
    }
    isConnected.value = false
    isStreaming.value = false
  }

  function reconnect(since?: string) {
    disconnect()
    // Wait 1-2 seconds before reconnecting (native EventSource behavior)
    setTimeout(() => {
      connect()
    }, 1500)
  }

  return {
    isConnected,
    isStreaming,
    connect,
    disconnect,
    reconnect
  }
}
