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
const VALID_TABS = ['general', 'plex', 'theme', 'security', 'advanced'] as const

function getInitialTab(): string {
  const stored = localStorage.getItem(TAB_STORAGE_KEY)
  if (stored && VALID_TABS.includes(stored as typeof VALID_TABS[number])) {
    return stored
  }
  const queryTab = route.query.tab as string
  if (queryTab && VALID_TABS.includes(queryTab as typeof VALID_TABS[number])) {
    return queryTab
  }
  return 'general'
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
  { id: 'general', label: 'settings.general', icon: 'Settings' },
  { id: 'plex', label: 'settings.plex', icon: 'Server' },
  { id: 'theme', label: 'settings.theme', icon: 'Palette' },
  { id: 'security', label: 'settings.security', icon: 'Shield' },
  { id: 'advanced', label: 'settings.advanced', icon: 'Terminal' },
] as const

async function loadSettings() {
  loading.value = true
  try {
    const response = await api.settings.get()
    if (response.ok) {
      const data = await response.json()
      settings.value = {
        plexUrl: '',
        plexToken: '',
        mediaRoots: [],
        syncIntervalMinutes: data.sync_interval_minutes || 60,
        autoPlay: true,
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
    })
    if (response.ok) {
      toast.success(t('settings.saved'))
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
      <p class="text-text-secondary">{{ t('settings.advanced') }}</p>
    </div>

    <div class="bg-bg-primary overflow-hidden">
      <!-- Tab Navigation -->
      <div class="bg-bg-tertiary rounded-full p-1">
        <nav class="flex justify-center overflow-x-auto px-2" aria-label="Settings tabs">
          <button
            v-for="tab in tabs"
            :key="tab.id"
            :class="[
              'tab-btn flex items-center gap-2 px-4 py-2.5 text-sm font-medium rounded-full transition-colors whitespace-nowrap',
              activeTab === tab.id
                ? 'bg-bg-primary text-text-primary shadow-sm'
                : 'text-text-secondary hover:text-text-primary hover:bg-bg-secondary',
            ]"
            @click="activeTab = tab.id"
          >
            <Icon :name="tab.icon" :size="18" />
            {{ t(tab.label) }}
          </button>
        </nav>
      </div>

      <!-- Tab Panels -->
      <div class="p-6 space-y-6">
        <!-- General Tab -->
        <div v-show="activeTab === 'general'" class="space-y-6">
          <div>
            <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.language') }}</label>
            <select v-model="localeStore.currentLocale" class="input select-chevron-custom" @change="(e: Event) => localeStore.setLocale((e.target as HTMLSelectElement).value as any)">
              <option value="pt-BR">{{ t('locale.pt-BR') }}</option>
              <option value="en">{{ t('locale.en') }}</option>
              <option value="es">{{ t('locale.es') }}</option>
            </select>
          </div>
        </div>

        <!-- Plex Tab -->
        <div v-show="activeTab === 'plex'" class="space-y-6">
          <div class="space-y-4">
            <h3 class="text-lg font-medium text-text-primary">{{ t('settings.plex') }}</h3>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.plexUrl') }}</label>
              <input v-model="settings.plexUrl" type="url" class="input" placeholder="http://localhost:32400" />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.plexToken') }}</label>
              <div class="flex gap-2">
                <PasswordInput
                  v-model="settings.plexToken"
                  class="flex-1"
                  placeholder="••••••••••"
                  autocomplete="off"
                />
                <button class="btn btn-secondary px-3 py-2 text-sm whitespace-nowrap" @click="testPlexConnection" :disabled="connectionTesting || !settings.plexUrl || !settings.plexToken" :title="t('settings.testConnection')">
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

            <div v-if="connectionSuccess" class="p-3 bg-success-soft border border-success-line rounded-lg text-success text-sm flex items-center gap-2">
              <Icon name="CheckCircle" :size="18" />
              {{ t('settings.connectionSuccess') }}
            </div>

            <div v-if="connectionError" class="p-3 bg-danger-soft border border-danger-line rounded-lg text-danger text-sm">
              {{ connectionError }}
            </div>
          </div>

          <div class="border-t border-border-faint pt-6 space-y-4">
            <h3 class="text-lg font-medium text-text-primary">{{ t('settings.mediaRoots') }}</h3>

            <div class="space-y-2">
              <div class="flex gap-2">
                <input
                  v-model="mediaRootInput"
                  type="text"
                  class="input flex-1"
                  :placeholder="t('settings.addMediaRoot')"
                  @keypress.enter="addMediaRoot"
                />
                <button type="button" class="btn btn-secondary" @click="showFileBrowser = true" :title="t('settings.browseFolders')" aria-label="Browse folders">
                  <Icon name="FolderSearch" :size="18" />
                </button>
                <button type="button" class="btn btn-secondary" @click="addMediaRoot">
                  <Icon name="Plus" :size="16" class="mr-1" />
                  {{ t('common.add') }}
                </button>
              </div>

              <div v-for="(root, index) in settings.mediaRoots" :key="index" class="flex items-center gap-2 p-2 bg-bg-secondary rounded-lg">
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
            <button class="btn btn-primary w-full md:w-auto" @click="saveSettings" :disabled="saving">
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
              <label v-for="mode in ['auto', 'light', 'dark']" :key="mode" class="flex items-center gap-2 cursor-pointer">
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
              />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.newPassword') }}</label>
              <PasswordInput
                v-model="passwordForm.newPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('settings.newPassword')"
              />
            </div>

            <div>
              <label class="block text-sm font-medium text-text-secondary mb-1.5">{{ t('settings.confirmPassword') }}</label>
              <PasswordInput
                v-model="passwordForm.confirmPassword"
                class="input"
                autocomplete="new-password"
                :placeholder="t('settings.confirmPassword')"
              />
            </div>
          </div>

          <div class="border-t border-border-faint pt-6">
            <button class="btn btn-primary w-full md:w-auto" @click="changePassword" :disabled="changingPassword">
              <span v-if="changingPassword" class="flex items-center gap-2">
                <span class="loading-spinner" :style="{ width: '16px', height: '16px', borderWidth: '2px' }" />
                {{ t('common.loading') }}
              </span>
              <span v-else>{{ t('settings.changePassword') }}</span>
            </button>
          </div>
        </div>

        <!-- Advanced Tab -->
        <div v-show="activeTab === 'advanced'" class="space-y-6">
          <div class="border border-border-faint rounded-lg p-4">
            <h3 class="text-lg font-medium text-text-primary mb-4">{{ t('settings.logs') }}</h3>
            <p class="text-text-secondary mb-4">Log streaming and debugging options</p>
            <div class="flex gap-2">
              <button class="btn btn-secondary" @click="saveSettings">
                <Icon name="Save" :size="16" class="mr-1" />
                {{ t('common.save') }}
              </button>
            </div>
          </div>

          <div class="border border-border-faint rounded-lg p-4">
            <h3 class="text-lg font-medium text-text-primary mb-4">{{ t('settings.debug') }}</h3>
            <p class="text-text-secondary mb-4">Debug and development options</p>
            <div class="flex gap-2">
              <button class="btn btn-secondary" @click="saveSettings">
                <Icon name="Save" :size="16" class="mr-1" />
                {{ t('common.save') }}
              </button>
            </div>
          </div>
        </div>
      </div>
    </div>

    <!-- Save Button (sticky for Plex tab) -->
    <div v-if="activeTab === 'plex'" class="fixed bottom-0 left-0 right-0 bg-bg-primary/95 backdrop-blur-sm border-t border-border-faint p-4 md:hidden">
      <button class="btn btn-primary w-full py-3" @click="saveSettings" :disabled="saving">
        <span v-if="saving" class="flex items-center justify-center gap-2">
          <span class="loading-spinner" />
          {{ t('common.loading') }}
        </span>
        <span v-else>{{ t('settings.save') }}</span>
      </button>
    </div>

    <!-- File Browser Modal -->
    <FileBrowserModal
      v-model="showFileBrowser"
      :initial-path="mediaRootInput || '/'"
      @select="onFolderSelect"
    />
  </div>
</template>