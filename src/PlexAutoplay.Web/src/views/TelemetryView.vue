<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch, computed } from 'vue'
import { useTelemetrySse, type TelemetryLogEntry } from '@/composables/useTelemetrySse'
import { useTelemetryFilters } from '@/composables/useTelemetryFilters'
import { useConsoleScroll } from '@/composables/useConsoleScroll'
import { useTelemetryMode } from '@/composables/useTelemetryMode'
import { useI18n } from 'vue-i18n'
import { useToast } from '@/composables/useToast'
import Icon from '@/components/Icon.vue'
import ModeSelector from '@/components/ModeSelector.vue'
import FilterBar from '@/components/FilterBar.vue'
import ConsolePanel from '@/components/ConsolePanel.vue'
import TimelinePanel from '@/components/TimelinePanel.vue'
import TablePanel from '@/components/TablePanel.vue'
import TraceDetailDrawer from '@/components/TraceDetailDrawer.vue'

const { t } = useI18n()
const toast = useToast()

// Composables
const { mode, setMode } = useTelemetryMode()
const { level, traceId, text, from: filterFrom, to: filterTo, filters, resetFilters, hasActiveFilters, setFilter, eventType } = useTelemetryFilters()
const { autoFollowing, scrollTarget, scrollToBottom, handleScroll, resumeAutoFollow } = useConsoleScroll(true)
const { isConnected, isStreaming, connect, disconnect, reconnect } = useTelemetrySse({
  onConnected: () => { toast.success(t('telemetry.sse.connected')) },
  onError: () => { toast.error(t('telemetry.sse.error')) },
  onLog: (entry) => {
    handleLogEntry(entry)
  }
})

// Shared logs state
const logs = ref<TelemetryLogEntry[]>([])
const MAX_LOGS = 5000
const showClearConfirm = ref(false)
const selectedLog = ref<TelemetryLogEntry | null>(null)
const showTraceDrawer = ref(false)
const wasConnected = ref(false)

function handleLogEntry(entry: TelemetryLogEntry) {
  logs.value.push(entry)
  if (logs.value.length > MAX_LOGS) {
    logs.value = logs.value.slice(-MAX_LOGS)
  }
  // Auto-scroll if in console mode and following
  if (mode.value === 'console' && autoFollowing.value) {
    scrollToBottom()
  }
}

// Filtered logs by eventType (local client-side filter)
const filteredLogs = computed(() => {
  if (!eventType.value) return logs.value
  return logs.value.filter(log => {
    const props = log.properties as Record<string, string> | undefined
    // Try multiple possible field names for event type
    return props?.['EventType']?.toLowerCase() === eventType.value ||
           props?.['eventType']?.toLowerCase() === eventType.value ||
           props?.['event_type']?.toLowerCase() === eventType.value
  })
})

// Clear logs (local only)
function clearLogs() {
  if (localStorage.getItem('telemetry:v1:require-confirm-clear') === 'true') {
    showClearConfirm.value = true
  } else {
    logs.value = []
  }
}
function confirmClear() {
  logs.value = []
  showClearConfirm.value = false
}

// SSE reconnect with catch-up when reconnecting after losing connection
watch(() => isConnected.value, (val) => {
  if (val && wasConnected.value) {
    reconnect(level.value, filterFrom.value, traceId.value, text.value)
  }
  wasConnected.value = val
})

// Connect on mount
onMounted(() => {
  connect(level.value, filterFrom.value, traceId.value, text.value)
})

onUnmounted(() => {
  disconnect()
})

// Watch mode change for scroll reset
watch(() => mode.value, () => {
  if (mode.value === 'console') {
    setTimeout(scrollToBottom, 100)
  }
})

// Filter change handler — clear old logs and reconnect with updated filters
function onFiltersChanged() {
  logs.value = []
  disconnect()
  setTimeout(() => {
    connect(level.value, filterFrom.value, traceId.value, text.value)
  }, 500)
}

// Trace detail handler
function onLogClick(entry: TelemetryLogEntry) {
  selectedLog.value = entry
  showTraceDrawer.value = true
}
</script>

<template>
  <div class="space-y-4">
    <!-- Header -->
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('nav.telemetry') }}</h1>
        <p class="text-text-secondary text-sm">
          <span v-if="isStreaming" class="text-success">●</span>
          <span v-else class="text-text-muted">○</span>
          {{ t('telemetry.description') }}
        </p>
      </div>
      <div class="flex items-center gap-2">
        <button
          class="btn btn-sm btn-ghost"
          @click="connect(level, filterFrom, traceId, text)"
          :title="t('telemetry.reload')"
        >
          <Icon name="RotateCcw" :size="16" />
          {{ t('telemetry.reload') }}
        </button>
        <button
          class="btn btn-sm btn-ghost"
          @click="clearLogs"
          :title="t('telemetry.clearLogs')"
        >
          <Icon name="Trash2" :size="16" />
          {{ t('telemetry.clearLogs') }}
        </button>
      </div>
    </div>

    <!-- Mode Selector -->
    <ModeSelector @mode-changed="(m) => setMode(m as 'console' | 'timeline' | 'table')" />

    <!-- Filter Bar -->
    <FilterBar
      :filters="filters"
      :has-active-filters="hasActiveFilters"
      :set-filter="setFilter"
      @reset="resetFilters"
      @changed="onFiltersChanged"
    />

    <!-- Panels (switch by mode) -->
    <ConsolePanel
      v-if="mode === 'console'"
      :logs="logs"
      :auto-follow="autoFollowing"
      :scroll-target="scrollTarget"
      @scroll="handleScroll"
      @resume-auto-follow="resumeAutoFollow"
      @scroll-bottom="scrollToBottom"
      @log-click="onLogClick"
    />

    <TimelinePanel
      v-else-if="mode === 'timeline'"
      :logs="filteredLogs"
      :auto-following="autoFollowing"
      :scroll-target="scrollTarget"
      @scroll="handleScroll"
      @resume-auto-follow="resumeAutoFollow"
    />

    <TablePanel
      v-else-if="mode === 'table'"
      :logs="logs"
    />

    <!-- Trace Detail Drawer -->
    <TraceDetailDrawer
      :log="selectedLog"
      :open="showTraceDrawer"
      @close="showTraceDrawer = false"
    />

    <!-- Clear Confirmation Modal -->
    <Teleport to="body">
      <div v-if="showClearConfirm" class="fixed inset-0 z-50 flex items-center justify-center bg-black/40">
        <div class="bg-bg-primary rounded-lg p-6 max-w-sm w-full">
          <h3 class="text-lg font-semibold mb-2">{{ t('telemetry.clear.confirm.title') }}</h3>
          <p class="text-text-secondary mb-4">{{ t('telemetry.clear.confirm.message') }}</p>
          <div class="flex gap-2 justify-end">
            <button class="btn btn-sm" @click="showClearConfirm = false">
              {{ t('telemetry.clear.confirm.cancel') }}
            </button>
            <button class="btn btn-sm btn-error" @click="confirmClear">
              {{ t('telemetry.clear.confirm.yes') }}
            </button>
          </div>
        </div>
      </div>
    </Teleport>
  </div>
</template>
