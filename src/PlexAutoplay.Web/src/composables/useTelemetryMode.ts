import { ref, readonly, watchEffect } from 'vue'

const STORAGE_KEY = 'telemetry:v1:mode'
const VALID_MODES = ['console', 'timeline', 'table'] as const
type TelemetryMode = typeof VALID_MODES[number]

function isTelemetryMode(value: string): value is TelemetryMode {
  return VALID_MODES.includes(value as TelemetryMode)
}

export function useTelemetryMode(initialMode?: TelemetryMode) {
  const stored = localStorage.getItem(STORAGE_KEY)
  const mode = ref<TelemetryMode>(
    initialMode && isTelemetryMode(initialMode)
      ? initialMode
      : (stored && isTelemetryMode(stored) ? stored : 'console')
  )

  function setMode(newMode: TelemetryMode) {
    if (VALID_MODES.includes(newMode)) {
      mode.value = newMode
      localStorage.setItem(STORAGE_KEY, newMode)
    }
  }

  return {
    mode,
    setMode
  }
}
