<script setup lang="ts">
import { ref } from 'vue'
import { useThemeStore } from '@/stores/theme'
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'

const themeStore = useThemeStore()
const { t } = useI18n()
const isOpen = ref(false)

const themes = [
  { value: 'auto', label: 'theme.auto', icon: 'Monitor' },
  { value: 'light', label: 'theme.light', icon: 'Sun' },
  { value: 'dark', label: 'theme.dark', icon: 'Moon' },
] as const

function selectTheme(value: 'auto' | 'light' | 'dark') {
  themeStore.setMode(value)
  isOpen.value = false
}

function closeMenu() {
  isOpen.value = false
}
</script>

<template>
  <div class="relative" v-click-outside="closeMenu" data-testid="theme-select">
    <button
      class="btn btn-ghost p-2 rounded-lg"
      @click="isOpen = !isOpen"
      aria-label="Select theme"
      :aria-expanded="isOpen"
      aria-haspopup="listbox"
    >
      <Icon :name="themeStore.currentMode === 'dark' ? 'Moon' : themeStore.currentMode === 'light' ? 'Sun' : 'Monitor'" :size="20" />
    </button>

    <div
      v-if="isOpen"
      class="dropdown"
      role="listbox"
      aria-label="Theme options"
    >
      <template v-for="theme in themes" :key="theme.value">
        <button
          role="option"
          :aria-selected="themeStore.mode === theme.value"
          class="dropdown-item flex items-center gap-3"
          @click="selectTheme(theme.value)"
          :data-testid="`theme-option-${theme.value}`"
        >
          <Icon :name="theme.icon" :size="18" />
          <span>{{ t(theme.label) }}</span>
          <Icon
            v-if="themeStore.mode === theme.value"
            name="Check"
            :size="16"
            class="text-accent ml-auto"
          />
        </button>
      </template>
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