<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useThemeStore } from '@/stores/theme'
import { useLocaleStore } from '@/stores/locale'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import Card from '@/components/Card.vue'
import PasswordInput from '@/components/PasswordInput.vue'
import FileBrowserModal from '@/components/FileBrowserModal.vue'

const authStore = useAuthStore()
const themeStore = useThemeStore()
const localeStore = useLocaleStore()
const toast = useToast()
const { t } = useI18n()

const route = useRoute()
const router = useRouter()

const TAB_STORAGE_KEY = 'settings-active-tab'
const VALID_TABS = ['plex', 'theme', 'security'] as const

function getInitialTab(): string {
  const queryTab = route.query.tab as string
  if (queryTab && VALID_TABS.includes(queryTab as typeof VALID_TABS[number])) {
    return queryTab
  }
  const stored = localStorage.getItem(TAB_STORAGE_KEY)
  if (stored && VALID_TABS.includes(stored as typeof VALID_TABS[number])) {
    return stored
  }
  return 'plex'
}

const activeTab = ref<string>(getInitialTab())
const loading = ref(false)
const saving = ref(false)

const settings = ref({
  plexUrl: '',
  plexToken: '',
  mediaRoots: [] as string[],
  syncIntervalMinutes: 60,
  autoPlay: true,
  websocketEnabled: false,
})

const mediaRootInput = ref('')
const connectionTesting = ref(false)
const connectionSuccess = ref(false)
const connectionError = ref('')

// Password change form
const showFileBrowser = ref(false)
const passwordForm = ref({
  currentPassword: '',
  newPassword: '',
  confirmPassword: '',
})
const changingPassword = ref(false)

const tabs = [
  { id: 'plex', label: 'settings.plex', icon: 'Server' },
  { id: 'theme', label: 'settings.theme', icon: 'Palette' },
  { id: 'security', label: 'settings.security', icon: 'Shield' },
] as const

async function loadSettings() {
  loading.value = true
  try {
    const response = await api.settings.get()
    if (response.ok) {
      const data = await response.json()
      settings.value = {
        plexUrl: data.plex_url || '',
        plexToken: '',
        mediaRoots: data.media_roots || [],
        syncIntervalMinutes: data.sync_interval_minutes || 60,
        autoPlay: true,
        websocketEnabled: data.websocket_enabled ?? false,
      }
    }
  } catch (e) {
    console.error('Failed to load settings:', e)
  } finally {
    loading.value = false
  }
}

async function testPlexConnection() {
  if (!settings.value.plexUrl || !settings.value.plexToken) {
    connectionError.value = t('settings.connectionFailed')
    return
  }

  connectionTesting.value = true
  connectionError.value = ''
  connectionSuccess.value = false

  try {
    const response = await api.plex.identity(settings.value.plexUrl, settings.value.plexToken)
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
    connectionTesting.value = false
  }
}

function addMediaRoot() {
  if (mediaRootInput.value.trim() && !settings.value.mediaRoots.includes(mediaRootInput.value.trim())) {
    settings.value.mediaRoots.push(mediaRootInput.value.trim())
    mediaRootInput.value = ''
  }
}

function removeMediaRoot(index: number) {
  settings.value.mediaRoots.splice(index, 1)
}

function onFolderSelect(path: string) {
  if (!settings.value.mediaRoots.includes(path)) {
    settings.value.mediaRoots.push(path)
  }
  showFileBrowser.value = false
}

async function changePassword() {
  if (passwordForm.value.newPassword !== passwordForm.value.confirmPassword) {
    toast.error(t('auth.passwordMismatch'))
    return
  }

  if (passwordForm.value.newPassword.length < 8) {
    toast.error(t('auth.passwordTooShort', { min: 8 }))
    return
  }

  changingPassword.value = true
  try {
    const success = await authStore.changePassword(
      passwordForm.value.currentPassword,
      passwordForm.value.newPassword
    )
    if (success) {
      toast.success(t('settings.passwordChanged'))
      passwordForm.value = { currentPassword: '', newPassword: '', confirmPassword: '' }
    } else {
      toast.error(t('settings.wrongCurrentPassword'))
    }
  } catch {
    toast.error(t('common.error'))
  } finally {
    changingPassword.value = false
  }
}

