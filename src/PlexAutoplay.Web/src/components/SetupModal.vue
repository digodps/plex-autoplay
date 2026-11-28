<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import Icon from '@/components/Icon.vue'
import Modal from '@/components/Modal.vue'
import FileBrowserModal from '@/components/FileBrowserModal.vue'
import PasswordInput from '@/components/PasswordInput.vue'

const router = useRouter()
const authStore = useAuthStore()
const toast = useToast()
const { t } = useI18n()

const modelValue = defineModel<boolean>({ default: false })

const showFileBrowser = ref(false)

const form = ref({
  newPassword: '',
  confirmPassword: '',
  plexUrl: '',
  plexToken: '',
  mediaRoots: [] as string[],
})

const loading = ref(false)
const testingConnection = ref(false)
const connectionError = ref('')
const connectionSuccess = ref(false)
const mediaRootInput = ref('')

function addMediaRoot() {
  if (mediaRootInput.value.trim() && !form.value.mediaRoots.includes(mediaRootInput.value.trim())) {
    form.value.mediaRoots.push(mediaRootInput.value.trim())
    mediaRootInput.value = ''
  }
}

function removeMediaRoot(index: number) {
  form.value.mediaRoots.splice(index, 1)
}

async function testConnection() {
  if (!form.value.plexUrl.trim() || !form.value.plexToken.trim()) {
    connectionError.value = t('settings.connectionFailed')
    return
  }

  testingConnection.value = true
  connectionError.value = ''
  connectionSuccess.value = false

  try {
    const response = await api.plex.identity(form.value.plexUrl, form.value.plexToken)
    if (response.ok) {
      const data = await response.json()
      if (data.success) {
        connectionSuccess.value = true
        toast.success(t('settings.connectionSuccess'))
      } else {
        connectionError.value = data.message || t('settings.connectionFailed')
      }
    } else {
      connectionError.value = t('settings.connectionFailed')
    }
  } catch {
    connectionError.value = t('settings.connectionFailed')
  } finally {
    testingConnection.value = false
  }
}

async function handleSubmit() {
  if (form.value.newPassword !== form.value.confirmPassword) {
    toast.error(t('auth.passwordMismatch'))
    return
  }

  if (form.value.newPassword.length < 8) {
    toast.error(t('auth.passwordTooShort', { min: 8 }))
    return
  }

  loading.value = true

  const success = await authStore.setup({
    newPassword: form.value.newPassword,
    plexUrl: form.value.plexUrl,
    plexToken: form.value.plexToken,
    mediaRoots: form.value.mediaRoots,
  })

  if (success) {
    toast.success(t('auth.setupSuccess'))
    close()
    await router.push('/')
  }

  loading.value = false
}

function close() {
  modelValue.value = false
}

function onFolderSelect(path: string) {
  if (!form.value.mediaRoots.includes(path)) {
    form.value.mediaRoots.push(path)
  }
  showFileBrowser.value = false
}

watch(modelValue, (val) => {
  if (val) {
    // Reset form when opening
    form.value = {
      newPassword: '',
      confirmPassword: '',
      plexUrl: '',
      plexToken: '',
      mediaRoots: [],
    }
    mediaRootInput.value = ''
    connectionError.value = ''
    connectionSuccess.value = false
    testingConnection.value = false
  }
})
</script>

