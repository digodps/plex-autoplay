<script setup lang="ts">
import { ref, nextTick, onMounted } from 'vue'
import type { Ref } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'
import Icon from '@/components/Icon.vue'

interface Props {
  logs: TelemetryLogEntry[]
  autoFollow: boolean
  scrollTarget?: Ref<HTMLElement | null> | HTMLElement | null
}

const props = defineProps<Props>()
const emit = defineEmits<{
  scroll: []
  resumeAutoFollow: []
  scrollBottom: []
  logClick: [entry: TelemetryLogEntry]
}>()

const consoleRef = ref<HTMLElement | null>(null)
const logCount = ref(0)

function getLevelColor(level: string): string {
  switch (level?.toUpperCase()) {
    case 'DEBUG': return 'text-gray-500'
    case 'INFORMATION': case 'INFO': return 'text-green-500'
    case 'WARNING': case 'WARN': return 'text-yellow-500'
    case 'ERROR': return 'text-red-500'
    case 'FATAL': return 'text-red-500 font-bold'
    default: return 'text-gray-400'
  }
}

function getRelativeTime(timestamp: string): string {
  const now = Date.now()
  const then = new Date(timestamp).getTime()
  const diff = Math.floor((now - then) / 1000)
  if (diff < 5) return 'agora'
  if (diff < 60) return `${diff}s atrás`
  const mins = Math.floor(diff / 60)
  if (mins < 60) return `${mins}min atrás`
  return `${Math.floor(mins / 60)}h atrás`
}

function formatTimestamp(timestamp: string): string {
  return new Date(timestamp).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
}

// Auto-scroll effect
import { watch, onUnmounted } from 'vue'
let scrollTimer: ReturnType<typeof requestAnimationFrame> | null = null

watch(
  () => [props.logs.length, props.autoFollow],
  ([newLen]) => {
    if (consoleRef.value && props.autoFollow) {
      if (scrollTimer) cancelAnimationFrame(scrollTimer)
      scrollTimer = requestAnimationFrame(() => {
        if (consoleRef.value) {
          consoleRef.value.scrollTop = consoleRef.value.scrollHeight
        }
      })
    }
  }
)

onUnmounted(() => {
  if (scrollTimer) cancelAnimationFrame(scrollTimer)
})

function truncateTraceId(traceId?: string): string {
  if (!traceId) return '--------'
  return traceId.slice(0, 8)
}
</script>

<template>
  <div class="card p-0 overflow-hidden">
    <div
      ref="consoleRef"
      class="bg-[#0d1117] text-green-400 font-mono text-sm p-4 h-[500px] overflow-y-auto custom-scrollbar"
      role="log"
      aria-live="polite"
    >
      <div v-if="logs.length === 0" class="text-gray-500 text-center py-8">
        Aguardando logs...
      </div>
      <div
        v-for="(log, idx) in logs"
        :key="log.timestamp + log.message + idx"
        class="leading-relaxed hover:bg-white/5 px-2 py-0.5 -mx-2 rounded cursor-pointer transition-colors"
        @click="$emit('logClick', log)"
      >
        <span class="text-gray-500 select-none">
          {{ formatTimestamp(log.timestamp) }}
        </span>
        <span :class="getLevelColor(log.level)" class="mx-2 select-none">
          [{{ (log.level || 'INFO').toUpperCase().padEnd(7) }}]
        </span>
        <span class="text-gray-300">
          {{ log.message }}
        </span>
        <span v-if="log.traceId" class="ml-2 text-blue-400 text-xs select-none hover:underline">
          <Icon name="Link" :size="12" class="inline" />
          {{ truncateTraceId(log.traceId) }}
        </span>
      </div>
      <div v-if="logs.length > 0" class="h-4" />
    </div>

    <!-- Controls bar -->
    <div class="bg-bg-secondary border-t border-border px-4 py-2 flex items-center justify-between">
      <div class="text-xs text-text-muted">
        {{ logs.length }} logs
      </div>
      <div class="flex items-center gap-2">
        <button
          v-if="!autoFollow"
          class="btn btn-xs btn-ghost"
          @click="$emit('resumeAutoFollow')"
          :title="'Retomar auto-scroll'"
        >
          <Icon name="Play" :size="12" />
          Retomar
        </button>
        <button
          class="btn btn-xs btn-ghost"
          @click="$emit('scrollBottom')"
          :title="'Ir para o fim'"
        >
          <Icon name="ChevronsDown" :size="12" />
        </button>
      </div>
    </div>
  </div>
</template>
