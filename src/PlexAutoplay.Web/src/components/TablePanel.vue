<script setup lang="ts">
import { ref, computed, watch } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'
import Icon from '@/components/Icon.vue'
import { STATUS_PRIORITY } from '@/composables/useTraceOrdering'

interface Props {
  logs: TelemetryLogEntry[]
}

const props = defineProps<Props>()

const sortColumn = ref<'none' | 'timestamp' | 'level' | 'status'>('none')
const sortOrder = ref<'asc' | 'desc'>('desc')
const currentPage = ref(1)
const pageSize = 50

const statusOrder: Record<string, number> = {
  DEBUG: 0, INFO: 1, INFORMATION: 1, WARNING: 2, WARN: 2, ERROR: 3, FATAL: 4
}

const sortCycles = ['none', 'status', 'timestamp', 'level'] as const

function toggleSort() {
  const currentIdx = sortCycles.indexOf(sortColumn.value as any)
  const nextIdx = (currentIdx + 1) % sortCycles.length
  sortColumn.value = sortCycles[nextIdx] as any
  if (sortColumn.value !== 'none') {
    sortOrder.value = 'desc'
  }
}

const sortedLogs = computed(() => {
  if (sortColumn.value === 'none') return [...props.logs]

  if (sortColumn.value === 'status') {
    const sorted = props.logs.map((log, idx) => ({ ...log, _idx: idx }))
    sorted.sort((a, b) => {
      const propsA = (a.properties as Record<string, string>) || {}
      const propsB = (b.properties as Record<string, string>) || {}
      const statusA = propsA['EventType'] || propsA['eventType'] || ''
      const statusB = propsB['EventType'] || propsB['eventType'] || ''
      const priorityA = STATUS_PRIORITY[statusA.toLowerCase()] ?? 99
      const priorityB = STATUS_PRIORITY[statusB.toLowerCase()] ?? 99
      const diff = priorityA - priorityB
      if (diff !== 0) return sortOrder.value === 'asc' ? diff : -diff
      return sortOrder.value === 'asc' ? (a._idx ?? 0) - (b._idx ?? 0) : (b._idx ?? 0) - (a._idx ?? 0)
    })
    return sorted.map(({ _idx, ...rest }) => rest as TelemetryLogEntry)
  }

  const sorted = [...props.logs]
  sorted.sort((a, b) => {
    if (sortColumn.value === 'level') {
      const aOrder = statusOrder[a.level?.toUpperCase() ?? ''] ?? 99
      const bOrder = statusOrder[b.level?.toUpperCase() ?? ''] ?? 99
      const diff = aOrder - bOrder
      return sortOrder.value === 'asc' ? diff : -diff
    }
    // timestamp
    const aTime = Date.parse(a.timestamp)
    const bTime = Date.parse(b.timestamp)
    const diff = aTime - bTime
    return sortOrder.value === 'asc' ? diff : -diff
  })
  return sorted
})

const totalPages = computed(() => Math.max(1, Math.ceil(sortedLogs.value.length / pageSize)))

const paginatedLogs = computed(() => {
  const start = (currentPage.value - 1) * pageSize
  return sortedLogs.value.slice(start, start + pageSize)
})

function goToPage(page: number) {
  currentPage.value = Math.max(1, Math.min(page, totalPages.value))
}

function getStatusIcon(log: TelemetryLogEntry): string {
  const props = (log.properties as Record<string, string>) || {}
  const status = (props['EventType'] || props['eventType'] || '').toLowerCase()
  const icons: Record<string, string> = {
    error: '❌', processing: '⏳', detected: '✅', skipped: '⏭'
  }
  return icons[status] || '📋'
}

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

function truncateTraceId(traceId?: string): string {
  if (!traceId) return '--------'
  return traceId.slice(0, 8)
}

watch(() => props.logs, () => {
  currentPage.value = 1
}, { deep: true })
</script>

<template>
  <div class="card p-0">
    <div v-if="logs.length === 0" class="text-center text-text-muted py-12">
      <Icon name="GitBranch" :size="48" class="mx-auto opacity-50 mb-2" />
      <p>Aguardando logs...</p>
    </div>

    <div v-else>
      <!-- Sortable Header -->
      <div class="px-4 py-2 border-b border-border bg-bg-secondary/50 flex items-center text-xs text-text-muted font-medium uppercase tracking-wider">
        <span class="w-28 text-right cursor-pointer hover:text-text-primary" @click="toggleSort()">
          Timestamp {{ sortColumn === 'timestamp' ? (sortOrder === 'asc' ? '↑' : '↓') : '' }}
        </span>
        <span class="w-20 text-center cursor-pointer hover:text-text-primary" @click="toggleSort()">
          Nível {{ sortColumn === 'level' ? (sortOrder === 'asc' ? '↑' : '↓') : '' }}
        </span>
        <span class="w-20 text-center cursor-pointer hover:text-text-primary" @click="toggleSort()">
          Status {{ sortColumn === 'status' ? (sortOrder === 'asc' ? '↑' : '↓') : '' }}
        </span>
        <span class="w-24 text-center">Trace</span>
        <span class="w-24 text-center">Span</span>
        <span class="flex-1">Mensagem</span>
      </div>

      <!-- Log Rows -->
      <div class="divide-y divide-border">
        <div
          v-for="log in paginatedLogs"
          :key="log.timestamp + log.message"
          class="px-4 py-2 flex items-center gap-4 text-sm hover:bg-bg-secondary/30 transition-colors"
        >
          <span class="w-28 text-right text-text-muted font-mono text-xs">
            {{ new Date(log.timestamp).toLocaleTimeString('pt-BR') }}
          </span>
          <span class="w-20 text-center">
            <span class="badge text-xs" :class="getLevelBadgeClass(log.level)">
              {{ (log.level || 'INFO').toUpperCase() }}
            </span>
          </span>
          <span class="w-20 text-center">
            {{ getStatusIcon(log) }}
          </span>
          <span class="w-24 text-center text-blue-400 font-mono text-xs truncate">
            {{ log.traceId ? log.traceId.slice(0, 8) : '--------' }}
          </span>
          <span class="w-24 text-center text-purple-400 font-mono text-xs truncate">
            {{ log.spanId ? log.spanId.slice(0, 8) : '--------' }}
          </span>
          <span class="flex-1 text-text-primary truncate">
            {{ log.message }}
          </span>
        </div>
      </div>

      <!-- Pagination -->
      <div v-if="totalPages > 1" class="px-4 py-2 border-t border-border flex items-center justify-between text-xs text-text-muted">
        <span>{{ sortedLogs.length }} logs · {{ $t('pagination.page', { current: currentPage, total: totalPages }) }}</span>
        <div class="flex gap-1">
          <button class="btn btn-ghost btn-xs" :disabled="currentPage === 1" @click="goToPage(currentPage - 1)">
            ←
          </button>
          <span class="px-2 py-1">{{ currentPage }} / {{ totalPages }}</span>
          <button class="btn btn-ghost btn-xs" :disabled="currentPage === totalPages" @click="goToPage(currentPage + 1)">
            →
          </button>
        </div>
      </div>
    </div>
  </div>
</template>
