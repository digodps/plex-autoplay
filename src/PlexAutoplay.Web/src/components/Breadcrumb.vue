<script setup lang="ts">
import { useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'

interface Props {
  items: Array<{
    label: string
    to?: { name: string; params?: Record<string, string>; query?: Record<string, string> }
    disabled?: boolean
  }>
}

const props = defineProps<Props>()
const router = useRouter()
const { t } = useI18n()

function navigate(to: { name: string; params?: Record<string, string>; query?: Record<string, string> } | undefined) {
  if (to) router.push(to)
}
</script>

<template>
  <nav class="flex items-center gap-1.5 text-sm" aria-label="Breadcrumb">
    <div class="flex items-center gap-1.5">
      <template v-for="(item, index) in items" :key="index">
        <span v-if="index > 0" class="text-text-muted" aria-hidden="true">
          <Icon name="ChevronRight" :size="14" />
        </span>
        <button
          v-if="item.to && !item.disabled"
          class="text-text-secondary hover:text-text-primary transition-colors flex items-center gap-1 px-2 py-1 rounded hover:bg-[var(--color-bg-tertiary)]"
          @click="navigate(item.to)"
        >
          <span>{{ item.label }}</span>
        </button>
        <span
          v-else
          class="text-text-primary font-medium flex items-center gap-1 px-2 py-1"
          :class="{ 'text-text-muted': item.disabled }"
        >
          <span>{{ item.label }}</span>
        </span>
      </template>
    </div>
  </nav>
</template>