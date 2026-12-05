import { ref, shallowRef } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'

export { type TelemetryLogEntry } from '@/services/api'

export interface TelemetrySseConfig {
  onLog?: (entry: TelemetryLogEntry) => void
  onConnected?: () => void
  onError?: (error: Event) => void
}

export function useTelemetrySse(config: TelemetrySseConfig = {}) {
  const isConnected = ref(false)
  const isStreaming = ref(false)
  let eventSource: EventSource | null = null

  // Mutable config holder so that filter changes can update live
  const configRef = shallowRef(config)

  function updateConfig(partial: Partial<TelemetrySseConfig>) {
    configRef.value = { ...configRef.value, ...partial }
  }

  function connect(level?: string, since?: string, traceId?: string, textSearch?: string) {
    if (eventSource) {
      eventSource.close()
    }

    const params = new URLSearchParams()
    if (level) params.set('level', level)
    if (since) params.set('since', since)
    if (traceId) params.set('traceId', traceId)
    if (textSearch) params.set('text', textSearch)
    const query = params.toString() ? `?${params.toString()}` : ''
    const apiBase = import.meta.env.VITE_API_BASE_URL || ''
    eventSource = new EventSource(`${apiBase}/api/telemetry/logs/stream${query}`, { withCredentials: true })

    eventSource.onopen = () => {
      isConnected.value = true
      isStreaming.value = true
    }

    eventSource.addEventListener('connected', () => {
      isConnected.value = true
      configRef.value.onConnected?.()
    })

    eventSource.addEventListener('log', (event) => {
      const data = JSON.parse(event.data)
      configRef.value.onLog?.(data.data)
    })

    eventSource.addEventListener('heartbeat', () => {
      // Heartbeat received, connection alive
    })

    eventSource.onerror = (err) => {
      isConnected.value = false
      configRef.value.onError?.(err)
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

  function reconnect(level?: string, since?: string, traceId?: string, textSearch?: string) {
    disconnect()
    // Wait 1-2 seconds before reconnecting (native EventSource behavior)
    setTimeout(() => {
      connect(level, since, traceId, textSearch)
    }, 1500)
  }

  return {
    isConnected,
    isStreaming,
    connect,
    disconnect,
    reconnect,
    updateConfig
  }
}
