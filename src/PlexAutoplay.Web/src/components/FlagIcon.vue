<script setup lang="ts">
import { computed } from 'vue'

interface Props {
  code: string
  size?: number
  class?: string
}

const props = withDefaults(defineProps<Props>(), {
  size: 20,
})

const flagEmoji: Record<string, string> = {
  'pt-BR': '🇧🇷',
  'en': '🇺🇸',
  'es': '🇪🇸',
}

const flag = computed(() => flagEmoji[props.code] ?? '🏳️')
</script>

<template>
  <span
    :class="class"
    :style="{ fontSize: `${size}px`, lineHeight: 1, display: 'inline-flex' }"
    aria-hidden="true"
  >
    {{ flag }}
  </span>
</template>