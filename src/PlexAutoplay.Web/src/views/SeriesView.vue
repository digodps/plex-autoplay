<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'

const router = useRouter()
const toast = useToast()
const { t } = useI18n()

const series = ref<any[]>([])
const loading = ref(true)
const searchQuery = ref('')
const currentPage = ref(1)
const pageSize = ref(24)
const totalSize = ref(0)

async function loadSeries() {
  loading.value = true
  try {
    const response = await api.series.list({
      page: currentPage.value,
      pageSize: pageSize.value,
      query: searchQuery.value || undefined,
    })
    if (response.ok) {
      const data = await response.json()
      series.value = data.items
      totalSize.value = data.totalSize
    }
  } catch (e) {
    console.error('Failed to load series:', e)
  } finally {
    loading.value = false
  }
}

function goToSeries(seriesKey: string) {
  router.push({ name: 'series-detail', params: { seriesKey } })
}

function formatDate(dateString: string | null) {
  if (!dateString) return ''
  return new Date(dateString).toLocaleString()
}

let searchTimeout: ReturnType<typeof setTimeout>
watch(searchQuery, () => {
  clearTimeout(searchTimeout)
  searchTimeout = setTimeout(() => {
    currentPage.value = 1
    loadSeries()
  }, 300)
})

onMounted(() => {
  loadSeries()
})
</script>

<template>
  <div class="space-y-6">
    <div class="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('series.title') }}</h1>
        <p class="text-text-secondary">{{ series.length }} {{ t('common.of') }} {{ totalSize }}</p>
      </div>
      <div class="relative w-full sm:w-64">
        <Icon name="Search" :size="18" class="absolute left-3 top-1/2 -translate-y-1/2 text-text-muted" />
        <input
          type="text"
          v-model="searchQuery"
          class="input pl-10"
          :placeholder="t('series.search')"
        />
      </div>
    </div>

    <div v-if="loading" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else-if="series.length === 0" class="card p-12 text-center">
      <Icon :name="'Tv'" :size="48" class="text-text-muted mx-auto mb-4" />
      <h2 class="text-xl font-semibold text-text-primary mb-2">{{ t('series.noSeries') }}</h2>
      <p class="text-text-secondary">{{ t('libraries.connectPlex') }}</p>
    </div>

    <div v-else>
      <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4 gap-4">
        <Card
          v-for="s in series"
          :key="s.ratingKey"
          class="p-0 overflow-hidden hover:shadow-lg transition-shadow cursor-pointer"
          @click="goToSeries(s.ratingKey)"
        >
          <div class="aspect-[2/3] bg-bg-tertiary relative overflow-hidden">
            <img
              v-if="s.thumb"
              :src="s.thumb"
              :alt="s.title"
              class="w-full h-full object-cover transition-transform duration-300 hover:scale-105"
            />
            <div v-else class="w-full h-full flex items-center justify-center">
              <Icon name="Tv" :size="32" class="text-text-muted" />
            </div>
          </div>
          <div class="p-3">
            <h3 class="font-medium text-text-primary truncate">{{ s.title }}</h3>
            <p v-if="s.genre" class="text-sm text-text-secondary truncate">{{ s.genre }}</p>
          </div>
        </Card>
      </div>

      <!-- Pagination -->
      <div class="flex items-center justify-between mt-6 pt-4 border-t border-border-faint">
        <div class="text-sm text-text-secondary">
          {{ t('common.page') }} {{ currentPage }} {{ t('common.of') }} {{ Math.ceil(totalSize / pageSize) }}
        </div>
        <div class="flex items-center gap-2">
          <button
            class="btn btn-secondary btn-sm"
            :disabled="currentPage === 1"
            @click="currentPage--"
          >
            <Icon name="ChevronLeft" :size="16" />
          </button>
          <button
            class="btn btn-secondary btn-sm"
            :disabled="currentPage >= Math.ceil(totalSize / pageSize)"
            @click="currentPage++"
          >
            <Icon name="ChevronRight" :size="16" />
          </button>
        </div>
      </div>
    </div>
  </div>
</template>