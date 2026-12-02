<script setup lang="ts">
import { ref, onMounted, watch, computed, reactive } from 'vue'
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { api } from '@/composables/useApi'
import { useToast } from '@/composables/useToast'
import { useTimeMask } from '@/composables/useTimeMask'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import Breadcrumb from '@/components/Breadcrumb.vue'

const router = useRouter()
const toast = useToast()
const { t } = useI18n()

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

interface Marker {
  kind: string
  startMs: number
  endMs: number
  origin: string
}

const markersCache = ref<Record<string, Marker[]>>({})

const newStartMs = reactive<Record<string, string>>({})
const newEndMs = reactive<Record<string, string>>({})

const editingEpisode = ref<string | null>(null)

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
  <div class="space-y-4 px-3 sm:px-6 pb-8">
    <!-- Breadcrumb -->
    <Breadcrumb
      :items="[
        { label: t('nav.libraries'), to: { name: 'libraries' } },
        { label: libraryTitle || '', to: { name: 'library-series', params: { libraryKey: libraryKey }, query: { title: libraryTitle } }, disabled: false },
        { label: seriesTitle, disabled: true }
      ]"
      class="mb-2"
    />

    <!-- Header -->
    <div class="flex items-center justify-between flex-wrap gap-3">
      <div class="min-w-0">
        <h1 class="text-xl sm:text-2xl font-bold text-text-primary truncate">{{ seriesTitle }}</h1>
        <p class="text-sm text-text-secondary">{{ t('series.markersDescription') }}</p>
      </div>
    </div>

    <!-- Episodes List -->
    <div v-if="loading" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else-if="episodes.length === 0" class="card p-8 text-center">
      <Icon name="Film" :size="40" class="text-text-muted mx-auto mb-3" />
      <h3 class="text-base font-medium text-text-primary">{{ t('series.noEpisodes') }}</h3>
    </div>

    <div v-else class="episode-grid">
      <div
        v-for="ep in episodes"
        :key="ep.rating_key"
        class="episode-card"
        :class="{ 'episode-card-active': editingEpisode === ep.rating_key }"
        data-testid="episode-row"
      >
        <!-- Episode image background -->
        <div
          class="episode-card-image"
          :style="ep.thumb ? { backgroundImage: `url(${ep.thumb})` } : {}"
        >
          <div v-if="!ep.thumb" class="episode-card-image-placeholder">
            <Icon name="Film" :size="32" class="text-text-muted" />
          </div>
        </div>

        <!-- Gray overlay -->
        <div class="episode-card-overlay" />

        <!-- Card content -->
        <div class="episode-card-content">
          <!-- Episode info header -->
          <div class="episode-card-header">
            <div class="episode-card-meta">
              <h4 class="episode-card-title">{{ ep.title }}</h4>
              <p class="episode-card-subtitle">
                S{{ ep.season?.toString().padStart(2, '0') }}E{{ ep.episode?.toString().padStart(2, '0') }}
                <span v-if="ep.duration_seconds">{{ `· ${(ep.duration_seconds / 60).toFixed(0)} min` }}</span>
                <span v-if="ep.watched"> · Assistido</span>
              </p>
            </div>
          </div>

          <!-- Marker controls -->
          <div class="episode-card-markers">
            <div
              v-for="kind in ['intro', 'credits']"
              :key="kind"
              class="episode-marker"
            >
              <div class="episode-marker-header">
                <Icon
                  :name="kind === 'intro' ? 'SkipForward' : 'SkipBack'"
                  :size="14"
                  :class="kind === 'intro' ? 'text-info' : 'text-warning'"
                />
                <span class="episode-marker-label">{{ t(`series.marker.${kind}`) }}</span>
                <span class="episode-marker-status">
                  {{ getMarker(ep.rating_key, kind) ? t('series.marker.existing') : t('series.marker.new') }}
                </span>
              </div>

              <div class="episode-marker-inputs">
                <input
                  type="text"
                  :placeholder="t('series.marker.startPlaceholder')"
                  class="episode-marker-input"
                  v-if="getMarker(ep.rating_key, kind)"
                  :value="formatMs(getMarker(ep.rating_key, kind)!.startMs)"
                  @blur="saveMarker(ep, kind)"
                  @input="handleInput"
                  @keydown="handleKeydown"
                  @paste="handlePaste"
                  :aria-label="t('series.marker.startLabel')"
                  :data-testid="`marker-start-${kind}`"
                />
                <input
                  v-else
                  type="text"
                  :placeholder="t('series.marker.startPlaceholder')"
                  class="episode-marker-input"
                  v-model="newStartMs[ep.rating_key + '-' + kind]"
                  @input="handleInput"
                  @keydown="handleKeydown"
                  @paste="handlePaste"
                  :aria-label="t('series.marker.startLabel')"
                  :data-testid="`marker-start-new-${kind}`"
                />

                <span class="episode-marker-arrow">→</span>

                <input
                  type="text"
                  :placeholder="t('series.marker.endPlaceholder')"
                  class="episode-marker-input"
                  v-if="getMarker(ep.rating_key, kind)"
                  :value="formatMs(getMarker(ep.rating_key, kind)!.endMs)"
                  @blur="saveMarker(ep, kind)"
                  @input="handleInput"
                  @keydown="handleKeydown"
                  @paste="handlePaste"
                  :aria-label="t('series.marker.endLabel')"
                  :data-testid="`marker-end-${kind}`"
                />
                <input
                  v-else
                  type="text"
                  :placeholder="t('series.marker.endPlaceholder')"
                  class="episode-marker-input"
                  v-model="newEndMs[ep.rating_key + '-' + kind]"
                  @input="handleInput"
                  @keydown="handleKeydown"
                  @paste="handlePaste"
                  :aria-label="t('series.marker.endLabel')"
                  :data-testid="`marker-end-new-${kind}`"
                />
              </div>

              <div class="episode-marker-actions">
                <button
                  v-if="getMarker(ep.rating_key, kind)"
                  class="episode-marker-btn episode-marker-btn-delete"
                  @click="deleteMarker(ep, kind)"
                  :disabled="saving[ep.rating_key + '-' + kind]"
                  :aria-label="t('series.marker.delete')"
                  :data-testid="`marker-delete-${kind}`"
                >
                  <Icon name="Trash2" :size="12" />
                </button>
                <button
                  v-else
                  class="episode-marker-btn episode-marker-btn-save"
                  @click="saveMarker(ep, kind)"
                  :disabled="saving[ep.rating_key + '-' + kind] || !newStartMs[ep.rating_key + '-' + kind] || !newEndMs[ep.rating_key + '-' + kind]"
                  :aria-label="t('series.marker.save')"
                  :data-testid="`marker-save-${kind}`"
                >
                  <span v-if="saving[ep.rating_key + '-' + kind]" class="loading-spinner" :style="{ width: '10px', height: '10px', borderWidth: '2px' }" />
                  <Icon v-else name="Check" :size="12" />
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<style scoped>
/* Card container */
.episode-card {
  position: relative;
  border-radius: var(--radius-card);
  overflow: hidden;
  background: var(--color-bg-tertiary);
  transition: all 0.2s ease;
  border: 1px solid var(--color-border);
}