<template>
  <Modal
    v-model="modelValue"
    :title="t('auth.setupTitle')"
    size="lg"
    :closeOnOverlayClick="false"
    :showCloseButton="false"
  >
    <template #default>
      <div class="space-y-6">
        <div class="text-center mb-4">
          <div class="p-3 rounded-lg bg-text-primary/10 text-text-primary mx-auto mb-4 w-fit">
            <Icon name="PlayCircle" :size="48" />
          </div>
          <h1 class="text-2xl font-bold text-text-primary">{{ t('app.name') }}</h1>
          <p class="text-text-secondary mt-1">{{ t('auth.setupDescription') }}</p>
        </div>

        <!-- Admin Account -->
        <div class="space-y-4 border-b border-border-faint pb-6">
          <h3 class="text-lg font-medium text-text-primary">{{ t('auth.newPassword') }}</h3>
          <div class="grid gap-4 sm:grid-cols-2">
            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">
                {{ t('auth.newPassword') }}
              </label>
              <PasswordInput
                v-model="form.newPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('auth.passwordPlaceholder')"
              />
            </div>
            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">
                {{ t('auth.confirmPassword') }}
              </label>
              <PasswordInput
                v-model="form.confirmPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('auth.confirmPassword')"
              />
            </div>
          </div>
        </div>

        <!-- Plex Connection -->
        <div class="space-y-4 border-b border-border-faint pb-6">
          <h3 class="text-lg font-medium text-text-primary flex items-center gap-2">
            <Icon name="Server" :size="20" />
            {{ t('settings.plex') }}
          </h3>

          <div class="space-y-3">
            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">
                {{ t('settings.plexUrl') }}
              </label>
              <input
                type="url"
                v-model="form.plexUrl"
                class="input"
                :placeholder="'http://localhost:32400'"
              />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">
                {{ t('settings.plexToken') }}
              </label>
              <PasswordInput
                v-model="form.plexToken"
                class="input"
                :placeholder="t('settings.plexToken')"
              />
            </div>

            <div class="flex gap-2">
              <button
                type="button"
                class="btn btn-secondary flex-1"
                @click="testConnection"
                :disabled="testingConnection || !form.plexUrl || !form.plexToken"
              >
                <span v-if="testingConnection" class="flex items-center justify-center gap-2">
                  <span class="loading-spinner" />
                  {{ t('common.loading') }}
                </span>
                <span v-else>{{ t('settings.testConnection') }}</span>
              </button>
            </div>

            <div v-if="connectionSuccess" class="p-3 bg-success-soft border border-success-line rounded-lg text-success text-sm flex items-center gap-2">
              <Icon name="CheckCircle" :size="18" />
              {{ t('settings.connectionSuccess') }}
            </div>

            <div v-if="connectionError" class="p-3 bg-danger-soft border border-danger-line rounded-lg text-danger text-sm">
              {{ connectionError }}
            </div>
          </div>
        </div>

        <!-- Media Roots -->
        <div class="space-y-4">
          <h3 class="text-lg font-medium text-text-primary flex items-center gap-2">
            <Icon name="FolderOpen" :size="20" />
            {{ t('settings.mediaRoots') }}
          </h3>

          <div class="space-y-2">
            <div class="flex gap-2">
              <input
                type="text"
                v-model="mediaRootInput"
                class="input flex-1"
                :placeholder="t('settings.addMediaRoot')"
                @keypress.enter="addMediaRoot"
              />
              <button
                type="button"
                class="btn btn-secondary"
                @click="showFileBrowser = true"
                :title="t('settings.browseFolders')"
                aria-label="Browse folders"
              >
                <Icon name="FolderSearch" :size="18" />
              </button>
              <button type="button" class="btn btn-secondary" @click="addMediaRoot">
                {{ t('common.add') }}
              </button>
            </div>

            <div v-for="(root, index) in form.mediaRoots" :key="index" class="flex items-center gap-2 p-2 bg-bg-secondary rounded-lg">
              <Icon name="Folder" :size="18" class="text-text-muted" />
              <span class="flex-1 text-sm text-text-primary truncate">{{ root }}</span>
              <button type="button" class="btn btn-ghost p-1.5 text-danger hover:text-danger" @click="removeMediaRoot(index)" aria-label="Remove">
                <Icon name="X" :size="16" />
              </button>
            </div>

            <p v-if="form.mediaRoots.length === 0" class="text-sm text-text-muted">{{ t('settings.addMediaRoot') }}</p>
          </div>
        </div>

        <button
          type="button"
          class="btn btn-primary w-full py-2.5 text-lg"
          @click="handleSubmit"
          :disabled="loading"
        >
          <span v-if="loading" class="flex items-center justify-center gap-2">
            <span class="loading-spinner" />
            {{ t('common.loading') }}
          </span>
          <span v-else>{{ t('auth.submit') }}</span>
        </button>
      </div>
    </template>
  </Modal>

  <!-- File Browser Modal -->
  <FileBrowserModal
    v-model="showFileBrowser"
    :initial-path="mediaRootInput || '/'"
    @select="onFolderSelect"
  />
</template>