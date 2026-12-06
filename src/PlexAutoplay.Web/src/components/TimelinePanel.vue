<script setup lang="ts">
import { ref, watch, type Ref } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'
import Icon from '@/components/Icon.vue'

interface Props {
  logs: TelemetryLogEntry[]
  autoFollowing?: boolean
  scrollTarget?: Ref<HTMLElement | null> | HTMLElement | null
  onScroll?: () => void
}

const props = defineProps<Props>()

const internalScrollRef = ref<HTMLElement | null>(null)

function getLevelBadgeClass(level: string): string {
  switch (level?.toUpperCase()) {
    case 'DEBUG': return 'badge-ghost'
    case 'INFORMATION': case 'INFO': return 'badge-info'
    case 'WARNING': case 'WARN': return 'badge-warning'
    case 'ERROR': return 'badge-error'
    case 'FATAL': return 'badge-error'
    default: return 'badge-ghost'
  }
}

function formatTime(timestamp: string): string {
  return new Date(timestamp).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

function truncateTraceId(traceId?: string): string {
  if (!traceId) return '--------'
  return traceId.slice(0, 8)
}

// Auto-scroll when new logs arrive
watch(
  () => props.logs.length,
  () => {
    if (props.autoFollowing && internalScrollRef.value) {
      requestAnimationFrame(() => {
        internalScrollRef.value!.scrollTop = internalScrollRef.value!.scrollHeight
      })
    }
  }
)
</script>

<template>
  <div class="card p-0">
    <div v-if="logs.length === 0" class="text-center text-text-muted py-12">
      <Icon name="GitBranch" :size="48" class="mx-auto opacity-50 mb-2" />
      <p>Aguardando logs...</p>
    </div>

    <div v-else class="p-0">
      <!-- Auto-scroll paused badge -->
      <div v-if="!autoFollowing" class="flex items-center gap-2 p-2 bg-yellow-500/10 border border-yellow-500/30 rounded m-2">
        <Icon name="Pause" :size="14" />
        <span class="text-xs text-yellow-500">{{ $t('telemetry.autoScroll.paused') }}</span>
      </div>

      <div
        ref="internalScrollRef"
        class="overflow-y-auto max-h-[32rem] p-4 space-y-3"
        @scroll="onScroll?.()"
      >
        <div
          v-for="(log, idx) in logs"
          :key="log.timestamp + log.message + idx"
          class="flex items-start gap-3 p-3 rounded-lg border border-border hover:bg-bg-secondary transition-colors"
          :class="log.traceId && idx > 0 && logs[idx - 1]?.traceId === log.traceId ? 'border-l-2 border-l-accent/50 border-l-dashed' : ''"
        >
          <div class="flex-1 min-w-0">
            <div class="flex items-center gap-2 mb-1">
              <span class="text-xs text-text-muted font-mono">{{ formatTime(log.timestamp) }}</span>
              <span class="badge text-xs" :class="getLevelBadgeClass(log.level)">
                {{ (log.level || 'INFO').toUpperCase() }}
              </span>
              <span v-if="log.traceId" class="text-xs text-blue-400 font-mono cursor-pointer hover:underline flex items-center gap-1">
                <Icon name="Link" :size="12" />
                {{ truncateTraceId(log.traceId) }}
              </span>
              <span v-if="log.spanId" class="text-xs text-purple-400 font-mono">
                {{ log.spanId.slice(0, 8) }}
              </span>
            </div>
            <p class="text-sm text-text-primary truncate">
              {{ log.message }}
            </p>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
