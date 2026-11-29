<script setup lang="ts">
import { ref, computed } from 'vue'
import { useLocaleStore } from '@/stores/locale'
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'
import FlagIcon from './FlagIcon.vue'

const localeStore = useLocaleStore()
const { t } = useI18n()
const isOpen = ref(false)

const locales = [
  { value: 'pt-BR', label: 'locale.pt-BR' },
  { value: 'en', label: 'locale.en' },
  { value: 'es', label: 'locale.es' },
] as const

const currentLocaleFlag = computed(() => localeStore.currentLocale)

function selectLocale(value: 'pt-BR' | 'en' | 'es') {
  localeStore.setLocale(value)
  isOpen.value = false
}

function closeMenu() {
  isOpen.value = false
}
</script>

<template>
  <div class="relative" v-click-outside="closeMenu" data-testid="locale-select">
    <button
      class="btn btn-ghost p-2 rounded-lg flex items-center gap-1.5"
      @click="isOpen = !isOpen"
      aria-label="Select language"
      :aria-expanded="isOpen"
      aria-haspopup="listbox"
    >
      <FlagIcon :code="currentLocaleFlag" :size="20" class="text-text-secondary" />
    </button>

    <div
      v-if="isOpen"
      class="dropdown w-48"
      role="listbox"
      aria-label="Language options"
    >
      <template v-for="locale in locales" :key="locale.value">
        <button
          role="option"
          :aria-selected="localeStore.currentLocale === locale.value"
          class="dropdown-item flex items-center gap-3"
          @click="selectLocale(locale.value)"
          :data-testid="`locale-option-${locale.value}`"
        >
          <FlagIcon :code="locale.value" :size="20" class="text-text-secondary" />
          <span class="whitespace-nowrap">{{ t(locale.label) }}</span>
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