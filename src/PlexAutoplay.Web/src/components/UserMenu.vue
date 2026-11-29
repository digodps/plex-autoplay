<script setup lang="ts">
import { ref } from 'vue'
import { useAuthStore } from '@/stores/auth'
import { useI18n } from 'vue-i18n'
import { useRouter } from 'vue-router'
import Icon from './Icon.vue'

const props = defineProps<{
  logout: () => Promise<void>
}>()

const authStore = useAuthStore()
const router = useRouter()
const { t } = useI18n()
const isOpen = ref(false)

function navigateTo(path: string) {
  router.push(path)
  isOpen.value = false
}

function closeMenu() {
  isOpen.value = false
}
</script>

<template>
  <div class="relative" v-click-outside="closeMenu" data-testid="user-menu">
    <button
      class="btn btn-ghost p-2 rounded-lg flex items-center gap-2"
      @click="isOpen = !isOpen"
      aria-label="User menu"
      :aria-expanded="isOpen"
      aria-haspopup="listbox"
    >
      <div class="w-8 h-8 rounded-full bg-accent flex items-center justify-center text-btn-primary-text font-medium">
        A
      </div>
      <Icon name="ChevronDown" :size="16" class="text-text-muted hidden sm:block" />
    </button>

    <div
      v-if="isOpen"
      class="dropdown w-48"
      role="listbox"
      aria-label="User menu"
    >
      <div class="px-3 py-2 border-b border-border-faint">
        <p class="text-sm font-medium text-text-primary">{{ t('app.name') }}</p>
        <p class="text-xs text-text-muted">Admin</p>
      </div>

      <button
        role="menuitem"
        class="dropdown-item"
        @click="navigateTo('/settings')"
        data-testid="settings-link"
      >
        <Icon name="Settings" :size="18" />
        <span>{{ t('nav.settings') }}</span>
      </button>

      <button
        role="menuitem"
        class="dropdown-item"
        @click="navigateTo('/settings?tab=theme')"
        data-testid="theme-link"
      >
        <Icon name="Palette" :size="18" />
        <span>{{ t('settings.theme') }}</span>
      </button>

      <div class="dropdown-divider" />

      <button
        role="menuitem"
        class="dropdown-item text-danger"
        @click="props.logout"
        data-testid="logout-btn"
      >
        <Icon name="LogOut" :size="18" />
        <span>{{ t('auth.logout') }}</span>
      </button>
    </div>
  </div>
</template>

<script lang="ts">
export default {
  directives: {
    'click-outside': {
      mounted(el: HTMLElement, binding: { value: (e: MouseEvent) => void }) {
        const handler = (e: MouseEvent) => {
          if (!el.contains(e.target as Node)) {
            binding.value(e)
          }
        }
        ;(el as HTMLElement & { _clickOutside?: (e: MouseEvent) => void })._clickOutside = handler
        document.addEventListener('click', handler)
      },
      unmounted(el: HTMLElement) {
        const handler = (el as HTMLElement & { _clickOutside?: (e: MouseEvent) => void })._clickOutside
        if (handler) {
          document.removeEventListener('click', handler)
        }
      },
    },
  },
}
</script>