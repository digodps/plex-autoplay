<script setup lang="ts">
import { onMounted } from 'vue'
import { useTelemetryMode } from '@/composables/useTelemetryMode'
import Icon from '@/components/Icon.vue'

const { mode, setMode } = useTelemetryMode()
const emit = defineEmits<{
  'mode-changed': [mode: string]
}>()

function handleChange(newMode: 'console' | 'timeline' | 'table') {
  setMode(newMode)
  emit('mode-changed', newMode)
}
</script>

<template>
  <div class="flex items-center gap-2">
    <button
      class="btn btn-sm"
      :class="mode === 'console' ? 'btn-primary' : 'btn-ghost'"
      @click="handleChange('console')"
    >
      <Icon name="Terminal" :size="16" class="mr-1" />
      Console
    </button>
    <button
      class="btn btn-sm"
      :class="mode === 'timeline' ? 'btn-primary' : 'btn-ghost'"
      @click="handleChange('timeline')"
    >
      <Icon name="GitBranch" :size="16" class="mr-1" />
      Timeline
    </button>
    <button
      class="btn btn-sm"
      :class="mode === 'table' ? 'btn-primary' : 'btn-ghost'"
      @click="handleChange('table')"
    >
      <Icon name="Table" :size="16" class="mr-1" />
      Table
    </button>
  </div>
</template>
