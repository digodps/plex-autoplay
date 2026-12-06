<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useI18n } from 'vue-i18n'
import { useAuthStore } from '@/stores/auth'
import { useToast } from '@/composables/useToast'
import { api } from '@/composables/useApi'
import Icon from '@/components/Icon.vue'

const { t } = useI18n()
const authStore = useAuthStore()
const toast = useToast()

const notifications = ref<any[]>([])
const total = ref(0)
const loading = ref(true)

async function loadNotifications() {
  loading.value = true
  try {
    const res = await api.notifications?.list()
    if (res?.ok) {
      const data = await res.json()
      notifications.value = data.notifications || []
      total.value = data.total || 0
    }
  } catch (e: unknown) {
    console.error('[Notifications] Failed to load:', e)
  } finally {
    loading.value = false
  }
}

function getSeverityIcon(severity: string): string {
  switch (severity) {
    case 'high': return 'AlertTriangle'
    case 'medium': return 'AlertCircle'
    default: return 'Info'
  }
}

function getSeverityClass(severity: string): string {
  switch (severity) {
    case 'high': return 'text-error bg-error/10 border-error/20'
    case 'medium': return 'text-warning bg-warning/10 border-warning/20'
    default: return 'text-text-secondary bg-bg-secondary border-border-faint'
  }
}

function getSourceIcon(source: string): string {
  switch (source) {
    case 'sync': return 'RefreshCw'
    case 'telemetry': return 'Activity'
    case 'configuration': return 'Settings'
    default: return 'Bell'
  }
}

function formatTime(iso: string): string {
  const d = new Date(iso)
  return d.toLocaleString()
}

function relativeTime(iso: string): string {
  const now = Date.now()
  const then = new Date(iso).getTime()
  const diffMin = Math.floor((now - then) / 60000)
  if (diffMin < 1) return t('notifications.justNow')
  if (diffMin < 60) return `${diffMin}min`
  const diffH = Math.floor(diffMin / 60)
  if (diffH < 24) return `${diffH}h`
  const diffD = Math.floor(diffH / 24)
  return `${diffD}d`
}

async function markAsRead(ids: string[]) {
  try {
    await api.notifications?.markAsRead({ ids })
    ids.forEach(id => {
      const n = notifications.value.find(n => n.id === id)
      if (n) n.read = true
    })
  } catch { /* ignore */ }
}

async function markAllAsRead() {
  try {
    const res = await api.notifications?.markAllAsRead()
    if (res?.ok) {
      const data = await res.json()
      toast.success(t('toast.notificationsAllRead'))
      notifications.value = notifications.value.map(n => ({ ...n, read: true }))
    }
  } catch { /* ignore */ }
}

async function deleteNotification(id: string) {
  try {
    const res = await api.notifications?.delete(id)
    if (res?.ok) {
      notifications.value = notifications.value.filter(n => n.id !== id)
    }
  } catch { /* ignore */ }
}

async function clearAll() {
  try {
    const res = await api.notifications?.clearAll()
    if (res?.ok) {
      notifications.value = []
      toast.success(t('toast.notificationsCleared'))
    }
  } catch { /* ignore */ }
}

async function retrySync(jobId: string) {
  toast.info(t('toast.syncRetryStarted'))
  try {
    const res = await api.dashboard?.refresh()
    if (res?.ok) {
      toast.success(t('toast.syncRetrySuccess'))
      await loadNotifications()
    }
  } catch {
    toast.error(t('toast.syncRetryFailed'))
  }
}

onMounted(() => {
  loadNotifications()
})
</script>

<template>
  <div class="space-y-6">
    <!-- Header -->
    <div class="flex items-center justify-between">
      <div>
        <h1 class="text-2xl font-bold text-text-primary">{{ t('notifications.title') }}</h1>
        <p class="text-text-secondary text-sm mt-1">
          {{ total }} {{ t('notifications.count', { count: total }) }}
        </p>
      </div>
      <div class="flex items-center gap-2">
        <button
          v-if="notifications.length > 0"
          class="btn btn-ghost text-sm flex items-center gap-1.5"
          @click="markAllAsRead"
        >
          <Icon name="CheckCheck" :size="16" />
          {{ t('notifications.markAllRead') }}
        </button>
        <button
          v-if="notifications.length > 0"
          class="btn btn-ghost text-error text-sm flex items-center gap-1.5"
          @click="clearAll"
        >
          <Icon name="Trash2" :size="16" />
          {{ t('notifications.clearAll') }}
        </button>
        <button class="btn btn-ghost text-sm flex items-center gap-1.5" @click="loadNotifications">
          <Icon name="RefreshCw" :size="16" />
          {{ t('common.refresh') }}
        </button>
      </div>
    </div>

    <!-- Notification List -->
    <div v-if="loading" class="flex justify-center py-16">
      <span class="loading-spinner" />
    </div>

    <div v-else-if="notifications.length === 0" class="empty-state py-16">
      <Icon name="BellOff" class="empty-state-icon" :size="48" />
      <p class="text-lg text-text-secondary mt-4">{{ t('notifications.empty') }}</p>
    </div>

    <div v-else class="space-y-3">
      <div
        v-for="notification in notifications"
        :key="notification.id"
        :class="[
          'rounded-lg border p-4 transition-all duration-200',
          notification.read
            ? 'bg-bg-primary border-border-faint opacity-70'
            : 'bg-bg-primary border-border shadow-sm',
          getSeverityClass(notification.severity)
        ]"
      >
        <div class="flex items-start gap-3">
          <!-- Icon -->
          <div class="flex-shrink-0 mt-0.5">
            <Icon
              :name="notification.type === 'error' ? 'AlertCircle' : getSeverityIcon(notification.severity)"
              :size="20"
              class="flex-shrink-0"
            />
          </div>

          <!-- Content -->
          <div class="flex-1 min-w-0">
            <div class="flex items-center gap-2 mb-1">
              <span class="font-medium text-text-primary text-sm">
                {{ notification.title }}
              </span>
              <span
                class="badge text-xs"
                :class="{
                  'badge-error': notification.type === 'error',
                  'badge-warning': notification.type === 'warning',
                }"
              >
                {{ t(`notifications.source.${notification.source}`) }}
              </span>
            </div>
            <p class="text-sm text-text-secondary">{{ notification.message }}</p>
            <div class="flex items-center gap-3 mt-2 text-xs text-text-muted">
              <span class="flex items-center gap-1">
                <Icon name="Clock" :size="12" />
                {{ relativeTime(notification.createdAt) }}
              </span>
              <span class="flex items-center gap-1">
                <Icon :name="getSourceIcon(notification.source)" :size="12" />
                {{ t(`notifications.source.${notification.source}`) }}
              </span>
              <span v-if="!notification.read" class="w-2 h-2 rounded-full bg-accent" />
            </div>
          </div>

          <!-- Actions -->
          <div class="flex items-center gap-1 flex-shrink-0">
            <!-- Retry sync button for sync errors -->
            <button
              v-if="notification.source === 'sync' && notification.type === 'error'"
              class="btn btn-ghost btn-sm p-1.5"
              :title="t('notifications.retrySync')"
              @click="retrySync(notification.context?.jobId)"
            >
              <Icon name="RefreshCw" :size="16" />
            </button>

            <!-- Delete button -->
            <button
              class="btn btn-ghost btn-sm p-1.5 text-text-muted hover:text-error"
              :title="t('common.delete')"
              @click="deleteNotification(notification.id)"
            >
              <Icon name="X" :size="16" />
            </button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
