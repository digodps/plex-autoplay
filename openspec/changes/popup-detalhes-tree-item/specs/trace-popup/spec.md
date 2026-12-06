# Spec: trace-popup — Popup de Detalhes ao Clicar em Itens do Trace

## ADDED Requirements

### Requirement: TRC-POP-01: Clique em item abre popup de detalhes

Ao clicar em qualquer item da lista de trace em `TraceView.vue`, deve abrir um popup (modal) exibindo detalhes completos do episódio.

**Comportamento:**
- Clicar no card do item abre o popup
- Cursor muda para pointer no hover
- O popup é um modal centralizado com Teleport to body, role="dialog", aria-modal="true"
- Fechar com: botão X, ESC, ou click no backdrop

**Seções do popup:**
1. Detalhes do Episódio: biblioteca, série, título completo, SxE (temporada/episódio), status badge, tempo relativo
2. Marcadores: se houver details com introStartMs/introEndMs e/ou creditsStartMs/creditsEndMs, exibir timestamps e durações
3. Detalhes do Erro: se status === 'error' ou campos error/errorCode presentes, exibir código e mensagem
4. Trace ID: se traceId presente, exibir com botão copiar

#### Scenario 1: Clique em item normal
- **Dado** que um item do trace sem erro está visível na lista
- **Quando** o usuário clica no item
- **Então** o popup abre com seção "Detalhes do Episódio" preenchida
- **E** as seções "Marcadores" e "Erro" não aparecem

#### Scenario 2: Clique em item com erro
- **Dado** que um item com status='error' e campo error está visível
- **Quando** o usuário clica no item
- **Então** o popup abre com seção "Detalhes do Episódio" e "Detalhes do Erro"
- **E** a seção de erros exibe o errorCode e mensagem

#### Scenario 3: Item com marcadores
- **Dado** que um item com details contendo introStartMs, introEndMs, creditsStartMs, creditsEndMs
- **Quando** o usuário clica no item
- **Então** o popup mostra seção "Marcadores" com timestamps e durações
- **E** exibe "Intro: M:SS → M:SS (duração)" e "Créditos: M:SS → M:SS (duração)"

#### Scenario 4: Fechar popup com ESC
- **Dado** que o popup está aberto
- **Quando** o usuário pressiona ESC
- **Então** o popup fecha

#### Scenario 5: Fechar popup com backdrop
- **Dado** que o popup está aberto
- **Quando** o usuário clica fora do popup (backdrop)
- **Então** o popup fecha

#### Scenario 6: Trace ID com botão copiar
- **Dado** que um item com traceId está visível
- **Quando** o popup abre para esse item
- **Então** a seção "Trace ID" aparece com o código e botão copiar
- **E** clicar no botão copia o traceId para o clipboard

### Requirement: TRC-POP-02: Composable `useTraceItemDetail`

Deve existir um composable dedicado (`useTraceItemDetail.ts`) com as funções de parsing e formatação de detalhes de itens do trace.

**Funções:**
- `parseMarkerDetails(details: string | undefined | object): MarkerDetail | null`
- `formatDuration(ms: number): string`
- `formatTimestamp(ms: number): string`
- `getErrorInfo(entry: TraceEntry): { code: string, message: string } | null`

**Interface `MarkerDetail`:**
```typescript
interface MarkerDetail {
  introStartMs: number | null
  introEndMs: number | null
  creditsStartMs: number | null
  creditsEndMs: number | null
}
```

#### Scenario 1: parseMarkerDetails com JSON válido
- **Dado** details = '{"introStartMs": 10000, "introEndMs": 45000}'
- **Quando** parseMarkerDetails é chamado
- **Então** retorna { introStartMs: 10000, introEndMs: 45000, creditsStartMs: null, creditsEndMs: null }

#### Scenario 2: parseMarkerDetails com null
- **Dado** details = null
- **Quando** parseMarkerDetails é chamado
- **Então** retorna null

#### Scenario 3: parseMarkerDetails com JSON inválido
- **Dado** details = 'invalid json'
- **Quando** parseMarkerDetails é chamado
- **Então** retorna null

#### Scenario 4: formatDuration com 90000ms
- **Dado** ms = 90000
- **Quando** formatDuration é chamado
- **Então** retorna '1m 30s'

#### Scenario 5: formatTimestamp com 90000ms
- **Dado** ms = 90000
- **Quando** formatTimestamp é chamado
- **Então** retorna '1:30'

### Requirement: TRC-POP-03: Componente `TraceItemPopup.vue`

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
- Transição: fade in/out com Transition name="modal-fade"
- Scroll: max-h-[60vh] overflow-y-auto se conteúdo exceder viewport

#### Scenario 1: Popup renderiza com item válido
- **Dado** item com title='Episódio Teste' e status='processing'
- **Quando** open=true
- **Então** o header exibe "Episódio Teste"
- **E** o status badge aparece com classe correta

#### Scenario 2: Popup com item null
- **Dado** item=null
- **Quando** open=true
- **Então** o popup não é renderizado (v-if="open && item")

#### Scenario 3: Popup respeita tema
- **Dado** que o tema está configurado como dark
- **Quando** o popup abre
- **Então** as classes bg-bg-primary, text-text-primary, border-border são aplicadas

### Requirement: TRC-POP-04: Integração em `TraceView.vue`

`TraceView.vue` deve integrar o popup e usar o composable.

**Alterações:**
- Importar TraceItemPopup e useTraceItemDetail
- Adicionar estado selectedTraceItem e showTraceItemPopup
- Adicionar @click nos items da timeline
- Adicionar cursor-pointer e hover visual nos items
- Renderizar TraceItemPopup no template
- Remover funções duplicadas (parseMarkerDetails, formatMs, formatDurationMs)

#### Scenario 1: Clique em item da timeline
- **Dado** que TraceView está carregado com itens na timeline
- **Quando** o usuário clica num item
- **Então** selectedTraceItem recebe o item clicado
- **E** showTraceItemPopup fica true
- **E** o popup é renderizado

#### Scenario 2: Popup fecha e lista mantém estado
- **Dado** que o popup está aberto
- **Quando** o usuário fecha o popup
- **Então** showTraceItemPopup fica false
- **E** a lista de items permanece com hover/click funcional

### Requirement: TRC-POP-05: Traduções i18n

Todas as strings visíveis do popup devem ser traduzíveis.

**Chaves adicionadas:**
- trace.popup.episodeDetails, trace.popup.markers, trace.popup.noMarkers
- trace.popup.errors, trace.popup.library, trace.popup.series
- trace.popup.episode, trace.popup.status, trace.popup.relativeTime
- trace.popup.intro, trace.popup.credits, trace.popup.traceId, trace.popup.copy

#### Scenario 1: Todas as chaves existem nas 3 linguagens
- **Dado** pt-BR.json, en.json, es.json
- **Quando** verifico a presença de todas as chaves trace.popup.*
- **Então** cada arquivo contém as 13 chaves com tradução completa

#### Scenario 2: Nenhuma string hardcoded
- **Dado** o componente TraceItemPopup.vue
- **Quando** verifico o template e script
- **Então** nenhuma string de português aparece hardcoded
- **E** todas as strings usam $t('trace.popup.*')
