<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import SeriesModal from '@/components/SeriesModal.vue'

const toast = useToast()
const { t } = useI18n()

const libraries = ref<any[]>([])
const loading = ref(true)
const scanning = ref<Record<string, boolean>>({})
const selectedLibrary = ref<any>(null)
const modalOpen = ref(false)

async function loadLibraries() {
  loading.value = true
  try {
    const response = await api.plex.libraries()
    if (response.ok) {
      libraries.value = await response.json()
    }
  } catch (e) {
    console.error('Failed to load libraries:', e)
  } finally {
    loading.value = false
  }
}

async function scanLibrary(libraryKey: string) {
  scanning.value[libraryKey] = true
  try {
    const response = await api.plex.scanLibrary(libraryKey)
    if (response.ok) {
      toast.success(t('toast.scanStarted'))
    } else {
      toast.error(t('toast.scanFailed'))
    }
  } catch {
    toast.error(t('toast.scanFailed'))
  } finally {
    scanning.value[libraryKey] = false
  }
}

function openLibrary(lib: any) {
  selectedLibrary.value = lib
  modalOpen.value = true
}

function formatDate(dateString: string | null) {
  if (!dateString) return t('libraries.neverScanned')
  return new Date(dateString).toLocaleString()
}

onMounted(() => {
  loadLibraries()
})
</script>

<template>
  <div class="space-y-6">
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('libraries.title') }}</h1>
        <p class="text-text-secondary">{{ t('libraries.connectPlex') }}</p>
      </div>
    </div>

    <div v-if="loading" class="flex justify-center py-12">
      <span class="loading-spinner" :style="{ width: '32px', height: '32px', borderWidth: '3px' }" />
    </div>

    <div v-else-if="libraries.length === 0" class="card p-12 text-center">
      <Icon :name="'Database'" :size="48" class="text-text-muted mx-auto mb-4" />
      <h2 class="text-xl font-semibold text-text-primary mb-2">{{ t('libraries.noLibraries') }}</h2>
      <p class="text-text-secondary">{{ t('libraries.connectPlex') }}</p>
    </div>

    <div v-else class="space-y-4">
      <Card
        v-for="lib in libraries"
        :key="lib.key"
        class="p-4 flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4"
        hover
        @click="openLibrary(lib)"
      >
        <div class="flex items-center gap-4 flex-1 min-w-0 cursor-pointer">
          <div class="w-12 h-12 rounded-lg bg-accent/10 flex items-center justify-center flex-shrink-0">
            <Icon name="Tv" :size="24" class="text-accent" />
          </div>
          <div class="min-w-0">
            <h3 class="font-medium text-text-primary truncate">{{ lib.title }}</h3>
            <p class="text-sm text-text-secondary">
              {{ lib.seriesCount !== undefined ? `${lib.seriesCount} ${$t('libraries.seriesCount')}` : lib.key }}
            </p>
          </div>
        </div>

        <div class="flex items-center gap-3 flex-wrap">
          <span class="badge badge-neutral">{{ t('libraries.lastScan') }}: {{ formatDate(lib.lastScan) }}</span>
          <button
            class="btn btn-secondary"
            @click.stop="scanLibrary(lib.key)"
            :disabled="scanning[lib.key]"
          >
            <span v-if="scanning[lib.key]" class="flex items-center gap-2">
              <span class="loading-spinner" :style="{ width: '16px', height: '16px', borderWidth: '2px' }" />
              {{ t('libraries.scanning') }}
            </span>
            <span v-else class="flex items-center gap-2">
              <Icon name="RefreshCw" :size="16" />
              <span>{{ t('libraries.scan') }}</span>
            </span>
          </button>
        </div>
      </Card>
    </div>

    <SeriesModal
      :library="selectedLibrary"
      :open="modalOpen"
      @close="modalOpen = false"
    />
  </div>
</template>