async function saveSettings() {
  saving.value = true
  try {
    const response = await api.settings.update({
      plexUrl: settings.value.plexUrl,
      plexToken: settings.value.plexToken || undefined,
      mediaRoots: settings.value.mediaRoots,
      syncIntervalMinutes: settings.value.syncIntervalMinutes,
      websocketEnabled: settings.value.websocketEnabled,
    })
    if (response.ok) {
      toast.success(t('settings.saved'))
      // H6: token já persistido no backend — não manter em estado reativo nem no
      // input após o save.
      settings.value.plexToken = ''
    } else {
      const err = await response.json()
      toast.error(err.errors?.[0] || t('common.error'))
    }
  } catch (e) {
    console.error('Failed to save settings:', e)
    toast.error(t('common.error'))
  } finally {
    saving.value = false
  }
}

async function saveTheme() {
  try {
    await themeStore.loadFromApi()
    toast.success(t('toast.themeSaved'))
  } catch {
    toast.error('Failed to save theme')
  }
}

onMounted(() => {
    loadSettings()
  })

  watch(
    () => activeTab.value,
    (newTab) => {
      localStorage.setItem(TAB_STORAGE_KEY, newTab)
      if (route.query.tab !== newTab) {
        router.replace({ query: { ...route.query, tab: newTab } })
      }
    },
    { immediate: false }
  )

  watch(
    () => route.query.tab,
    (newTab) => {
      const tabStr = Array.isArray(newTab) ? newTab[0] : newTab
      if (typeof tabStr === 'string' && VALID_TABS.includes(tabStr as typeof VALID_TABS[number]) && activeTab.value !== tabStr) {
        activeTab.value = tabStr
      }
    }
  )
</script>

