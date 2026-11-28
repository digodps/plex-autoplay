<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'

const route = useRoute()
const router = useRouter()
const toast = useToast()
const { t } = useI18n()

const seriesKey = route.params.seriesKey as string
const series = ref<any>(null)
const episodes = ref<any[]>([])
const loading = ref(true)
const selectedEpisode = ref<any>(null)

async function loadSeriesDetail() {
  loading.value = true
  try {
    const response = await api.series.episodes(seriesKey)
    if (response.ok) {
      const data = await response.json()
      episodes.value = data
      if (data.length > 0) {
        series.value = {
          title: data[0].grandparentTitle,
          thumb: data[0].grandparentThumb,
        }
      }
    }
  } catch (e) {
    console.error('Failed to load series detail:', e)
  } finally {
    loading.value = false
  }
}

function formatDuration(seconds: number) {
  const hours = Math.floor(seconds / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  if (hours > 0) return `${hours}h ${minutes}m`
  return `${minutes}m`
}

function goBack() {
  router.push({ name: 'series' })
}

function openEpisode(episode: any) {
  selectedEpisode.value = episode
}

onMounted(() => {
  loadSeriesDetail()
})

watch(() => route.params.seriesKey, loadSeriesDetail)
</script>

<template>
  <div class="space-y-6">
    <div class="flex items-center gap-4">
      <button class="btn btn-ghost p-2" @click="goBack" aria-label="Back">
        <Icon name="ArrowLeft" :size="20" />
      </button>
      <div v-if="series">
        <img
          v-if="series.thumb"
          :src="series.thumb"
          :alt="series.title"
          class="w-16 h-16 rounded-lg object-cover"
        />
        <div v-else class="w-16 h-16 rounded-lg bg-bg-tertiary flex items-center justify-center">
          <Icon name="Tv" :size="24" class="text-text-muted" />
        </div>
        <div>
          <h1 class="text-2xl font-bold text-text-primary">{{ series.title }}</h1>
        </div>
      </div>
    </div>

    <div v-if="loading" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else class="space-y-4">
      <Card v-for="ep in episodes" :key="ep.rating_key" class="p-4 flex flex-col sm:flex-row sm:items-center gap-4">
        <div class="flex items-center gap-4 flex-shrink-0">
          <img
            v-if="ep.thumb"
            :src="ep.thumb"
            :alt="ep.title"
            class="w-24 h-16 rounded object-cover"
          />
          <div v-else class="w-24 h-16 rounded bg-bg-tertiary flex items-center justify-center">
            <Icon name="Film" :size="20" class="text-text-muted" />
          </div>
          <div class="flex-1 min-w-0">
            <p class="font-medium text-text-primary">{{ ep.season }}x{{ ep.episode.toString().padStart(2, '0') }} - {{ ep.title }}</p>
            <p class="text-sm text-text-secondary">{{ formatDuration(ep.duration_seconds || 0) }}</p>
          </div>
        </div>

        <div class="flex items-center gap-3">
          <span
            :class="['badge', ep.watched ? 'badge-success' : 'badge-neutral']"
            class="whitespace-nowrap"
          >
            <Icon :name="ep.watched ? 'CheckCircle' : 'Circle'" :size="14" class="mr-1" />
            {{ ep.watched ? t('series.watched') : t('series.unwatched') }}
          </span>

          <div v-if="ep.watch_progress > 0" class="text-sm text-text-secondary">
            {{ Math.round((ep.watch_progress / ep.duration_seconds) * 100) }}%
          </div>

          <button class="btn btn-ghost p-2" @click="openEpisode(ep)" aria-label="Details">
            <Icon name="Info" :size="18" />
          </button>
        </div>
      </Card>
    </div>
  </div>
</template>