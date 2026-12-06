# Deficiências Resolvidas — trace-ordering-autoscroll-status-filter

## Goldfish A — Arquitetura

### A1 (CRITICAL) — Sem contrato interface props useConsoleScroll
**Decisão: ACEITO**
- Definir `UseConsoleScrollReturn` interface exportada em `useConsoleScroll.ts`
- `TraceView.vue` e `TelemetryView.vue` importam e tipam props via interface

### A2 (CRITICAL) — Duplo ownership de estado scroll
**Decisão: ACEITO**
- `useConsoleScroll` é a fonte única de verdade
- `TimelinePanel` recebe estado do composable via props, não gerencia internamente
- `TelemetryView.vue` não toca no estado de scroll — apenas repassa ao painel

### A3 (WARNING) — Ciclo ordenação desconectado
**Decisão: ACEITO**
- `TablePanel` importa `STATUS_PRIORITY` e `orderEntries` de `useTraceOrdering`
- Ciclo: none → status → timestamp → nível (inicial com `none`, como descrito)

### A4 (WARNING) — Arquivos alterados omissos no proposal
**Decisão: ACEITO**
- `proposal.md` atualizado: `useTraceOrdering.ts` (NOVO), `useConsoleScroll.ts` (EXTEND), `useTelemetryFilters.ts` (EXTEND), `TimelinePanel.vue` (EXTEND), `TraceView.vue` (EXTEND), `TelemetryView.vue` (EXTEND), `TablePanel.vue` (EXTEND), `FilterBar.vue` (EXTEND)

### A5 (WARNING) — Filtro duplo server/client eventType
**Decisão: REJEITADO**
- Backend SSE não expõe filtro por eventType; filtro local é necessário
- SSE filtra por level, traceId, text; eventType é complemento client-side

## Goldfish S — SOLID

### S1 (ALTA) — Lógica ordenação duplicada entre TimelinePanel e TablePanel
**Decisão: ACEITO**
- `useTraceOrdering.ts` exporta `STATUS_PRIORITY` e `orderEntries` como single source of truth
- Ambos os painéis importam e reutilizam

### S2 (ALTA) — SRP violado em TelemetryView
**Decisão: ACEITO**
- Criar `useTraceFilters.ts` composable dedicado para filtrar por eventType
- `TelemetryView` apenas usa o composable — não filtra diretamente

### S3 (MÉDIA) — statusPriority silencia valores desconhecidos
**Decisão: PARCIAL**
- `STATUS_PRIORITY` recebe tipo `Record<string, number>` com valores explícitos
- Console.warn adicionado para status não mapeados (sem quebrar build)

### S4 (MÉDIA) — Baixa coesão FilterBar
**Decisão: REJEITADO**
- EventType é filtro de domínio relevante no contexto de trace/telemetria
- Não justifica separar em outro componente

### S5 (MÉDIA) — eventType sem enumeração
**Decisão: ACEITO**
- `export type EventType = 'processing' | 'detected' | 'skipped' | 'error'`
- Tipagem forte em toda a cadeia: FilterBar → useTelemetryFilters → TelemetryView → TraceView

## Goldfish C — Clean Code

### C1 (MÉDIA) — Date.parse em cada comparação do sort
**Decisão: ACEITO**
- Pré-computar timestamps: `entries.map(e => ({ ...e, _ts: Date.parse(e.timestamp || 0) }))`
- Usar `_ts` no comparador — evita criação de Date objects por comparação

### C2 (ALTA) — Fallback implícito para status desconhecido
**Decisão: PARCIAL**
- `STATUS_PRIORITY` é explicitamente tipado com valores conhecidos
- Console.warn para status não mapeados ajuda debugging

### C3 (MÉDIA) — Auto-scroll sem debounce
**Decisão: ACEITO**
- `handleScroll()` com debounce de 100ms via `setTimeout`
- Margem de tolerância configurável via parâmetro `scrollThreshold` (default 50px)

### C4 (ALTA) — Ciclo sort incompleto
**Decisão: ACEITO**
- Ciclo consistente: none → status → timestamp desc → nível asc → loop
- `TablePanel` inicia com `sortColumn: 'none'`, primeiro click ativa ordenação

### C5 (MÉDIA) — Spread shallow race condition
**Decisão: REJEITADO**
- Vue reatividade (reactive refs) já gerencia mutações
- `key` unstable é problema pré-existente não introduzido por esta change
