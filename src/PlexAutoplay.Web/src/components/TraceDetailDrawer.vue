<script setup lang="ts">
import { ref } from 'vue'
import type { TelemetryLogEntry } from '@/services/api'
import Icon from '@/components/Icon.vue'

interface Props {
  log: TelemetryLogEntry | null
  open: boolean
}

defineProps<Props>()
const emit = defineEmits<{
  close: []
}>()

function copyTraceId(traceId: string) {
  navigator.clipboard.writeText(traceId)
}
</script>

<template>
  <!-- Backdrop -->
  <Teleport to="body">
    <div
      v-if="open && log"
      class="fixed inset-0 z-50 flex justify-end"
      @click.self="emit('close')"
    >
      <!-- Overlay -->
      <div class="fixed inset-0 bg-black/40" />

      <!-- Drawer -->
      <div class="relative w-96 max-w-full bg-bg-primary h-full shadow-2xl overflow-y-auto animate-slide-in-right">
        <!-- Header -->
        <div class="sticky top-0 bg-bg-primary border-b border-border p-4 flex items-center justify-between z-10">
          <h3 class="text-lg font-semibold text-text-primary">Detalhes do Log</h3>
          <button class="btn btn-sm btn-ghost btn-square" @click="emit('close')">
            <Icon name="X" :size="20" />
          </button>
        </div>

        <!-- Content -->
        <div class="p-4 space-y-4">
          <!-- Trace ID -->
          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Trace ID</span>
            <div class="flex items-center gap-2 mt-1">
              <code class="text-xs bg-bg-secondary p-2 rounded flex-1 break-all font-mono">{{ log.traceId || 'N/A' }}</code>
              <button
                v-if="log.traceId"
                class="btn btn-xs btn-ghost"
                @click="copyTraceId(log.traceId!)"
                :title="'Copiar'"
              >
                <Icon name="Copy" :size="14" />
              </button>
            </div>
          </div>

          <!-- Span ID -->
          <div v-if="log.spanId">
            <span class="font-semibold text-text-secondary block text-xs uppercase">Span ID</span>
            <code class="text-xs bg-bg-secondary p-2 rounded mt-1 block font-mono break-all">{{ log.spanId }}</code>
          </div>

          <!-- Level -->
          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Nível</span>
            <p class="mt-1">
              <span class="badge" :class="log.level?.toUpperCase() === 'ERROR' ? 'badge-error' : log.level?.toUpperCase() === 'WARNING' ? 'badge-warning' : 'badge-info'">
                {{ (log.level || 'INFO').toUpperCase() }}
              </span>
            </p>
          </div>

          <!-- Timestamp -->
          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Timestamp</span>
            <p class="font-mono bg-bg-secondary p-2 rounded mt-1 text-xs">
              {{ new Date(log.timestamp).toLocaleString('pt-BR') }}
            </p>
          </div>

          <!-- Message -->
          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Mensagem</span>
            <div class="bg-bg-secondary p-3 rounded mt-1 font-mono text-xs whitespace-pre-wrap break-all max-h-40 overflow-y-auto">
              {{ log.message }}
            </div>
          </div>

          <!-- Properties -->
          <div v-if="log.properties && Object.keys(log.properties).length > 0">
            <span class="font-semibold text-text-secondary block text-xs uppercase">Propriedades</span>
            <div class="bg-bg-secondary p-3 rounded mt-1 font-mono text-xs space-y-1 max-h-32 overflow-y-auto">
              <div v-for="(value, key) in log.properties" :key="key" class="flex gap-2">
                <span class="text-accent">{{ key }}:</span>
                <span class="text-text-primary">{{ JSON.stringify(value).slice(0, 80) }}</span>
              </div>
            </div>
          </div>

          <!-- Spans hierarchy (placeholder — would be fetched by traceId) -->
          <div>
            <span class="font-semibold text-text-secondary block text-xs uppercase">Spans do Trace</span>
            <div class="text-text-muted text-sm mt-1 text-center py-4">
              <Icon name="Loader" :size="16" class="inline animate-spin mr-2" />
              Carregando spans...
            </div>
          </div>
        </div>
      </div>
    </div>
  </Teleport>
</template>
