<script setup lang="ts">
import { ref, computed } from 'vue'
import { useSyncStatus } from '@/composables/useSyncStatus'
import Icon from '@/components/Icon.vue'

interface Props {
  action: () => Promise<void>
  label?: string
  icon?: string
  variant?: 'primary' | 'secondary' | 'ghost'
  size?: 'sm' | 'md' | 'lg'
  title?: string
  testId?: string
  disabled?: boolean
  loading?: boolean
}

const props = withDefaults(defineProps<Props>(), {
  label: 'Sincronizar',
  icon: 'RotateCw',
  variant: 'secondary',
  size: 'md',
  disabled: false,
  loading: false,
})

const emit = defineEmits<{
  (e: 'start'): void
  (e: 'end'): void
  (e: 'error', error: Error): void
}>()

const { isSyncRunning } = useSyncStatus()

const internalLoading = ref(false)

const isLoading = computed(() => internalLoading.value || props.loading)
const isDisabled = computed(() => props.disabled || isLoading.value || isSyncRunning.value)

async function handleClick() {
  if (isDisabled.value) return

  internalLoading.value = true
  emit('start')

  try {
    await props.action()
  } catch (e) {
    emit('error', e instanceof Error ? e : new Error(String(e)))
  } finally {
    internalLoading.value = false
    emit('end')
  }
}

const variantClasses: Record<string, string> = {
  primary: 'btn-primary',
  secondary: 'btn-secondary',
  ghost: 'btn-ghost',
}

const sizeClasses: Record<string, string> = {
  sm: 'p-1.5 text-xs',
  md: 'p-2 text-sm',
  lg: 'p-3 text-base',
}
</script>

<template>
  <button
    :class="[
      'btn',
      variantClasses[variant],
      sizeClasses[size],
      'flex items-center gap-1.5 transition-colors',
    ]"
    @click="handleClick"
    :disabled="isDisabled"
    :title="title"
    :data-testid="testId"
  >
    <span
      v-if="isLoading || isSyncRunning"
      class="loading-spinner"
      :style="{ width: '16px', height: '16px', borderWidth: '2px' }"
    />
    <Icon v-else :name="icon" :size="size === 'sm' ? 14 : size === 'md' ? 16 : 20" />
    <span v-if="label">{{ label }}</span>
  </button>
</template>

<style scoped>
/* Spinner animation is global */
</style>