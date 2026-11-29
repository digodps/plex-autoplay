<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Modal from '@/components/Modal.vue'

const toast = useToast()
const { t } = useI18n()

function getLogLevelBadgeClass(level: string): string {
  const classes: Record<string, string> = {
    debug: 'badge-ghost',
    info: 'badge-info',
    warn: 'badge-warning',
    warning: 'badge-warning',
    skip: 'badge-warning',
    error: 'badge-error',
    fatal: 'badge-error',
  }
  return classes[level.toLowerCase()] || 'badge-ghost'
}

function getStatusBadgeClass(status: string): string {
  const classes: Record<string, string> = {
    queued: 'badge-info',
    running: 'badge-warning animate-pulse',
    completed: 'badge-success',
    failed: 'badge-error',
    cancelled: 'badge-ghost',
  }
  return classes[status] || 'badge-ghost'
}

const logs = ref<any[]>([])
const logsLoading = ref(false)
const logsPage = ref(1)
const logsPageSize = 50
const logsTotalPages = ref(1)
const logsFilter = ref({ jobId: '', level: '', text: '', from: '', to: '' })

// Modal state
const selectedLog = ref<any | null>(null)
const showLogModal = ref(false)

const debounceTimer = ref<ReturnType<typeof setTimeout> | null>(null)

const paginationText = computed(() =>
  t('logs.pagination.page', { current: logsPage.value, total: logsTotalPages.value })
)

function debouncedLoadLogs(resetPage = true) {
  if (debounceTimer.value) clearTimeout(debounceTimer.value)
  debounceTimer.value = setTimeout(() => loadLogs(resetPage), 300)
}

async function loadLogs(resetPage = true) {
  if (resetPage) logsPage.value = 1
  logsLoading.value = true
  try {
    const params: Record<string, any> = {
      page: logsPage.value,
      pageSize: logsPageSize,
    }
    if (logsFilter.value.jobId) params.jobId = logsFilter.value.jobId
    if (logsFilter.value.level) params.level = logsFilter.value.level
    if (logsFilter.value.text) params.text = logsFilter.value.text
    if (logsFilter.value.from) params.from = logsFilter.value.from
    if (logsFilter.value.to) params.to = logsFilter.value.to

    const res = await api.logs.list(params)
    if (!res.ok) throw new Error('Falha ao carregar logs')
    const data = await res.json()
    logs.value = data
    // Estimate total pages - if we got less than pageSize, we're on the last page
    logsTotalPages.value = data.length < logsPageSize ? logsPage.value : logsPage.value + 1
  } catch (e: unknown) {
    toast.error(e instanceof Error ? e.message : 'Erro ao carregar logs')
    console.error('Failed to load logs:', e)
  } finally {
    logsLoading.value = false
  }
}

function clearLogsFilter() {
  if (debounceTimer.value) clearTimeout(debounceTimer.value)
  logsFilter.value = { jobId: '', level: '', text: '', from: '', to: '' }
  loadLogs()
}

async function nextLogsPage() {
  if (logsPage.value < logsTotalPages.value) {
    logsPage.value++
    await loadLogs(false)
  }
}

async function prevLogsPage() {
  if (logsPage.value > 1) {
    logsPage.value--
    await loadLogs(false)
  }
}

function openLogModal(log: any) {
  selectedLog.value = log
  showLogModal.value = true
}

function closeLogModal() {
  showLogModal.value = false
  selectedLog.value = null
}

onMounted(() => {
  loadLogs()
})
</script>

