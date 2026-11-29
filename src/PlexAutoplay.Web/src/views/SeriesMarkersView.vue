<script setup lang="ts">
import { ref, onMounted, watch, computed, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { api } from '@/composables/useApi'
import { useToast } from '@/composables/useToast'
import { useTimeMask } from '@/composables/useTimeMask'
import { useSyncStatus } from '@/composables/useSyncStatus'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import Breadcrumb from '@/components/Breadcrumb.vue'
import SyncButton from '@/components/SyncButton.vue'

const router = useRouter()
const toast = useToast()
const { t } = useI18n()
const { refresh: refreshSyncStatus } = useSyncStatus()

const props = defineProps<{
  libraryKey: string
  seriesKey: string
  seriesTitle?: string
  libraryTitle?: string
}>()

const libraryKey = computed(() => props.libraryKey)
const seriesKey = computed(() => props.seriesKey)
const seriesTitle = computed(() => props.seriesTitle || '')
const libraryTitle = computed(() => props.libraryTitle || '')

const episodes = ref<any[]>([])
const loading = ref(true)
const saving = ref<Record<string, boolean>>({})
const reprocessing = ref(false)
const reprocessingEpisode = ref<string | null>(null)

interface Marker {
  kind: string
  startMs: number
  endMs: number
  origin: string
}

const markersCache = ref<Record<string, Marker[]>>({})

const newStartMs = reactive<Record<string, string>>({})
const newEndMs = reactive<Record<string, string>>({})

const { formatInput, parseToMs, handleInput, handleKeydown, handlePaste } = useTimeMask()

async function loadEpisodes() {
  loading.value = true
  try {
    const response = await api.series.episodes(libraryKey.value, seriesKey.value)
    if (response.ok) {
      const data = await response.json()
      episodes.value = data
      await Promise.all(data.map((ep: any) => loadMarkers(ep.rating_key)))
    } else if (response.status === 500 || response.status === 502) {
      toast.error('Plex não configurado. Configure nas Configurações.')
    }
  } catch (e) {
    console.error('Failed to load episodes:', e)
    toast.error('Plex não configurado. Configure nas Configurações.')
  } finally {
    loading.value = false
  }
}

async function loadMarkers(ratingKey: string) {
  try {
    const response = await api.markers.get(ratingKey)
    if (response.ok) {
      const data = await response.json()
      markersCache.value[ratingKey] = data
    }
  } catch (e) {
    console.error('Failed to load markers:', e)
  }
}

function getMarker(ratingKey: string, kind: 'intro' | 'credits') {
  return markersCache.value[ratingKey]?.find(m => m.kind === kind)
}

function formatMs(ms: number): string {
  const seconds = Math.floor(ms / 1000)
  const hours = Math.floor(seconds / 3600)
  const mins = Math.floor((seconds % 3600) / 60)
  const secs = seconds % 60
  const h = hours ? `${hours}:` : ''
  return `${h}${mins}:${secs.toString().padStart(2, '0')}`
}

function parseTimeInput(value: string): number {
  return parseToMs(value)
}

async function saveMarker(episode: any, kind: 'intro' | 'credits') {
  const ratingKey = episode.rating_key
  const key = `${ratingKey}-${kind}`
  saving.value[key] = true

  const startMs = parseTimeInput(newStartMs[key] ?? '')
  const endMs = parseTimeInput(newEndMs[key] ?? '')

  if (!startMs || !endMs || startMs >= endMs) {
    toast.error('Preencha início e fim válidos')
    saving.value[key] = false
    return
  }

  try {
    const existing = getMarker(ratingKey, kind)
    if (existing) {
      const response = await api.markers.update(ratingKey, kind, { StartMs: startMs, EndMs: endMs })
      if (response.ok) {
        toast.success(t('toast.markerUpdated'))
        await loadMarkers(ratingKey)
        newStartMs[key] = ''
        newEndMs[key] = ''
      } else {
        toast.error('Falha ao atualizar marcador')
      }
    } else {
      const response = await api.markers.create({ RatingKey: ratingKey, Kind: kind, StartMs: startMs, EndMs: endMs })
      if (response.ok) {
        toast.success(t('toast.markerCreated'))
        await loadMarkers(ratingKey)
        newStartMs[key] = ''
        newEndMs[key] = ''
      } else {
        toast.error('Falha ao criar marcador')
      }
    }
  } catch (e) {
    console.error('Failed to save marker:', e)
    toast.error('Erro ao salvar marcador')
  } finally {
    saving.value[key] = false
  }
}

async function deleteMarker(episode: any, kind: 'intro' | 'credits') {
  const ratingKey = episode.rating_key
  const key = `${ratingKey}-${kind}`
  saving.value[key] = true

  try {
    const response = await api.markers.delete(ratingKey, kind)
    if (response.ok) {
      toast.success(t('toast.markerDeleted'))
      await loadMarkers(ratingKey)
    } else {
      toast.error('Falha ao excluir marcador')
    }
  } catch (e) {
    console.error('Failed to delete marker:', e)
    toast.error('Erro ao excluir marcador')
  } finally {
    saving.value[key] = false
  }
}

async function reprocessSeries() {
  reprocessing.value = true
  try {
    const response = await api.markers.reprocessSeries(seriesKey.value)
    if (response.ok) {
      const data = await response.json()
      toast.success(`${data.processed} processados, ${data.skipped} pulados`)
      await loadEpisodes()
      await refreshSyncStatus()
    } else {
      toast.error('Falha ao reprocessar')
    }
  } catch (e) {
    console.error('Failed to reprocess:', e)
    toast.error('Erro ao reprocessar')
  } finally {
    reprocessing.value = false
  }
}

async function reprocessEpisode(ep: any) {
  reprocessingEpisode.value = ep.rating_key
  try {
    const response = await api.markers.reprocessEpisode(ep.rating_key)
    if (response.ok) {
      const data = await response.json()
      toast.success(`${data.processed} processados, ${data.skipped} pulados`)
      await loadEpisodes()
      await refreshSyncStatus()
    } else {
      toast.error('Falha ao reprocessar')
    }
  } catch (e) {
    console.error('Failed to reprocess:', e)
    toast.error('Erro ao reprocessar')
  } finally {
    reprocessingEpisode.value = null
  }
}

function goBack() {
  router.push({ name: 'library-series', params: { libraryKey: libraryKey.value }, query: { title: libraryTitle.value } })
}

onMounted(() => {
  loadEpisodes()
})

watch(() => seriesKey.value, () => {
  loadEpisodes()
}, { immediate: true })
</script>

<template>
  <div class="space-y-6">
    <!-- Breadcrumb -->
    <Breadcrumb
      :items="[
        { label: t('nav.libraries'), to: { name: 'libraries' } },
        { label: libraryTitle || '', to: { name: 'library-series', params: { libraryKey: libraryKey }, query: { title: libraryTitle } }, disabled: false },
        { label: seriesTitle, disabled: true }
      ]"
    />

    <!-- Header -->
    <div class="flex items-center justify-between flex-wrap gap-4">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ seriesTitle }}</h1>
        <p class="text-text-secondary">{{ episodes.length }} {{ t('dashboard.stats.episodes') }}</p>
      </div>
      <SyncButton
        :action="reprocessSeries"
        icon="RotateCw"
        :label="t('common.sync')"
        variant="secondary"
        size="md"
        :title="t('common.sync')"
        test-id="reprocess-series-btn"
        :disabled="reprocessing"
      />
    </div>

    <!-- Episodes List -->
    <div v-if="loading" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else-if="episodes.length === 0" class="card p-12 text-center">
      <Icon name="Film" :size="48" class="text-text-muted mx-auto mb-4" />
      <h3 class="text-lg font-medium text-text-primary mb-2">Nenhum episódio encontrado</h3>
    </div>

    <div v-else class="space-y-3">
      <Card
        v-for="ep in episodes"
        :key="ep.rating_key"
        class="p-4"
        data-testid="episode-row"
      >
        <div class="flex gap-4">
          <!-- Episode Image -->
          <div class="relative aspect-video w-24 sm:w-32 flex-shrink-0 rounded-lg overflow-hidden bg-[var(--color-bg-tertiary)]">
            <img
              v-if="ep.thumb"
              :src="ep.thumb"
              :alt="ep.title"
              class="w-full h-full object-cover"
              loading="lazy"
            />
            <div v-else class="w-full h-full flex items-center justify-center">
              <Icon name="Film" :size="24" class="text-text-muted" />
            </div>
          </div>

          <!-- Episode Info + Markers -->
          <div class="flex-1 min-w-0 space-y-3">
            <div class="flex items-center gap-4">
              <div class="min-w-0 flex-1">
                <h4 class="font-medium text-text-primary truncate">
                  S{{ ep.season?.toString().padStart(2, '0') }}E{{ ep.episode?.toString().padStart(2, '0') }} - {{ ep.title }}
                </h4>
                <p class="text-sm text-text-secondary">
                  {{ ep.duration_seconds ? (ep.duration_seconds / 60).toFixed(0) + ' min' : '' }}
                  {{ ep.watched ? ' • Assistido' : '' }}
                  {{ ep.watch_progress > 0 && ep.watch_progress < 100 ? ' • ' + ep.watch_progress + '%' : '' }}
                </p>
              </div>
              <SyncButton
                :action="() => reprocessEpisode(ep)"
                icon="RotateCw"
                label=""
                variant="ghost"
                size="md"
                :title="t('common.sync')"
                test-id="reprocess-episode-btn"
                :disabled="reprocessingEpisode === ep.rating_key"
              />
            </div>

            <!-- Markers stacked vertically -->
            <div class="space-y-1.5">
              <div
                v-for="kind in ['intro', 'credits']"
                :key="kind"
                class="flex items-center gap-2 p-2 rounded-lg bg-[var(--color-bg-tertiary)]"
              >
                <Icon
                  :name="kind === 'intro' ? 'SkipForward' : 'SkipBack'"
                  :size="18"
                  :class="kind === 'intro' ? 'text-info' : 'text-warning'"
                  class="flex-shrink-0 w-5"
                />
                <span class="text-xs font-medium capitalize w-14 flex-shrink-0">{{ kind }}</span>

                <div v-if="getMarker(ep.rating_key, kind)" class="flex-1 min-w-0">
                  <div class="flex items-center gap-1.5">
                    <label class="text-xs text-text-muted shrink-0">Início</label>
                    <input
                      type="text"
                      :value="formatMs(getMarker(ep.rating_key, kind)!.startMs)"
                      class="input marker-input text-center py-1 text-xs"
                      @blur="saveMarker(ep, kind)"
                      @input="handleInput"
                      @keydown="handleKeydown"
                      @paste="handlePaste"
                      :data-testid="`marker-start-${kind}`"
                    />
                    <label class="text-xs text-text-muted shrink-0">Fim</label>
                    <input
                      type="text"
                      :value="formatMs(getMarker(ep.rating_key, kind)!.endMs)"
                      class="input marker-input text-center py-1 text-xs"
                      @blur="saveMarker(ep, kind)"
                      @input="handleInput"
                      @keydown="handleKeydown"
                      @paste="handlePaste"
                      :data-testid="`marker-end-${kind}`"
                    />
                  </div>
                </div>

                <div v-else class="flex-1 min-w-0">
                  <div class="flex items-center gap-1.5">
                    <label class="text-xs text-text-muted shrink-0">Início</label>
                    <input
                      type="text"
                      placeholder="MM:SS"
                      class="input marker-input text-center py-1 text-xs"
                      v-model="newStartMs[ep.rating_key + '-' + kind]"
                      @input="handleInput"
                      @keydown="handleKeydown"
                      @paste="handlePaste"
                      :data-testid="`marker-start-new-${kind}`"
                    />
                    <label class="text-xs text-text-muted shrink-0">Fim</label>
                    <input
                      type="text"
                      placeholder="MM:SS"
                      class="input marker-input text-center py-1 text-xs"
                      v-model="newEndMs[ep.rating_key + '-' + kind]"
                      @input="handleInput"
                      @keydown="handleKeydown"
                      @paste="handlePaste"
                      :data-testid="`marker-end-new-${kind}`"
                    />
                  </div>
                </div>

                <div class="flex items-center gap-1.5 flex-shrink-0">
                  <button
                    v-if="getMarker(ep.rating_key, kind)"
                    class="btn btn-ghost btn-sm p-1 text-error hover:text-error"
                    @click="deleteMarker(ep, kind)"
                    :disabled="saving[ep.rating_key + '-' + kind]"
                    aria-label="Excluir marcador"
                    :data-testid="`marker-delete-${kind}`"
                  >
                    <Icon name="Trash2" :size="14" />
                  </button>
                  <button
                    v-else
                    class="btn btn-ghost btn-sm p-1 text-accent hover:text-accent"
                    @click="saveMarker(ep, kind)"
                    :disabled="saving[ep.rating_key + '-' + kind] || !newStartMs[ep.rating_key + '-' + kind] || !newEndMs[ep.rating_key + '-' + kind]"
                    aria-label="Salvar marcador"
                    :data-testid="`marker-save-${kind}`"
                  >
                    <span v-if="saving[ep.rating_key + '-' + kind]" class="loading-spinner" :style="{ width: '12px', height: '12px', borderWidth: '2px' }" />
                    <Icon v-else name="Check" :size="14" />
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </Card>
    </div>
  </div>
</template>