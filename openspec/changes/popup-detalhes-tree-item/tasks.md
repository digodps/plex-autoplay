# Tasks: popup-detalhes-tree-item

## 1. Composables (`useStatusBadge.ts` + `useTraceItemDetail.ts`)

- [x] 1.1 Create `src/PlexAutoplay.Web/src/composables/useStatusBadge.ts` com:
  - `getStatusBadgeClass(status: string): string` — exatamente a mesma função de TraceView.vue
  - `getEpisodeStatusIcon(status: string | undefined): string` — exatamente a mesma função de TraceView.vue
  - `getMarkerBadgeClass(status: string): string` — exatamente a mesma função de TraceView.vue

- [x] 1.2 Create `src/PlexAutoplay.Web/src/composables/useTraceItemDetail.ts` com:
  - `MarkerDetail` interface exportada (`introStartMs`, `introEndMs`, `creditsStartMs`, `creditsEndMs`)
  - `TraceEntry` interface exportada (campos: episodeKey, title, subtitle, libraryTitle, seriesTitle, seasonNumber, episodeNumber, status, timestamp, relativeTime, details, error, errorCode, traceId — todos opcionais)
  - `parseMarkerDetails(details: string | undefined | object): MarkerDetail | null` — trata null/undefined retornando null, trata objeto já parseado retornando como-is, trata JSON inválido retornando null, e merge com valores default (`null` para campos faltantes)
  - `formatDuration(ms: number): string` — renomeado de `formatDurationMs` de TraceView.vue
  - `formatTimestamp(ms: number): string` — renomeado de `formatMs` de TraceView.vue (mesma lógica: retorna `M:SS`)
  - `getErrorInfo(entry: TraceEntry): { code: string, message: string } | null` — retorna null se não há error/errorCode, senão retorna objeto com os campos

## 2. Componente `TraceItemPopup.vue`

- [x] 2.1 Create `src/PlexAutoplay.Web/src/components/TraceItemPopup.vue` como componente Vue SFC
- [x] 2.2 Importar `parseMarkerDetails`, `formatDuration`, `formatTimestamp`, `TraceEntry`, `getErrorInfo` de `useTraceItemDetail`
- [x] 2.3 Importar `getStatusBadgeClass` de `useStatusBadge`
- [x] 2.4 Importar `useI18n` de `vue-i18n`
- [x] 2.5 Props tipadas: `{ item: TraceEntry | null, open: boolean }` — NUNCA usar `any`
- [x] 2.6 Emit: `close: []`
- [x] 2.7 Implementar `Teleport to body` com `Transition name="modal-fade"` e backdrop click para fechar
- [x] 2.8 Acessibilidade: `role="dialog"`, `aria-modal="true"`, `aria-label`, ESC via `watch(open, ...)`, `body.style.overflow = 'hidden'` via `watch(open, ...)`
- [x] 2.9 Seção 1 — Detalhes do Episódio: biblioteca, série, título, SxE, status badge, tempo relativo — todas strings via `$t('trace.popup.*')`
- [x] 2.10 Seção 2 — Marcadores: usar `computed(() => props.item ? parseMarkerDetails(props.item.details) : null)` — NUNCA chamar parseMarkerDetails diretamente no template v-if
- [x] 2.11 Seção 3 — Erro: usar `computed(() => props.item ? getErrorInfo(props.item) : null)` — mostrar apenas se errorInfo não é null
- [x] 2.12 Seção 4 — Trace ID: código + botão copiar (via `navigator.clipboard.writeText`) — se traceId presente
- [x] 2.13 Ícones: usar `Icon` component com os nomes disponíveis (X, Copy, Film, ListChecks, Link, AlertCircle)

## 3. Integração em `TraceView.vue`

- [x] 3.1 Importar `TraceItemPopup` component
- [x] 3.2 Importar `TraceEntry` de `useTraceItemDetail`
- [x] 3.3 Adicionar estado: `selectedTraceItem = ref<TraceEntry | null>(null)`, `showTraceItemPopup = ref(false)`
- [x] 3.4 Adicionar `@click="selectedTraceItem = entry; showTraceItemPopup = true"` no item card da timeline (inline em TraceView, NÃO TimelinePanel.vue)
- [x] 3.5 Adicionar `cursor-pointer` e `hover:border-accent/50 hover:shadow-sm hover:shadow-accent/5` no item card da timeline
- [x] 3.6 Renderizar `<TraceItemPopup :item="selectedTraceItem" :open="showTraceItemPopup" @close="showTraceItemPopup = false" />` no template
- [x] 3.7 Remover funções `parseMarkerDetails`, `formatMs`, `formatDurationMs` de `TraceView.vue` (agora no composable)
- [x] 3.8 Importar e usar `getStatusBadgeClass` de `useStatusBadge` em TraceView.vue (ou manter local se já estiver usada apenas aqui)
- [x] 3.9 **NÃO REMOVER** `hasIntro`, `hasCredits`, `markerDetails`, `introDuration`, `creditsDuration` computed — eles são usados na seção superior do card trace

## 4. Traduções i18n

- [x] 4.1 Add chaves em `pt-BR.json`:
  - `trace.popup.episodeDetails` = "Detalhes do Episódio"
  - `trace.popup.markers` = "Marcadores"
  - `trace.popup.noMarkers` = "Nenhum marcador detectado"
  - `trace.popup.errors` = "Detalhes do Erro"
  - `trace.popup.library` = "Biblioteca"
  - `trace.popup.series` = "Série"
  - `trace.popup.episode` = "Episódio"
  - `trace.popup.status` = "Status"
  - `trace.popup.relativeTime` = "Tempo relativo"
  - `trace.popup.intro` = "Intro"
  - `trace.popup.credits` = "Créditos"
  - `trace.popup.traceId` = "Trace ID"
  - `trace.popup.copy` = "Copiar"

- [x] 4.2 Add chaves equivalentes em `en.json` (inglês)
- [x] 4.3 Add chaves equivalentes em `es.json` (espanhol)
- [x] 4.4 Verificar que NENHUMA string de português aparece hardcoded no template ou script de `TraceItemPopup.vue`
