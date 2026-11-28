<script setup lang="ts">
import type { Component } from 'vue'
import { ref, watch } from 'vue'

interface Props {
  name: string
  size?: number
  class?: string
  strokeWidth?: number
}

const props = withDefaults(defineProps<Props>(), {
  size: 20,
  strokeWidth: 2,
})

const iconCache = new Map<string, Component>()
const icon = ref<Component | null>(null)

async function loadIcon(name: string): Promise<Component | null> {
  if (iconCache.has(name)) {
    return iconCache.get(name)!
  }

  try {
    const module = await import('lucide-vue-next')
    const foundIcon = module[name as keyof typeof module] as Component | undefined
    if (foundIcon) {
      iconCache.set(name, foundIcon)
      return foundIcon
    }
  } catch {
    // Icon not found
  }

  return null
}

async function loadIconAsync() {
  icon.value = await loadIcon(props.name)
}

watch(() => props.name, loadIconAsync, { immediate: true })
</script>

<template>
  <component
    v-if="icon"
    :is="icon"
    :size="size"
    :stroke-width="strokeWidth"
    :class="class"
    aria-hidden="true"
  />
  <span v-else class="icon-fallback" :style="{ width: size + 'px', height: size + 'px' }" />
</template>

<style scoped>
.icon-fallback {
  display: inline-block;
  background: var(--color-border);
  border-radius: 4px;
}
</style>