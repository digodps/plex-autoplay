<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'
import Icon from '@/components/Icon.vue'

interface Props {
  logs: TelemetryLogEntry[]
}

const props = defineProps<Props>()

const sortColumn = ref<'timestamp' | 'level'>('timestamp')
const sortDirection = ref<'asc' | 'desc'>('desc')
const currentPage = ref(1)
const pageSize = 50

const sortedLogs = ref([...props.logs])

function toggleSort(column: 'timestamp' | 'level') {
  if (sortColumn.value === column) {
    sortDirection.value = sortDirection.value === 'asc' ? 'desc' : 'asc'
  } else {
    sortColumn.value = column
    sortDirection.value = 'desc'
  }
  // Re-sort logs
  sortedLogs.value = [...props.logs].sort((a, b) => {
    if (sortColumn.value === 'timestamp') {
      const diff = new Date(a.timestamp).getTime() - new Date(b.timestamp).getTime()
      return sortDirection.value === 'asc' ? diff : -diff
    }
    if (sortColumn.value === 'level') {
      const order = ['DEBUG', 'INFO', 'WARNING', 'ERROR', 'FATAL']
      const aLevel = order.indexOf((a.level || '').toUpperCase())
      const bLevel = order.indexOf((b.level || '').toUpperCase())
      const diff = aLevel - bLevel
      return sortDirection.value === 'asc' ? diff : -diff
    }
    return 0
  })
}

// Re-sort when logs change
watch(() => props.logs, () => {
  sortedLogs.value = [...props.logs].sort((a, b) => {
    if (sortColumn.value === 'timestamp') {
      const diff = new Date(a.timestamp).getTime() - new Date(b.timestamp).getTime()
      return sortDirection.value === 'asc' ? diff : -diff
    }
    if (sortColumn.value === 'level') {
      const order = ['DEBUG', 'INFO', 'WARNING', 'ERROR', 'FATAL']
      const aLevel = order.indexOf((a.level || '').toUpperCase())
      const bLevel = order.indexOf((b.level || '').toUpperCase())
      const diff = aLevel - bLevel
      return sortDirection.value === 'asc' ? diff : -diff
    }
    return 0
  })
}, { deep: true })

// Pagination
const totalPages = ref(Math.max(1, Math.ceil(props.logs.length / pageSize)))

function getPageData() {
  const start = (currentPage.value - 1) * pageSize
  return sortedLogs.value.slice(start, start + pageSize)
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
</script>

<template>
  <div class="card p-0 overflow-hidden">
    <div class="overflow-x-auto">
      <table class="table w-full">
        <thead>
          <tr class="border-b border-border">
            <th
              class="cursor-pointer hover:text-accent"
              @click="toggleSort('timestamp')"
            >
              <span class="flex items-center gap-1">
                {{ $t('logs.columns.timestamp') }}
                <Icon v-if="sortColumn === 'timestamp'" :name="sortDirection === 'asc' ? 'ChevronsUpDown' : 'ChevronDown'" :size="12" />
              </span>
            </th>
            <th
              class="cursor-pointer hover:text-accent"
              @click="toggleSort('level')"
            >
              <span class="flex items-center gap-1">
                Nível
                <Icon v-if="sortColumn === 'level'" :name="sortDirection === 'asc' ? 'ChevronsUpDown' : 'ChevronDown'" :size="12" />
              </span>
            </th>
            <th class="w-[100px]">Trace ID</th>
            <th class="w-[100px]">Span ID</th>
            <th>Mensagem</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="log in getPageData()"
            :key="log.timestamp + log.message"
            class="hover:bg-base-200/50 cursor-pointer transition-colors"
          >
            <td class="font-mono text-xs">{{ new Date(log.timestamp).toLocaleString('pt-BR', { hour: '2-digit', minute: '2-digit', second: '2-digit' }) }}</td>
            <td>
              <span class="badge text-xs" :class="getLevelBadgeClass(log.level)">
                {{ (log.level || 'INFO').toUpperCase() }}
              </span>
            </td>
            <td class="font-mono text-xs text-blue-400">{{ truncateTraceId(log.traceId) }}</td>
            <td class="font-mono text-xs text-purple-400">{{ truncateTraceId(log.spanId) }}</td>
            <td class="max-w-[400px] truncate">{{ log.message }}</td>
          </tr>
          <tr v-if="getPageData().length === 0">
            <td colspan="5" class="text-center text-text-muted py-8">
              Nenhum log encontrado
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Pagination -->
    <div class="flex items-center justify-between px-4 py-2 border-t border-border">
      <span class="text-xs text-text-muted">
        {{ pageSize }} por página · {{ logs.length }} total
      </span>
      <div class="flex gap-1">
        <button
          class="btn btn-xs btn-ghost"
          :disabled="currentPage <= 1"
          @click="currentPage--"
        >
          <Icon name="ChevronLeft" :size="14" />
        </button>
        <span class="btn btn-xs btn-ghost px-2">{{ currentPage }}/{{ totalPages }}</span>
        <button
          class="btn btn-xs btn-ghost"
          :disabled="currentPage >= totalPages"
          @click="currentPage++"
        >
          <Icon name="ChevronRight" :size="14" />
        </button>
      </div>
    </div>
  </div>
</template>
