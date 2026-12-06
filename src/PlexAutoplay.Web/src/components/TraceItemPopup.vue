<script setup lang="ts">
import { computed, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import Icon from '@/components/Icon.vue'
import {
  parseMarkerDetails,
  formatDuration,
  formatTimestamp,
  getErrorInfo,
  type TraceEntry,
} from '@/composables/useTraceItemDetail'
import { getStatusBadgeClass } from '@/composables/useStatusBadge'

interface Props {
  item: TraceEntry | null
  open: boolean
}

const props = defineProps<Props>()
const emit = defineEmits<{ close: [] }>()
const { t } = useI18n()

function close() {
  emit('close')
}

function handleOverlayClick() {
  close()
}

function handleKeydown(e: KeyboardEvent) {
  if (e.key === 'Escape') close()
}

function copyTraceId(traceId: string) {
  navigator.clipboard.writeText(traceId)
}

const parsedMarkers = computed(() => props.item ? parseMarkerDetails(props.item.details) : null)
const errorInfo = computed(() => props.item ? getErrorInfo(props.item) : null)

watch(() => props.open, (val) => {
  if (val) {
    document.addEventListener('keydown', handleKeydown)
    document.body.style.overflow = 'hidden'
  } else {
    document.removeEventListener('keydown', handleKeydown)
    document.body.style.overflow = ''
  }
})
</script>

<template>
  <Teleport to="body">
    <Transition name="modal-fade">
      <div
        v-if="open && item"
        class="fixed inset-0 z-50 flex items-center justify-center"
        @click.self="handleOverlayClick"
        role="dialog"
        aria-modal="true"
        :aria-label="t('trace.popup.episodeDetails')"
      >
        <div class="fixed inset-0 bg-black/40" />
        <div class="relative bg-bg-primary rounded-xl shadow-2xl w-full max-w-xl mx-4 overflow-hidden">
          <!-- Header -->
          <div class="flex items-center justify-between p-4 border-b border-border gap-2">
            <h2 class="text-lg font-semibold text-text-primary truncate min-w-0">
              {{ item.title || item.subtitle || t('trace.popup.episodeDetails') }}
            </h2>
            <button class="btn btn-ghost btn-sm btn-square" @click="close" aria-label="Fechar">
              <Icon name="X" :size="20" />
            </button>
          </div>

          <!-- Body -->
          <div class="p-4 space-y-4 max-h-[60vh] overflow-y-auto">
            <!-- Seção: Detalhes do Episódio -->
            <div>
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="Film" :size="14" /> {{ t('trace.popup.episodeDetails') }}
              </h4>
              <div class="bg-bg-secondary rounded-lg p-3 space-y-1 text-sm">
                <div v-if="item.libraryTitle" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.library') }}:</span>
                  <span class="text-text-primary">{{ item.libraryTitle }}</span>
                </div>
                <div v-if="item.seriesTitle" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.series') }}:</span>
                  <span class="text-text-primary">{{ item.seriesTitle }}</span>
                </div>
                <div v-if="item.seasonNumber != null && item.episodeNumber != null" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.episode') }}:</span>
                  <span class="text-accent font-mono">
                    S{{ String(item.seasonNumber).padStart(2, '0') }}E{{ String(item.episodeNumber).padStart(2, '0') }}
                  </span>
                </div>
                <div class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.status') }}:</span>
                  <span class="badge" :class="getStatusBadgeClass(item.status || '')">{{ item.status }}</span>
                </div>
                <div v-if="item.relativeTime" class="flex gap-2">
                  <span class="text-text-muted">{{ t('trace.popup.relativeTime') }}:</span>
                  <span class="text-text-primary">{{ item.relativeTime }}</span>
                </div>
              </div>
            </div>

            <!-- Seção: Marcadores -->
            <div v-if="parsedMarkers">
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="ListChecks" :size="14" /> {{ t('trace.popup.markers') }}
              </h4>
              <div class="bg-bg-secondary rounded-lg p-3 space-y-2">
                <div v-if="parsedMarkers.introStartMs != null && parsedMarkers.introEndMs != null" class="flex justify-between text-sm">
                  <span class="text-text-muted">{{ t('trace.popup.intro') }}:</span>
                  <span class="text-warning font-mono text-xs">
                    {{ formatTimestamp(parsedMarkers.introStartMs) }} → {{ formatTimestamp(parsedMarkers.introEndMs) }}
                    ({{ formatDuration(parsedMarkers.introEndMs - parsedMarkers.introStartMs) }})
                  </span>
                </div>
                <div v-if="parsedMarkers.creditsStartMs != null && parsedMarkers.creditsEndMs != null" class="flex justify-between text-sm">
                  <span class="text-text-muted">{{ t('trace.popup.credits') }}:</span>
                  <span class="text-info font-mono text-xs">
                    {{ formatTimestamp(parsedMarkers.creditsStartMs) }} → {{ formatTimestamp(parsedMarkers.creditsEndMs) }}
                    ({{ formatDuration(parsedMarkers.creditsEndMs - parsedMarkers.creditsStartMs) }})
                  </span>
                </div>
                <div v-if="!parsedMarkers.introStartMs && !parsedMarkers.creditsStartMs" class="text-text-muted text-sm text-center py-2">
                  {{ t('trace.popup.noMarkers') }}
                </div>
              </div>
            </div>

            <!-- Seção: Erro -->
            <div v-if="errorInfo">
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="AlertCircle" :size="14" class="text-error" /> {{ t('trace.popup.errors') }}
              </h4>
              <div class="bg-error/10 border border-error/30 rounded-lg p-3 space-y-2">
                <div v-if="errorInfo.code" class="flex gap-2">
                  <span class="text-error font-mono text-xs">Código:</span>
                  <code class="text-error text-xs">{{ errorInfo.code }}</code>
                </div>
                <div class="font-mono text-xs text-error whitespace-pre-wrap break-all">
                  {{ errorInfo.message }}
                </div>
              </div>
            </div>

            <!-- Seção: Trace ID -->
            <div v-if="item.traceId">
              <h4 class="text-sm font-medium text-text-muted uppercase tracking-wider mb-2 flex items-center gap-2">
                <Icon name="Link" :size="14" /> {{ t('trace.popup.traceId') }}
              </h4>
              <div class="flex items-center gap-2">
                <code class="text-xs bg-bg-secondary p-2 rounded flex-1 break-all font-mono">{{ item.traceId }}</code>
                <button class="btn btn-xs btn-ghost" @click="copyTraceId(item.traceId!)" :title="t('trace.popup.copy')">
                  <Icon name="Copy" :size="14" />
                </button>
              </div>
            </div>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
