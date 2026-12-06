# Spec: trace-popup — Popup de Detalhes ao Clicar em Itens do Trace

## Requirements

### TRC-POP-01: Clique em item abre popup de detalhes

Ao clicar em qualquer item da lista de trace em `TraceView.vue`, deve abrir um popup (modal) exibindo detalhes completos do episódio.

**Comportamento:**
- Clicar no card do item (`.bg-bg-secondary.rounded-lg`) abre o popup
- Cursor muda para `pointer` no hover
- O popup é um modal centralizado com `Teleport to body`, `role="dialog"`, `aria-modal="true"`
- Fechar com: botão X, ESC, ou click no backdrop

**Seções do popup:**
1. **Detalhes do Episódio**: biblioteca, série, título completo, SxE (temporada/episódio), status badge, tempo relativo
2. **Marcadores**: se houver `details` com `introStartMs`/`introEndMs` e/ou `creditsStartMs`/`creditsEndMs`, exibir timestamps e durações
3. **Detalhes do Erro**: se `status === 'error'` ou campos `error`/`errorCode` presentes, exibir código e mensagem
4. **Trace ID**: se `traceId` presente, exibir com botão copiar

**Aceitação:**
- Clicar em qualquer item da lista abre o popup correspondente
- O popup exibe os dados corretos do item clicado
- O popup fecha corretamente com ESC, botão X, ou click no backdrop
- Itens sem marcadores não exibem a seção de marcadores (ou exibem "Nenhum marcador detectado")
- Itens sem erro não exibem a seção de erro

### TRC-POP-02: Composable `useTraceItemDetail`

Deve existir um composable dedicado (`useTraceItemDetail.ts`) com as funções de parsing e formatação de detalhes de itens do trace.

**Funções:**
- `parseMarkerDetails(details: string | undefined): MarkerDetail | null` — parseia JSON de detalhes do marcador, retorna `null` se inválido
- `formatDuration(ms: number): string` — formata milissegundos para formato legível (`1m 30s`, `45.5s`, `500ms`)
- `formatTimestamp(ms: number): string` — formata milissegundos para `M:SS`

**Interface `MarkerDetail`:**
```typescript
interface MarkerDetail {
  introStartMs: number | null
  introEndMs: number | null
  creditsStartMs: number | null
  creditsEndMs: number | null
}
```

**Aceitação:**
- `parseMarkerDetails('{"introStartMs": 10000, "introEndMs": 45000}')` retorna `{ introStartMs: 10000, introEndMs: 45000, creditsStartMs: null, creditsEndMs: null }`
- `parseMarkerDetails(null)` retorna `null`
- `parseMarkerDetails('invalid json')` retorna `null`
- `formatDuration(90000)` retorna `'1m 30s'`
- `formatDuration(45500)` retorna `'45.5s'`
- `formatTimestamp(90000)` retorna `'1:30'`

### TRC-POP-03: Componente `TraceItemPopup.vue`

Componente Vue reutilizável que renderiza o popup de detalhes de itens do trace.

**Props:**
- `item: TraceEntry | null` — dados do item do trace
- `open: boolean` — visibilidade do popup

**Emits:**
- `close: []` — evento de fechamento

**Estrutura:**
- Header: título (título do episódio), botão fechar
- Body: seções 1-4 conforme TRC-POP-01
- Visual: borda arredondada, sombras, cores de tema (light/dark)
- Transição: fade in/out com `Transition name="modal-fade"`
- Scroll: `max-h-[60vh] overflow-y-auto` se conteúdo exceder viewport

**Aceitação:**
- Componente é importável e utilizável fora do `TraceView.vue`
- Popup respeita tema atual (light/dark)
- Scroll interno aparece quando conteúdo excede 60vh
- Transição de entrada/saída é suave (0.2s ease)

### TRC-POP-04: Integração em `TraceView.vue`

`TraceView.vue` deve integrar o popup e usar o composable.

**Alterações:**
- Importar `TraceItemPopup` e `useTraceItemDetail`
- Adicionar estado `selectedTraceItem` e `showTraceItemPopup`
- Adicionar `@click` nos items da timeline
- Adicionar cursor-pointer e hover visual nos items
- Renderizar `TraceItemPopup` no template
- Remover funções duplicadas (`parseMarkerDetails`, `formatMs`, `formatDurationMs`)

**Aceitação:**
- Clicar num item da timeline abre o popup com os dados corretos
- Funções duplicadas removidas de `TraceView.vue` (lógica no composable)
- Build passa sem erros de árvore de dependências
- Hover no item muda cursor para pointer e destaca o card

### TRC-POP-05: Traduções i18n

Todas as strings visíveis do popup devem ser traduzíveis.

**Chaves adicionadas:**
- `trace.popup.episodeDetails`, `trace.popup.markers`, `trace.popup.noMarkers`
- `trace.popup.errors`, `trace.popup.noError`, `trace.popup.library`
- `trace.popup.series`, `trace.popup.episode`, `trace.popup.status`
- `trace.popup.relativeTime`, `trace.popup.intro`, `trace.popup.credits`
- `trace.popup.traceId`, `trace.popup.copy`

**Aceitação:**
- Todas as 3 linguagens (pt-BR, en, es) com todas as chaves
- Strings são usadas no template via `$t('trace.popup.*')`
- Não há strings hard-coded em inglês no template ou script do popup
