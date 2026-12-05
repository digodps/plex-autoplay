# Telemetry View Spec

## Visão Geral

Sessão unificada para visualização de logs e traces do OpenTelemetry, com seletor de modo de visualização.

## Modos de Visualização

O usuário pode alternar entre 3 modos: `console`, `timeline`, `table`.
O modo selecionado **deve** persistir em `localStorage` com schema version (`telemetry:v1:mode`).
Fallback: `'console'` se valor ausente ou inválido.

### Modo Console

Comportamento idêntico ao `tail -f` de terminal Unix:

1. **Exibição**: cada log em linha monospace, com cor por nível:
   - `Debug`: cinza (#6b7280)
   - `Information`: verde (#22c55e)
   - `Warning`: amarelo (#eab308)
   - `Error`: vermelho (#ef4444)
   - `Fatal`: vermelho bold + background sutil
2. **Timestamp**: formato relativo (agora, 2s atrás, 1min atrás) ou absoluto (HH:mm:ss)
3. **Auto-scroll**: o painel rola automaticamente para novos logs **apenas se** o scroll estiver no fundo
4. **Pause**: scroll manual para cima pausa auto-scroll; botão "Retomar" aparece
5. **Trace ID**: traceId abreviado (8 chars) com ícone de link; click abre TraceDetailDrawer
6. **Clear**: botão "Limpar" limpa a view localmente (array de logs vazio)

### Modo Timeline

Visualização de cards agrupados por trace:

1. **Cards**: cada log é um card com:
   - Timestamp (HH:mm:ss)
   - Badge de nível (cor)
   - Mensagem truncada em 2 linhas
   - Trace ID clicável
   - Span ID (se disponível)
2. **Agrupamento**: logs com mesmo trace ID são agrupados visualmente (borda lateral tracejada)
3. **Scroll infinito**: carrega mais ao chegar no final
4. **Clear**: limpa a view localmente

### Modo Table

Tabela paginada estilo LogsView atual, mas com colunas traceId/spanId:

1. **Colunas**: Timestamp | Nível | Trace ID | Span ID | Mensagem (trunc)
2. **Paginação**: 50 itens por página, navegação anterior/próximo
3. **Sort**: clicável por timestamp (default desc), nível
4. **Clear**: limpa a view localmente

## Filtros

Barra de filtros unificada (acima do painel de conteúdo):

- **Nível**: dropdown (All, Debug, Information, Warning, Error, Fatal)
- **Trace ID**: input de texto (busca por prefixo)
- **Texto**: input de texto (busca na mensagem, debounce 300ms)
- **De/Até**: datetime-local (opcional)
- **Botão limpar filtros**: reseta todos os filtros

## Limpar Logs

- Botão "Limpar Logs" (ícone de vassoura/lixeira) no topo da view
- Ação **apenas limpa o array local** de logs (não chama API)
- Confirmação opcional: se `telemetry:v1:require-confirm-clear` for truthy, mostra modal
- Se não houver confirmação necessária, limpa imediatamente

## Persistência em localStorage (com schema version)

- `telemetry:v1:mode` — `'console'` | `'timeline'` | `'table'`, fallback `'console'`
- `telemetry:v1:autoFollow` — `'true'` | `'false'`, fallback `'true'`
- `telemetry:v1:require-confirm-clear` — `'true'` | `'false'`, fallback `'false'`

## Componentes

### Composables (SRP — um composable = uma responsabilidade)

- `useTelemetrySse()` — gerencia EventSource: conexão, reconexão (1-2s delay), catch-up com `since`, cleanup
- `useTelemetryFilters()` — estado de filtros, debounce 300ms na busca de texto, reset
- `useConsoleScroll()` — auto-scroll, pause detection (scroll manual para cima), botão "Retomar"
- `useTelemetryMode()` — mode state + localStorage (`telemetry:v1:mode`), fallback `'console'`

### TelemetryView.vue (raiz)
- Container: usa composables para rotear para painel correto
- Barra de filtros
- Botão Clear Logs
- Botão Reload

### ModeSelector.vue
- 3 pills: Console | Timeline | Table
- Highlight do modo atual
- Atualiza `telemetry:v1:mode` no localStorage

### ConsolePanel.vue
- Display estilo terminal com monospace
- Cores por nível (WCAG AA contrast)
- Auto-scroll com pause detection
- Timestamps relativos
- Click traceId abre TraceDetailDrawer
- `role="log"` ARIA live region

### TimelinePanel.vue
- Cards agrupados por trace (borda tracejada)
- Scroll infinito
- Badge de nível

### TablePanel.vue
- Tabela paginada (50 itens/página)
- Sort por colunas (default: timestamp DESC)
- Filtros via API

### TraceDetailDrawer.vue
- Drawer com traceId completo (copyable)
- Lista de spans com duração e status
- Hierarquia parent-child

## Acessibilidade
- Contraste mínimo WCAG AA para todas as cores de nível
- Navegação por teclado entre modos
- ARIA labels para botões de ação
- `role="log"` para painel console (live region)
