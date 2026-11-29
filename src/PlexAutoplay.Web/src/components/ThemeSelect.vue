<script setup lang="ts">
import { computed } from 'vue'
import { useThemeStore } from '@/stores/theme'
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'

const props = defineProps<{
  fullWidth?: boolean
  inline?: boolean
}>()

const themeStore = useThemeStore()
const { t } = useI18n()

const themes = [
  { value: 'auto', label: 'theme.auto', icon: 'Monitor' },
  { value: 'light', label: 'theme.light', icon: 'Sun' },
  { value: 'dark', label: 'theme.dark', icon: 'Moon' },
] as const

const currentIndex = computed(() => themes.findIndex(t => t.value === themeStore.mode))
const currentTheme = computed(() => themes[currentIndex.value >= 0 ? currentIndex.value : 0])

function cycleTheme() {
  const nextIndex = (currentIndex.value + 1) % themes.length
  themeStore.setMode(themes[nextIndex].value)
}
</script>

<template>
  <div data-testid="theme-select">
    <button
      :class="[
        'w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-base font-medium text-text-secondary hover:text-text-primary hover:bg-bg-secondary transition-colors',
      ]"
      @click="cycleTheme"
      aria-label="Cycle theme"
      :title="t('theme.cycleHint')"
    >
      <Icon :name="currentTheme.icon" :size="22" />
      <span class="inline md:hidden">{{ t(currentTheme.label) }}</span>
    </button>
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