.episode-card:hover {
  border-color: var(--border-normal);
}

.episode-card-active {
  border-color: var(--info);
  box-shadow: 0 0 0 1px var(--info);
}

/* Background image */
.episode-card-image {
  position: absolute;
  inset: 0;
  background-size: cover;
  background-position: center;
  background-repeat: no-repeat;
}

.episode-card-image-placeholder {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  background: var(--color-bg-tertiary);
}

/* Gray overlay */
.episode-card-overlay {
  position: absolute;
  inset: 0;
  background: linear-gradient(
    135deg,
    rgba(45, 45, 45, 0.88) 0%,
    rgba(35, 35, 35, 0.85) 50%,
    rgba(50, 50, 50, 0.80) 100%
  );
}

/* Content layer */
.episode-card-content {
  position: relative;
  z-index: 1;
  padding: 0.75rem;
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

/* Header */
.episode-card-header {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
}

.episode-card-meta {
  flex: 1;
  min-width: 0;
}

.episode-card-title {
  font-size: 0.9rem;
  font-weight: 600;
  color: var(--color-text-primary);
  margin: 0;
  line-height: 1.3;
}

.episode-card-subtitle {
  font-size: 0.7rem;
  color: var(--color-text-secondary);
  margin-top: 0.125rem;
}

/* Episode grid */
.episode-grid {
  display: grid;
  grid-template-columns: 1fr;
  gap: 0.625rem;
}

@media (min-width: 640px) {
  .episode-grid {
    grid-template-columns: repeat(2, 1fr);
  }
}

@media (min-width: 1024px) {
  .episode-grid {
    grid-template-columns: repeat(3, 1fr);
  }
}

/* Markers section */
.episode-card-markers {
  display: flex;
  flex-direction: column;
  gap: 0.375rem;
}

.episode-marker {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.episode-marker-header {
  display: flex;
  align-items: center;
  gap: 0.375rem;
  min-width: 0;
}

.episode-marker-label {
  font-size: 0.625rem;
  font-weight: 500;
  color: var(--color-text-secondary);
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.episode-marker-status {
  font-size: 0.5625rem;
  padding: 0.0625rem 0.25rem;
  border-radius: 3px;
  background: rgba(255, 255, 255, 0.08);
  color: var(--color-text-muted);
}

/* Inputs */
.episode-marker-inputs {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
}

.episode-marker-input {
  width: 100%;
  padding: 0.3rem 0.35rem;
  border-radius: 6px;
  border: 1px solid var(--border-faint);
  background: rgba(0, 0, 0, 0.35);
  color: var(--color-text-primary);
  font-size: 0.8125rem;
  text-align: center;
  font-weight: 500;
  font-variant-numeric: tabular-nums;
  transition: all 0.15s ease;
  outline: none;
  backdrop-filter: blur(4px);
  box-sizing: border-box;
}

.episode-marker-input:focus {
  border-color: var(--info);
  background: rgba(0, 0, 0, 0.45);
  box-shadow: 0 0 0 2px var(--info-soft);
}

.episode-marker-input::placeholder {
  color: var(--color-text-muted);
}

.episode-marker-arrow {
  font-size: 0.625rem;
  color: var(--color-text-muted);
  font-weight: 300;
  user-select: none;
  align-self: center;
}

/* Action buttons */
.episode-marker-actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  padding-top: 0;
}

.episode-marker-btn {
  display: flex;
  align-items: center;
  justify-content: center;
  width: 24px;
  height: 24px;
  border-radius: 5px;
  border: none;
  cursor: pointer;
  transition: all 0.15s ease;
  backdrop-filter: blur(4px);
}

.episode-marker-btn:disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.episode-marker-btn-save {
  background: var(--info-soft);
  color: var(--info-text);
}

.episode-marker-btn-save:not(:disabled):hover {
  background: rgba(59, 130, 246, 0.3);
  color: var(--info);
}

.episode-marker-btn-delete {
  background: var(--danger-soft);
  color: var(--danger-text);
}

.episode-marker-btn-delete:not(:disabled):hover {
  background: rgba(239, 68, 68, 0.25);
  color: var(--danger);
}

/* Responsive */
@media (max-width: 640px) {
  .episode-card-content {
    padding: 1rem;
    gap: 0.75rem;
  }
}
</style>
