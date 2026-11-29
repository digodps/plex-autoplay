<script setup lang="ts">
import { computed } from 'vue'
import { useLocaleStore } from '@/stores/locale'
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'
import FlagIcon from './FlagIcon.vue'

const props = defineProps<{
  fullWidth?: boolean
  inline?: boolean
}>()

const localeStore = useLocaleStore()
const { t } = useI18n()

const locales = [
  { value: 'pt-BR', label: 'locale.pt-BR', flag: 'pt-BR' },
  { value: 'en', label: 'locale.en', flag: 'en' },
  { value: 'es', label: 'locale.es', flag: 'es' },
] as const

const currentIndex = computed(() => locales.findIndex(l => l.value === localeStore.currentLocale))
const currentLocale = computed(() => locales[currentIndex.value >= 0 ? currentIndex.value : 0])

function cycleLocale() {
  const nextIndex = (currentIndex.value + 1) % locales.length
  localeStore.setLocale(locales[nextIndex].value)
}
</script>

<template>
  <div data-testid="locale-select">
    <button
      :class="[
        'w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-base font-medium text-text-secondary hover:text-text-primary hover:bg-bg-secondary transition-colors',
      ]"
      @click="cycleLocale"
      aria-label="Cycle language"
      :title="t('locale.cycleHint')"
    >
      <FlagIcon :code="currentLocale.flag" :size="22" class="text-text-secondary" />
      <span class="inline md:hidden">{{ t(currentLocale.label) }}</span>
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