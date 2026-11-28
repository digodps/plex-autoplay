<script setup lang="ts">
import { ref, computed } from 'vue'
import { useLocaleStore } from '@/stores/locale'
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'

const localeStore = useLocaleStore()
const { t } = useI18n()
const isOpen = ref(false)

const locales = [
  { value: 'pt-BR', label: 'locale.pt-BR', flag: '🇧🇷' },
  { value: 'en', label: 'locale.en', flag: '🇺🇸' },
  { value: 'es', label: 'locale.es', flag: '🇪🇸' },
] as const

const currentLocaleFlag = computed(() => {
  const locale = locales.find(l => l.value === localeStore.currentLocale)
  return locale?.flag ?? '🇧🇷'
})

function selectLocale(value: 'pt-BR' | 'en' | 'es') {
  localeStore.setLocale(value)
  isOpen.value = false
}

function closeMenu() {
  isOpen.value = false
}
</script>

<template>
  <div class="relative" v-click-outside="closeMenu">
    <button
      class="btn btn-ghost p-2 rounded-lg flex items-center gap-1.5"
      @click="isOpen = !isOpen"
      aria-label="Select language"
      :aria-expanded="isOpen"
      aria-haspopup="listbox"
    >
      <span class="text-lg">{{ currentLocaleFlag }}</span>
      <Icon name="ChevronDown" :size="16" class="text-text-muted" />
    </button>

    <div
      v-if="isOpen"
      class="dropdown w-36"
      role="listbox"
      aria-label="Language options"
    >
      <template v-for="locale in locales" :key="locale.value">
        <button
          role="option"
          :aria-selected="localeStore.currentLocale === locale.value"
          class="dropdown-item flex items-center gap-3"
          @click="selectLocale(locale.value)"
        >
          <span class="text-lg">{{ locale.flag }}</span>
          <span>{{ t(locale.label) }}</span>
          <Icon
            v-if="localeStore.currentLocale === locale.value"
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