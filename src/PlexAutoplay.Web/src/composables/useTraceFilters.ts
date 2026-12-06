import { ref, computed } from 'vue'
import type { EventType } from './useTraceOrdering'

export function useTraceFilters(initialEventType: EventType | '' = ('' as EventType | '')) {
  const eventType = ref<EventType | ''>(initialEventType)

  const hasActiveFilters = computed(() => Boolean(eventType.value))

  function setEventType(value: string) {
    if (value === '' || (value === 'processing' || value === 'detected' || value === 'skipped' || value === 'error')) {
      eventType.value = value as EventType | ''
    }
  }

  function clearEventType() {
    eventType.value = ''
  }

  return { eventType, hasActiveFilters, setEventType, clearEventType }
}
