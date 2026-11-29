<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch, computed } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { api } from '@/composables/useApi'
import { useToast } from '@/composables/useToast'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import Breadcrumb from '@/components/Breadcrumb.vue'

const router = useRouter()
const toast = useToast()
const { t } = useI18n()

const props = defineProps<{
  libraryKey: string
  libraryTitle?: string
}>()

const libraryKey = computed(() => props.libraryKey)
const libraryTitle = computed(() => props.libraryTitle || '')

const series = ref<any[]>([])
const loading = ref(false)
const loadingMore = ref(false)
const searchQuery = ref('')
const currentPage = ref(1)
const pageSize = 24
const total = ref(0)
const hasMore = computed(() => series.value.length < total.value)
const observerTarget = ref<HTMLElement | null>(null)

async function loadSeries(append = false) {
  if (append) {
    loadingMore.value = true
  } else {
    loading.value = true
    series.value = []
    currentPage.value = 1
  }

  try {
    const params = {
      page: currentPage.value,
      pageSize,
      query: searchQuery.value || undefined,
    }
    const response = await api.series.list(libraryKey.value, params)
    if (response.ok) {
      const data = await response.json()
      if (append) {
        series.value.push(...data.items)
      } else {
        series.value = data.items
      }
      total.value = data.totalSize
    } else if (response.status === 500 || response.status === 502) {
      // Plex not configured or connection failed
      const data = await response.json().catch(() => ({}))
      if (data?.error?.includes?.('Plex') || response.status === 502) {
        toast.error('Plex não configurado. Configure nas Configurações.')
      } else {
        toast.error(t('toast.syncFailed'))
      }
    }
  } catch (e) {
    console.error('Failed to load series:', e)
    toast.error('Plex não configurado. Configure nas Configurações.')
  } finally {
    loading.value = false
    loadingMore.value = false
  }
}

function onSearch() {
  currentPage.value = 1
  loadSeries()
}

async function loadMore() {
  if (loadingMore.value || !hasMore.value) return
  currentPage.value++
  await loadMore()
}

function handleIntersection(entries: IntersectionObserverEntry[]) {
  if (entries[0].isIntersecting && hasMore.value && !loadingMore.value) {
    loadMore()
  }
}

watch(() => searchQuery.value, () => {
  onSearch()
})

watch(() => libraryKey.value, () => {
  loadSeries()
}, { immediate: true })

let observer: IntersectionObserver | null = null

function setupObserver() {
  if (observer) observer.disconnect()
  if (!observerTarget.value) return
  observer = new IntersectionObserver(handleIntersection, {
    rootMargin: '200px',
    threshold: 0,
  })
  observer.observe(observerTarget.value)
}

watch(observerTarget, (el) => {
  if (el) setupObserver()
})

onMounted(() => setupObserver())

onUnmounted(() => {
  if (observer) observer.disconnect()
})

function formatSearchInput(e: Event) {
  const target = e.target as HTMLInputElement
  searchQuery.value = target.value
}

function goToMarkers(seriesItem: any) {
  router.push({
    name: 'series-markers',
    params: {
      libraryKey: libraryKey.value,
      seriesKey: seriesItem.ratingKey,
    },
    query: {
      seriesTitle: seriesItem.title,
      libraryTitle: libraryTitle.value,
    },
  })
}

function goBack() {
  router.push({ name: 'libraries' })
}
</script>

<template>
  <div class="space-y-6">
    <!-- Breadcrumb -->
    <Breadcrumb
      :items="[
        { label: t('nav.libraries'), to: { name: 'libraries' } },
        { label: libraryTitle || t('libraries.title'), disabled: true }
      ]"
    />

    <!-- Header -->
    <div class="flex items-center justify-between flex-wrap gap-4">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ libraryTitle || t('libraries.title') }}</h1>
        <p class="text-text-secondary">{{ series.length }} / {{ total }} {{ t('libraries.seriesCount') }}</p>
      </div>
    </div>

    <!-- Search -->
    <div class="flex-shrink-0">
      <div class="relative max-w-md">
        <input
          type="text"
          :placeholder="t('libraries.searchSeries')"
          class="input pr-10 w-full"
          @input="formatSearchInput"
          :value="searchQuery"
          autocomplete="off"
          data-testid="series-search"
        />
        <Icon name="Search" :size="18" class="absolute right-3 top-1/2 -translate-y-1/2 text-text-muted pointer-events-none" />
      </div>
    </div>

    <!-- Series Grid -->
    <div v-if="loading && series.length === 0" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else-if="series.length === 0" class="card p-12 text-center">
      <Icon name="Search" :size="48" class="text-text-muted mx-auto mb-4" />
      <h3 class="text-lg font-medium text-text-primary mb-2">{{ t('libraries.noSeriesFound') }}</h3>
      <p class="text-text-secondary">{{ t('libraries.tryDifferentSearch') }}</p>
    </div>

    <div v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4" data-testid="series-grid">
      <Card
        v-for="s in series"
        :key="s.ratingKey"
        class="p-3 flex flex-col h-full group animate-slide-up cursor-pointer"
        hover
        @click="goToMarkers(s)"
        data-testid="series-card"
      >
        <div class="relative aspect-[2/3] rounded-lg overflow-hidden bg-[var(--color-bg-tertiary)] mb-3">
          <img
            v-if="s.thumb"
            :src="s.thumb"
            :alt="s.title"
            class="w-full h-full object-cover transition-transform duration-300 group-hover:scale-105"
            loading="lazy"
          />
          <div v-else class="w-full h-full flex items-center justify-center">
            <Icon name="Tv" :size="32" class="text-text-muted" />
          </div>
        </div>
        <div class="flex-1 min-h-0">
          <h4 class="font-medium text-text-primary truncate mb-1">{{ s.title }}</h4>
          <p v-if="s.genre" class="text-sm text-text-secondary truncate">{{ s.genre }}</p>
        </div>
      </Card>

      <!-- Load more trigger -->
      <div ref="observerTarget" class="col-span-full h-8 flex items-center justify-center" v-if="hasMore" />
    </div>

    <div v-if="loadingMore" class="flex justify-center py-4">
      <span class="loading-spinner" :style="{ width: '24px', height: '24px', borderWidth: '2px' }" />
    </div>
  </div>
</template>

<style scoped>
@keyframes slide-up {
  from { opacity: 0; transform: translateY(12px); }
  to { opacity: 1; transform: translateY(0); }
}
.animate-slide-up {
  animation: slide-up 0.25s ease-out both;
}
</style>