<template>
  <div class="space-y-6">
    <div>
      <h1 class="text-2xl font-bold text-text-primary">{{ t('settings.title') }}</h1>
      <p class="text-text-secondary">{{ t('settings.description') }}</p>
    </div>

    <div class="bg-bg-primary overflow-hidden">
      <!-- Tab Navigation - Responsive Segmented Control -->
      <div class="bg-bg-tertiary rounded-xl p-1">
        <nav class="flex" aria-label="Settings tabs" data-testid="settings-tabs" role="tablist">
          <button
            v-for="tab in tabs"
            :key="tab.id"
            :class="[
              'tab-btn flex items-center justify-center gap-2 px-3 py-2.5 text-sm font-medium rounded-lg transition-all duration-150',
              'focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-accent focus-visible:ring-offset-2 focus-visible:ring-offset-bg-tertiary',
              activeTab === tab.id
                ? 'bg-bg-primary text-text-primary shadow-sm'
                : 'text-text-secondary hover:text-text-primary hover:bg-bg-secondary',
              'md:px-4 md:py-2 md:rounded-full',
            ]"
            @click="activeTab = tab.id"
            :data-testid="`settings-tab-${tab.id}`"
            role="tab"
            :aria-selected="activeTab === tab.id"
            :aria-controls="`panel-${tab.id}`"
            :id="`tab-${tab.id}`"
          >
            <Icon :name="tab.icon" :size="18" class="shrink-0" />
            <span class="hidden sm:inline">{{ t(tab.label) }}</span>
          </button>
        </nav>
      </div>

      <!-- Tab Panels -->
      <div class="p-6 space-y-6">
        <!-- Plex Tab -->
        <div v-show="activeTab === 'plex'" class="space-y-6">
          <div class="space-y-4">
            <h3 class="text-lg font-medium text-text-primary">{{ t('settings.plex') }}</h3>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.plexUrl') }}</label>
              <input v-model="settings.plexUrl" type="url" class="input" placeholder="https://plex.seu-dominio.com" data-testid="plex-url-input" />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.plexToken') }}</label>
              <div class="flex gap-2">
                <PasswordInput
                  v-model="settings.plexToken"
                  class="flex-1"
                  :placeholder="t('settings.plexTokenUnchanged')"
                  autocomplete="off"
                  data-testid="plex-token-input"
                />
                <button class="btn btn-secondary px-3 py-2 text-sm whitespace-nowrap" @click="testPlexConnection" :disabled="connectionTesting || !settings.plexUrl || !settings.plexToken" :title="t('settings.testConnection')" data-testid="validate-plex-btn">
                  <span v-if="connectionTesting" class="flex items-center gap-1.5">
                    <span class="loading-spinner" :style="{ width: '14px', height: '14px', borderWidth: '2px' }" />
                    {{ t('common.loading') }}
                  </span>
                  <span v-else class="flex items-center gap-1.5">
                    <Icon name="Wifi" :size="14" />
                    {{ t('settings.test') }}
                  </span>
                </button>
              </div>
              <p class="text-xs text-text-muted mt-1">Leave blank to keep current token</p>
            </div>

            <div v-if="connectionSuccess" class="p-3 bg-success-soft border border-success-line rounded-lg text-success text-sm flex items-center gap-2" data-testid="plex-connection-success">
              <Icon name="CheckCircle" :size="18" />
              {{ t('settings.connectionSuccess') }}
            </div>

            <div v-if="connectionError" class="p-3 bg-danger-soft border border-danger-line rounded-lg text-danger text-sm" data-testid="plex-connection-error">
              {{ connectionError }}
            </div>
          </div>

          <div class="border-t border-border-faint pt-6 space-y-4">
            <h3 class="text-lg font-medium text-text-primary">{{ t('settings.mediaRoots') }}</h3>
            <p class="text-sm text-text-muted">{{ t('settings.mediaRootsHelp') }}</p>

            <div class="space-y-2">
              <div class="flex gap-2">
                <input
                  v-model="mediaRootInput"
                  type="text"
                  class="input flex-1"
                  :placeholder="t('settings.addMediaRoot')"
                  @keypress.enter="addMediaRoot"
                  data-testid="media-root-input"
                />
                <button type="button" class="btn btn-secondary" @click="showFileBrowser = true" :title="t('settings.browseFolders')" aria-label="Browse folders">
                  <Icon name="FolderSearch" :size="18" />
                </button>
                <button type="button" class="btn btn-secondary" @click="addMediaRoot" data-testid="media-root-add-btn">
                  <Icon name="Plus" :size="16" class="mr-1" />
                  {{ t('common.add') }}
                </button>
              </div>

              <div v-for="(root, index) in settings.mediaRoots" :key="index" class="flex items-center gap-2 p-2 bg-bg-secondary rounded-lg" data-testid="media-root-item">
                <Icon name="Folder" :size="18" class="text-text-muted" />
                <span class="flex-1 text-sm text-text-primary truncate">{{ root }}</span>
                <button type="button" class="btn btn-ghost p-1.5 text-danger" @click="removeMediaRoot(index)" aria-label="Remove">
                  <Icon name="X" :size="16" />
                </button>
              </div>
            </div>
          </div>

          <div class="border-t border-border-faint pt-6">
            <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.syncInterval') }}</label>
            <input v-model.number="settings.syncIntervalMinutes" type="number" class="input w-32" min="5" max="1440" step="5" />
          </div>

          <div class="border-t border-border-faint pt-6">
            <div class="flex items-center justify-between">
              <div>
                <label class="text-sm font-medium text-text-secondary">{{ t('settings.websocketEnabled') }}</label>
                <p class="text-xs text-text-muted mt-0.5">{{ t('settings.websocketEnabledHelp') }}</p>
              </div>
              <button
                @click="settings.websocketEnabled = !settings.websocketEnabled"
                :class="settings.websocketEnabled ? 'bg-primary' : 'bg-gray-700'"
                class="relative inline-flex h-6 w-11 items-center rounded-full transition-colors"
                role="switch"
                :aria-checked="settings.websocketEnabled"
                data-testid="websocket-enabled-toggle"
              >
                <span
                  :class="settings.websocketEnabled ? 'translate-x-6' : 'translate-x-1'"
                  class="inline-block h-4 w-4 transform rounded-full bg-white transition-transform"
                />
              </button>
            </div>
          </div>

          <div class="border-t border-border-faint pt-6">
            <button class="btn btn-primary w-full md:w-auto" @click="saveSettings" :disabled="saving" data-testid="settings-save-btn">
              <span v-if="saving" class="flex items-center gap-2">
                <span class="loading-spinner" :style="{ width: '16px', height: '16px', borderWidth: '2px' }" />
                {{ t('common.loading') }}
              </span>
              <span v-else>{{ t('settings.save') }}</span>
            </button>
          </div>
        </div>

        <!-- Theme Tab -->
        <div v-show="activeTab === 'theme'" class="space-y-6">
          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.themeMode') }}</label>
            <div class="flex gap-4">
              <label v-for="mode in ['auto', 'light', 'dark']" :key="mode" class="flex items-center gap-2 cursor-pointer" :data-testid="`theme-mode-${mode}`">
                <input
                  type="radio"
                  :value="mode"
                  v-model="themeStore.mode"
                  class="sr-only peer"
                  @change="themeStore.setMode(mode as any)"
                />
                <div class="p-4 rounded-lg border-2 transition-colors peer-checked:border-accent peer-checked:bg-accent/5">
                  <div class="flex items-center gap-2">
                    <Icon
                      :name="mode === 'auto' ? 'Monitor' : mode === 'light' ? 'Sun' : 'Moon'"
                      :size="20"
                      :class="mode === 'auto' ? 'text-text-secondary' : mode === 'light' ? 'text-warning' : 'text-info'"
                    />
                    <span class="font-medium text-text-primary">{{ t(`theme.${mode}`) }}</span>
                  </div>
                </div>
              </label>
            </div>
        </div>
        </div>

        <!-- Security Tab -->
        <div v-show="activeTab === 'security'" class="space-y-6">
          <div class="space-y-4">
            <h3 class="text-lg font-medium text-text-primary flex items-center gap-2">
              <Icon name="Shield" :size="20" />
              {{ t('settings.changePassword') }}
            </h3>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.currentPassword') }}</label>
              <PasswordInput
                v-model="passwordForm.currentPassword"
                class="input"
                autocomplete="current-password"
                :placeholder="t('settings.currentPassword')"
                data-testid="current-password-input"
              />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.newPassword') }}</label>
              <PasswordInput
                v-model="passwordForm.newPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('settings.newPassword')"
                data-testid="new-password-input"
              />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.confirmPassword') }}</label>
              <PasswordInput
                v-model="passwordForm.confirmPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('settings.confirmPassword')"
                data-testid="confirm-password-input"
              />
            </div>
          </div>

          <div class="border-t border-border-faint pt-6">
            <button class="btn btn-primary w-full md:w-auto" @click="changePassword" :disabled="changingPassword" data-testid="change-password-btn">
              <span v-if="changingPassword" class="flex items-center gap-2">
                <span class="loading-spinner" :style="{ width: '16px', height: '16px', borderWidth: '2px' }" />
                {{ t('common.loading') }}
              </span>
              <span v-else>{{ t('settings.changePassword') }}</span>
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- File Browser Modal -->
    <FileBrowserModal
      v-model="showFileBrowser"
      :initial-path="mediaRootInput || '/'"
      @select="onFolderSelect"
    />
  </div>
</template>

<style scoped>
/* Responsive Segmented Control Tabs */
[data-testid="settings-tabs"] {
  width: 100%;
}

[data-testid="settings-tabs"] .tab-btn {
  flex: 1;
  min-width: 0;
}

@media (min-width: 768px) {
  [data-testid="settings-tabs"] {
    justify-content: center;
    display: inline-flex;
    width: auto;
  }
  [data-testid="settings-tabs"] .tab-btn {
    flex: initial;
  }
}
</style>