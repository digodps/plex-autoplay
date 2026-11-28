<script setup lang="ts">
import { ref, watch, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { api } from '@/composables/useApi'
import Icon from '@/components/Icon.vue'
import Modal from '@/components/Modal.vue'

const { t } = useI18n()

interface DirectoryEntry {
  name: string
  path: string
}

interface BrowserResponse {
  path: string
  parent: string | null
  entries: DirectoryEntry[]
}

const modelValue = defineModel<boolean>({ default: false })
const props = withDefaults(defineProps<{
  initialPath?: string
}>(), {
  initialPath: '/',
})

const emit = defineEmits<{
  select: [path: string]
}>()

const currentPath = ref<string>(props.initialPath)
const entries = ref<DirectoryEntry[]>([])
const parentPath = ref<string | null>(null)
const loading = ref(false)
const error = ref<string | null>(null)

async function loadDirectory(path: string) {
  loading.value = true
  error.value = null

  try {
    const response = await api.filesystem.directories(path)
    if (response.ok) {
      const data: BrowserResponse = await response.json()
      currentPath.value = data.path
      parentPath.value = data.parent
      entries.value = data.entries
    } else {
      error.value = t('settings.browseError')
    }
  } catch {
    error.value = t('settings.browseError')
  } finally {
    loading.value = false
  }
}

function navigateTo(path: string) {
  loadDirectory(path)
}

function selectCurrentPath() {
  emit('select', currentPath.value)
  close()
}

function goToParent() {
  if (parentPath.value) {
    navigateTo(parentPath.value)
  }
}

function close() {
  modelValue.value = false
}

watch(modelValue, (val) => {
  if (val) {
    loadDirectory(props.initialPath)
  }
})

onMounted(() => {
  if (modelValue.value) {
    loadDirectory(props.initialPath)
  }
})
</script>

<template>
  <Modal
    v-model="modelValue"
    :title="t('settings.browseFolders')"
    size="lg"
    :closeOnOverlayClick="false"
  >
    <template #default>
      <div class="space-y-4">
        <!-- Current path display -->
        <div class="flex items-center gap-2 p-3 bg-bg-secondary rounded-lg">
          <Icon name="Folder" :size="20" class="text-text-muted" />
          <span class="flex-1 text-sm text-text-primary truncate font-mono">{{ currentPath }}</span>
          <button
            type="button"
            class="btn btn-ghost p-1.5"
            @click="goToParent"
            :disabled="!parentPath"
            aria-label="Parent directory"
          >
            <Icon name="ArrowUp" :size="18" />
          </button>
        </div>

        <!-- Error message -->
        <div v-if="error" class="p-3 bg-danger-soft border border-danger-line rounded-lg text-danger text-sm">
          {{ error }}
        </div>

        <!-- Directory list -->
        <div class="file-browser-list max-h-96 overflow-y-auto border border-border-faint rounded-lg">
          <div
            v-for="entry in entries"
            :key="entry.path"
            class="file-browser-item flex items-center gap-3 px-3 py-2 hover:bg-bg-secondary cursor-pointer border-b border-border-faint last:border-0"
            @click="navigateTo(entry.path)"
          >
            <Icon name="Folder" :size="20" class="text-accent flex-shrink-0" />
            <span class="flex-1 text-text-primary truncate">{{ entry.name }}</span>
          </div>

          <div v-if="entries.length === 0 && !loading" class="p-6 text-center text-text-muted">
            {{ t('settings.noFolders') }}
          </div>

          <div v-if="loading" class="p-6 text-center">
            <span class="loading-spinner" />
          </div>
        </div>

        <!-- Hidden files info -->
        <p class="text-xs text-text-muted text-center">
          {{ t('settings.hiddenFoldersNote') }}
        </p>
      </div>
    </template>

    <template #footer>
      <button class="btn btn-secondary" @click="close">
        {{ t('common.cancel') }}
      </button>
      <button
        class="btn btn-primary"
        @click="selectCurrentPath"
        :disabled="loading"
      >
        {{ t('common.select') }}
      </button>
    </template>
  </Modal>
</template>

<style scoped>
.file-browser-list {
  max-height: 384px;
}

.file-browser-item:hover {
  background-color: var(--color-bg-secondary);
}
</style>