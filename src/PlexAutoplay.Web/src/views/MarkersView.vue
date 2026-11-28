<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useToast } from '@/composables/useToast'
import { useConfirm } from '@/composables/useConfirm'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import Modal from '@/components/Modal.vue'

const toast = useToast()
const confirm = useConfirm()
const { t } = useI18n()

const markers = ref<any[]>([])
const loading = ref(true)
const showModal = ref(false)
const editingMarker = ref<any | null>(null)
const form = ref({
  ratingKey: '',
  kind: 'intro',
  startMs: 0,
  endMs: 0,
})

const kindOptions = [
  { value: 'intro', label: 'markers.intro' },
  { value: 'credits', label: 'markers.credits' },
] as const

async function loadMarkers() {
  loading.value = true
  try {
    const response = await api.markers.list()
    if (response.ok) {
      markers.value = await response.json()
    }
  } catch (e) {
    console.error('Failed to load markers:', e)
  } finally {
    loading.value = false
  }
}

function openCreateModal() {
  editingMarker.value = null
  form.value = { ratingKey: '', kind: 'intro', startMs: 0, endMs: 0 }
  showModal.value = true
}

function openEditModal(marker: any) {
  editingMarker.value = marker
  form.value = {
    ratingKey: marker.ratingKey,
    kind: marker.kind,
    startMs: marker.startMs,
    endMs: marker.endMs,
  }
  showModal.value = true
}

async function saveMarker() {
  if (!form.value.ratingKey || form.value.startMs >= form.value.endMs) {
    toast.error('Invalid marker data')
    return
  }

  try {
    if (editingMarker.value) {
      const response = await api.markers.update(
        form.value.ratingKey,
        form.value.kind,
        { startMs: form.value.startMs, endMs: form.value.endMs }
      )
      if (response.ok) {
        toast.success(t('toast.markerUpdated'))
      } else {
        toast.error(t('toast.markerUpdated').replace('Updated', 'Update failed'))
      }
    } else {
      const response = await api.markers.create({
        ratingKey: form.value.ratingKey,
        kind: form.value.kind,
        startMs: form.value.startMs,
        endMs: form.value.endMs,
      })
      if (response.ok) {
        toast.success(t('toast.markerCreated'))
      } else {
        toast.error(t('toast.markerCreated').replace('Created', 'Create failed'))
      }
    }
    showModal.value = false
    await loadMarkers()
  } catch (e) {
    console.error('Failed to save marker:', e)
    toast.error('Failed to save marker')
  }
}

async function deleteMarker(marker: any) {
  const confirmed = await confirm.confirm({
    title: t('markers.confirmDelete'),
    message: `${marker.kind === 'intro' ? 'Intro' : 'Credits'} for ${marker.ratingKey}`,
    variant: 'danger',
  })

  if (!confirmed) return

  try {
    const response = await api.markers.delete(marker.ratingKey, marker.kind)
    if (response.ok) {
      toast.success(t('toast.markerDeleted'))
      await loadMarkers()
    } else {
      toast.error('Failed to delete marker')
    }
  } catch (e) {
    console.error('Failed to delete marker:', e)
    toast.error('Failed to delete marker')
  }
}

function formatMs(ms: number) {
  const minutes = Math.floor(ms / 60000)
  const seconds = Math.floor((ms % 60000) / 1000)
  return `${minutes}:${seconds.toString().padStart(2, '0')}`
}

onMounted(() => {
  loadMarkers()
})
</script>

<template>
  <div class="space-y-6">
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('markers.title') }}</h1>
        <p class="text-text-secondary">{{ markers.length }} {{ t('common.itemsPerPage') }}</p>
      </div>
      <button class="btn btn-primary" @click="openCreateModal">
        <Icon name="Plus" :size="18" />
        <span>{{ t('markers.create') }}</span>
      </button>
    </div>

    <div v-if="loading" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else-if="markers.length === 0" class="card p-12 text-center">
      <Icon :name="'Tag'" :size="48" class="text-text-muted mx-auto mb-4" />
      <h2 class="text-xl font-semibold text-text-primary mb-2">{{ t('markers.noMarkers') }}</h2>
      <p class="text-text-secondary">Click "Create Marker" to add your first marker</p>
    </div>

    <div v-else>
      <Card class="p-0 overflow-hidden">
        <div class="overflow-x-auto">
          <table class="table">
            <thead>
              <tr>
                <th>{{ t('markers.type') }}</th>
                <th>{{ t('markers.episode') }}</th>
                <th>{{ t('markers.startTime') }}</th>
                <th>{{ t('markers.endTime') }}</th>
                <th>{{ t('markers.label') }}</th>
                <th>{{ t('markers.origin') }}</th>
                <th class="w-24">{{ t('common.actions') }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="marker in markers" :key="marker.ratingKey + marker.kind">
                <td>
                  <span
                    :class="['badge', marker.kind === 'intro' ? 'badge-info' : 'badge-warning']"
                  >
                    <Icon :name="marker.kind === 'intro' ? 'SkipForward' : 'SkipBack'" :size="12" class="mr-1" />
                    {{ marker.kind === 'intro' ? t('markers.intro') : t('markers.credits') }}
                  </span>
                </td>
                <td class="font-mono text-sm">{{ marker.ratingKey }}</td>
                <td>{{ formatMs(marker.startMs) }}</td>
                <td>{{ formatMs(marker.endMs) }}</td>
                <td>
                  <span class="badge badge-neutral">{{ marker.origin || 'manual' }}</span>
                </td>
                <td class="font-medium" :class="marker.kind === 'intro' ? 'text-info' : 'text-warning'">
                  {{ marker.kind === 'intro' ? t('markers.intro') : t('markers.credits') }}
                </td>
                <td>
                  <div class="flex items-center gap-1">
                    <button class="btn btn-ghost p-1.5" @click="openEditModal(marker)" aria-label="Edit">
                      <Icon name="Edit" :size="16" />
                    </button>
                    <button class="btn btn-ghost p-1.5 text-danger" @click="deleteMarker(marker)" aria-label="Delete">
                      <Icon name="Trash2" :size="16" />
                    </button>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </Card>
    </div>

    <!-- Create/Edit Modal -->
    <Modal v-model="showModal" :title="editingMarker ? t('markers.edit') : t('markers.create')">
      <div class="space-y-4">
        <div>
          <label class="block text-sm font-medium text-text-secondary mb-1.5">
            {{ t('markers.episode') }} (RatingKey)
          </label>
          <input
            v-model="form.ratingKey"
            type="text"
            class="input"
            :disabled="editingMarker"
            placeholder="e.g., 12345"
          />
        </div>

        <div>
          <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('markers.type') }}</label>
          <select v-model="form.kind" class="input select-chevron-custom" :disabled="editingMarker">
            <option v-for="opt in kindOptions" :key="opt.value" :value="opt.value">{{ t(opt.label) }}</option>
          </select>
        </div>

        <div class="grid gap-4 sm:grid-cols-2">
          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('markers.startTime') }}</label>
            <input v-model.number="form.startMs" type="number" class="input" min="0" step="1000" />
          </div>
          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('markers.endTime') }}</label>
            <input v-model.number="form.endMs" type="number" class="input" min="0" step="1000" />
          </div>
        </div>
      </div>

      <template #footer>
        <button class="btn btn-secondary" @click="showModal = false">{{ t('common.cancel') }}</button>
        <button class="btn btn-primary" @click="saveMarker">{{ t('common.save') }}</button>
      </template>
    </Modal>
  </div>
</template>