<template>
  <div class="space-y-6">
    <div>
      <h1 class="text-2xl font-bold text-text-primary">{{ t('nav.logs') }}</h1>
      <p class="text-text-secondary">{{ t('logs.description') }}</p>
    </div>
    <div class="card p-6">
      <div class="space-y-4 mb-6">
        <div class="flex flex-wrap gap-4 items-end">
          <div class="flex-1 min-w-[200px]">
            <label class="label">
              <span class="label-text">{{ t('logs.filter.jobId') }}</span>
              <input
                type="text"
                class="input input-bordered w-full"
                v-model="logsFilter.jobId"
                :placeholder="t('logs.filter.jobIdPlaceholder')"
                @input="() => debouncedLoadLogs()"
              />
            </label>
          </div>
          <div class="flex-1 min-w-[150px]">
            <label class="label">
              <span class="label-text">{{ t('logs.filter.level') }}</span>
              <select class="input input-bordered w-full" v-model="logsFilter.level" @change="() => loadLogs()">
                <option value="">{{ t('logs.filter.allLevels') }}</option>
                <option value="debug">{{ t('logs.level.debug') }}</option>
                <option value="info">{{ t('logs.level.info') }}</option>
                <option value="warn">{{ t('logs.level.warn') }}</option>
                <option value="skip">{{ t('logs.level.skip') }}</option>
                <option value="error">{{ t('logs.level.error') }}</option>
                <option value="fatal">{{ t('logs.level.fatal') }}</option>
              </select>
            </label>
          </div>
          <div class="flex-1 min-w-[200px]">
            <label class="label">
              <span class="label-text">{{ t('logs.filter.text') }}</span>
              <input
                type="text"
                class="input input-bordered w-full"
                v-model="logsFilter.text"
                :placeholder="t('logs.filter.textPlaceholder')"
                @input="() => debouncedLoadLogs()"
              />
            </label>
          </div>
          <div class="flex-1 min-w-[180px]">
            <label class="label">
              <span class="label-text">{{ t('logs.filter.from') }}</span>
              <input
                type="datetime-local"
                class="input input-bordered w-full"
                v-model="logsFilter.from"
                @change="() => loadLogs()"
              />
            </label>
          </div>
          <div class="flex-1 min-w-[180px]">
            <label class="label">
              <span class="label-text">{{ t('logs.filter.to') }}</span>
              <input
                type="datetime-local"
                class="input input-bordered w-full"
                v-model="logsFilter.to"
                @change="() => loadLogs()"
              />
            </label>
          </div>
          <div class="flex gap-2">
            <button class="btn btn-ghost" @click="clearLogsFilter">
              <Icon name="RotateCcw" :size="18" class="mr-2" /> {{ t('logs.filter.clear') }}
            </button>
          </div>
        </div>
      </div>

      <!-- Logs Table -->
      <div class="overflow-x-auto">
        <table class="table w-full">
          <thead>
            <tr>
              <th class="w-[160px]">{{ t('logs.columns.timestamp') }}</th>
              <th class="w-[100px]">{{ t('logs.columns.level') }}</th>
              <th class="w-[80px]">{{ t('logs.columns.jobId') }}</th>
              <th class="w-[100px]">{{ t('logs.columns.jobStatus') }}</th>
              <th>{{ t('logs.columns.message') }}</th>
              <th class="w-[200px]">{{ t('logs.columns.suggestion') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr
              v-for="log in logs"
              :key="log.timestamp + log.message"
              @click="openLogModal(log)"
              class="hover:bg-base-200/50 cursor-pointer transition-colors"
              title="Clique para ver detalhes"
            >
              <td class="font-mono text-sm">{{ new Date(log.timestamp).toLocaleString() }}</td>
              <td>
                <span class="badge" :class="getLogLevelBadgeClass(log.level)">
                  {{ log.level }}
                </span>
              </td>
              <td class="font-mono text-xs text-text-secondary">
                {{ log.jobId ? log.jobId.substring(0, 8) : '-' }}
              </td>
              <td>
                <span v-if="log.jobStatus" class="badge" :class="getStatusBadgeClass(log.jobStatus)">
                  {{ log.jobStatus }}
                </span>
                <span v-else class="text-text-muted">-</span>
              </td>
              <td class="max-w-[400px] truncate" :title="log.message">{{ log.message }}</td>
              <td class="max-w-[200px] truncate text-text-secondary" :title="log.suggestion">{{ log.suggestion || '-' }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Log Details Modal -->
      <Modal
        v-model="showLogModal"
        title="Detalhes do Log"
        size="lg"
        @close="closeLogModal"
      >
        <div v-if="selectedLog" class="space-y-4 text-sm">
          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Nível</span>
            <p class="mt-1">
              <span class="badge" :class="getLogLevelBadgeClass(selectedLog.level)">
                {{ selectedLog.level?.toUpperCase() }}
              </span>
            </p>
          </div>

          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Timestamp</span>
            <p class="font-mono bg-base-200 p-2 rounded mt-1">{{ new Date(selectedLog.timestamp).toLocaleString() }}</p>
          </div>

          <div v-if="selectedLog.jobId">
            <span class="font-semibold text-text-secondary block text-xs uppercase">Job ID</span>
            <p class="font-mono bg-base-200 p-2 rounded mt-1 text-xs">{{ selectedLog.jobId }}</p>
          </div>

          <div v-if="selectedLog.jobStatus">
            <span class="font-semibold text-text-secondary block text-xs uppercase">Status do Job</span>
            <p class="mt-1">
              <span class="badge" :class="getStatusBadgeClass(selectedLog.jobStatus)">
                {{ selectedLog.jobStatus }}
              </span>
            </p>
          </div>

          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Mensagem</span>
            <div class="bg-base-200 p-3 rounded mt-1 font-mono text-xs whitespace-pre-wrap break-all max-h-[200px] overflow-y-auto">
              {{ selectedLog.message }}
            </div>
          </div>

          <div v-if="selectedLog.suggestion">
            <span class="font-semibold text-text-secondary block text-xs uppercase">Sugestão</span>
            <div class="bg-warning/10 text-warning-content border border-warning/20 p-3 rounded mt-1 text-xs">
              {{ selectedLog.suggestion }}
            </div>
          </div>
        </div>

        <template #footer>
          <button class="btn" @click="closeLogModal">Fechar</button>
        </template>
      </Modal>

      <!-- Pagination -->
      <div class="flex items-center justify-between mt-4 pt-4 border-t">
        <p class="text-sm text-text-secondary">
          {{ paginationText }}
        </p>
        <div class="flex gap-2">
          <button
            class="btn btn-sm btn-ghost"
            @click="prevLogsPage"
            :disabled="logsPage === 1"
          >
            Previous
          </button>
          <button
            class="btn btn-sm btn-ghost"
            @click="nextLogsPage"
            :disabled="logsPage === logsTotalPages"
          >
            Next
          </button>
        </div>
      </div>
    </div>
  </div>
</template>