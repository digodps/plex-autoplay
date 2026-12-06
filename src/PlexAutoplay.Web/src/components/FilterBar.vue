<script setup lang="ts">
import { useI18n } from 'vue-i18n'
import Icon from './Icon.vue'
import type { TelemetryFilters } from '@/composables/useTelemetryFilters'

interface Props {
  filters: TelemetryFilters
  hasActiveFilters: boolean
  setFilter?: (name: keyof TelemetryFilters, value: string) => void
}

const props = defineProps<Props>()
const emit = defineEmits<{
  reset: []
  changed: []
}>()

const { t } = useI18n()

function handleReset() {
  emit('reset')
}

function handleChange() {
  emit('changed')
}
</script>

<template>
  <div class="card p-4">
    <div class="flex flex-wrap gap-4 items-end">
      <!-- Level filter -->
      <div class="flex-1 min-w-[150px]">
        <label class="label">
          <span class="label-text">{{ t('telemetry.filter.level') }}</span>
          <select
            class="input input-bordered input-sm w-full"
            :value="filters.level"
            @change="props.setFilter?.('level', ($event.target as HTMLSelectElement).value); handleChange()"
          >
            <option value="">{{ t('telemetry.filter.allLevels') }}</option>
            <option value="debug">{{ t('logs.level.debug') }}</option>
            <option value="info">{{ t('logs.level.info') }}</option>
            <option value="warn">{{ t('logs.level.warn') }}</option>
            <option value="error">{{ t('logs.level.error') }}</option>
            <option value="fatal">{{ t('logs.level.fatal') }}</option>
          </select>
        </label>
      </div>

      <!-- Trace ID filter -->
      <div class="flex-1 min-w-[200px]">
        <label class="label">
          <span class="label-text">{{ t('telemetry.filter.traceId') }}</span>
          <input
            type="text"
            class="input input-bordered input-sm w-full"
            :value="filters.traceId"
            :placeholder="t('telemetry.filter.traceIdPlaceholder')"
            @input="props.setFilter?.('traceId', ($event.target as HTMLInputElement).value); handleChange()"
          />
        </label>
      </div>

      <!-- Text search -->
      <div class="flex-1 min-w-[200px]">
        <label class="label">
          <span class="label-text">{{ t('telemetry.filter.text') }}</span>
          <input
            type="text"
            class="input input-bordered input-sm w-full"
            :value="filters.text"
            :placeholder="t('telemetry.filter.textPlaceholder')"
            @input="props.setFilter?.('text', ($event.target as HTMLInputElement).value); handleChange()"
          />
        </label>
      </div>

      <!-- From date -->
      <div class="flex-1 min-w-[180px]">
        <label class="label">
          <span class="label-text">{{ t('telemetry.filter.from') }}</span>
          <input
            type="datetime-local"
            class="input input-bordered input-sm w-full"
            :value="filters.from"
            @change="props.setFilter?.('from', ($event.target as HTMLInputElement).value); handleChange()"
          />
        </label>
      </div>

      <!-- To date -->
      <div class="flex-1 min-w-[180px]">
        <label class="label">
          <span class="label-text">{{ t('telemetry.filter.to') }}</span>
          <input
            type="datetime-local"
            class="input input-bordered input-sm w-full"
            :value="filters.to"
            @change="props.setFilter?.('to', ($event.target as HTMLInputElement).value); handleChange()"
          />
        </label>
      </div>

      <!-- Event Type filter -->
      <div class="flex-1 min-w-[150px]">
        <label class="label">
          <span class="label-text">{{ t('telemetry.filter.eventType') }}</span>
          <select
            class="input input-bordered input-sm w-full"
            :value="filters.eventType"
            @change="props.setFilter?.('eventType', ($event.target as HTMLSelectElement).value); handleChange()"
          >
            <option value="">{{ t('telemetry.filter.allEventTypes') }}</option>
            <option value="processing">{{ t('telemetry.filter.processing') }}</option>
            <option value="detected">{{ t('telemetry.filter.detected') }}</option>
            <option value="skipped">{{ t('telemetry.filter.skipped') }}</option>
            <option value="error">{{ t('telemetry.filter.error') }}</option>
          </select>
        </label>
      </div>

      <!-- Reset filters button -->
      <div class="flex gap-2">
        <button
          class="btn btn-ghost btn-sm"
          @click="handleReset"
          :disabled="!hasActiveFilters"
          :title="t('telemetry.filter.clear')"
        >
          <Icon name="RotateCcw" :size="18" class="mr-2" />
          {{ t('telemetry.filter.clear') }}
        </button>
      </div>
    </div>
  </div>
</template>
