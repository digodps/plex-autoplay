import { ref, computed, watch } from 'vue'

export interface TelemetryFilters {
  level: string
  traceId: string
  text: string
  from: string
  to: string
}

export function useTelemetryFilters(
  initialFilters: Partial<TelemetryFilters> = {},
  onFiltersChanged?: (filters: TelemetryFilters) => void
) {
  const level = ref(initialFilters.level ?? '')
  const traceId = ref(initialFilters.traceId ?? '')
  const text = ref(initialFilters.text ?? '')
  const from = ref(initialFilters.from ?? '')
  const to = ref(initialFilters.to ?? '')

  const filters = computed<TelemetryFilters>(() => ({
    level: level.value,
    traceId: traceId.value,
    text: text.value,
    from: from.value,
    to: to.value
  }))

  const hasActiveFilters = computed<boolean>(() =>
    Boolean(level.value || traceId.value || text.value || from.value || to.value)
  )

  // Debounced text search (300ms)
  let textTimer: ReturnType<typeof setTimeout> | null = null
  watch(text, (newText) => {
    if (textTimer) clearTimeout(textTimer)
    textTimer = setTimeout(() => {
      onFiltersChanged?.(filters.value)
    }, 300)
  })

  // Immediate changes for other filters
  watch([level, traceId, from, to], () => {
    onFiltersChanged?.(filters.value)
  })

  function resetFilters() {
    level.value = ''
    traceId.value = ''
    text.value = ''
    from.value = ''
    to.value = ''
    onFiltersChanged?.(filters.value)
  }

  // Exposed setter for components that need to update filters directly
  function setFilter(name: keyof TelemetryFilters, value: string) {
    switch (name) {
      case 'level': level.value = value; break
      case 'traceId': traceId.value = value; break
      case 'text': text.value = value; break
      case 'from': from.value = value; break
      case 'to': to.value = value; break
    }
    onFiltersChanged?.(filters.value)
  }

  return {
    level,
    traceId,
    text,
    from,
    to,
    filters,
    hasActiveFilters,
    resetFilters,
    setFilter
  }
}
