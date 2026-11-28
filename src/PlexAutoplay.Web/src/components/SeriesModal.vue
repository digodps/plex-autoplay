<script setup lang="ts">
import { ref, onMounted, onUnmounted, watch, computed, nextTick } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/composables/useApi'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'

interface Props {
  library: {
    key: string
    title: string
  } | null
  open: boolean
}

const props = defineProps<Props>()
const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()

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
    const response = await api.series.list(props.library!.key, params)
    if (response.ok) {
      const data = await response.json()
      if (append) {
        series.value.push(...data.items)
      } else {
        series.value = data.items
      }
      total.value = data.totalSize
    }
  } catch (e) {
    console.error('Failed to load series:', e)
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
  if (loadingMore.value || !hasMore.value || !props.library) return
  currentPage.value++
  await loadSeries(true)
}

function handleIntersection(entries: IntersectionObserverEntry[]) {
  if (entries[0].isIntersecting && hasMore.value && !loadingMore.value) {
    loadMore()
  }
}

watch(() => props.open, async (val) => {
  if (val && props.library) {
    await nextTick()
    loadSeries()
  }
})

watch(() => searchQuery.value, () => {
  onSearch()
})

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
</script>

<template>
  <Teleport to="body">
    <div v-if="open" class="modal-overlay fixed inset-0 z-50 flex items-center justify-center p-4" @click.self="emit('close')">
      <div class="modal-fullscreen bg-[var(--color-bg-primary)] rounded-[var(--radius-card)] shadow-[var(--shadow-dropdown)] w-full max-w-[80rem] h-[90vh] max-h-[90vh] flex flex-col overflow-hidden animate-fade-in">
        <!-- Header -->
        <div class="modal-header flex items-center justify-between px-6 py-4 border-b border-[var(--color-border)] flex-shrink-0">
          <div class="flex items-center gap-4">
            <div class="w-10 h-10 rounded-lg bg-accent/10 flex items-center justify-center">
              <Icon name="Tv" :size="22" class="text-accent" />
            </div>
            <div>
              <h2 class="text-lg font-semibold text-text-primary truncate max-w-[400px]">{{ props.library?.title }}</h2>
              <p class="text-sm text-text-secondary">{{ series.length }} / {{ total }} {{ t('libraries.seriesCount') }}</p>
            </div>
          </div>
          <button class="btn btn-ghost p-2" @click="emit('close')" aria-label="Close">
            <Icon name="X" :size="20" />
          </button>
        </div>

        <!-- Search -->
        <div class="px-6 py-4 border-b border-[var(--color-border)] flex-shrink-0">
          <div class="relative max-w-md">
            <input
              type="text"
              :placeholder="t('libraries.searchSeries')"
              class="input pr-10 w-full"
              @input="formatSearchInput"
              :value="searchQuery"
              autocomplete="off"
            />
            <Icon name="Search" :size="18" class="absolute right-3 top-1/2 -translate-y-1/2 text-text-muted pointer-events-none" />
          </div>
        </div>

        <!-- Series Grid -->
        <div class="modal-body flex-1 overflow-y-auto p-6" ref="scrollContainer">
          <div v-if="loading && series.length === 0" class="flex justify-center py-12">
            <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
          </div>

          <div v-else-if="series.length === 0" class="text-center py-12">
            <Icon name="Search" :size="48" class="text-text-muted mx-auto mb-4" />
            <h3 class="text-lg font-medium text-text-primary mb-2">{{ t('libraries.noSeriesFound') }}</h3>
            <p class="text-text-secondary">{{ t('libraries.tryDifferentSearch') }}</p>
          </div>

          <div v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <Card
              v-for="s in series"
              :key="s.ratingKey"
              class="p-3 flex flex-col h-full group animate-slide-up"
              hover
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
      </div>
    </div>
  </Teleport>
</template>

<style scoped>
@keyframes fade-in {
  from { opacity: 0; transform: scale(0.95); }
  to { opacity: 1; transform: scale(1); }
}
.animate-fade-in {
  animation: fade-in 0.15s ease-out;
}

@keyframes slide-up {
  from { opacity: 0; transform: translateY(12px); }
  to { opacity: 1; transform: translateY(0); }
}
.animate-slide-up {
  animation: slide-up 0.25s ease-out both;
}

.modal-overlay {
  background: rgba(0, 0, 0, 0.5);
  backdrop-filter: blur(4px);
}
</style>