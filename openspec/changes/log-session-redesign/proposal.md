# Proposal

## Why

A sessão de logs/traces atual é fragmentada em duas páginas (`LogsView.vue` e `TraceView.vue`) com visualizações desconexas: uma tabela estática com paginação para logs, e uma timeline de trace para sync. O sistema possui **OpenTelemetry** configurado (traces, spans, metrics) mas **nenhum endpoint expõe traces/spans para a UI** — o console exporter e o SSE de logs são ineficazes.

Os usuários precisam de uma **única sessão unificada** que:
1. Exiba os logs do Serilog com traceId/spanId do OpenTelemetry
2. Permita alternar entre **modo console** (terminal estilo `tail -f`), **modo timeline** (cards com traceId/propagação) e **modo table** (tabela paginada)
3. Tenha opção de **limpar logs** (resetar a view, não o banco)

## What Changes

- **Novo endpoint `/api/telemetry/logs`** na API: retorna logs do Serilog (ring buffer em memória, capacity 5000) com paginação offset-based (incluindo nível, mensagem, timestamp, propriedade `traceId`/`spanId` injetados via `Activity.Current`)
- **Novo endpoint `/api/telemetry/logs/stream`** (SSE): streaming em tempo real via `Channel<T>` (bounded queue 5000), com catch-up via `since` parameter e cleanup automático no abort
- **Refatoração da sessão de logs** em uma única página `TelemetryView.vue` com:
  - **Selector de modo**: `Console` (estilo terminal, `tail -f`), `Timeline` (cards com traceId/propagação), `Table` (tabela paginada)
  - **Ação "Clear Logs"**: limpa a view localmente (não apaga banco — logs são apenas em memória)
  - **Filtros unificados**: nível, traceId, texto, data
  - **Arquitetura de composables**: `useTelemetrySse()`, `useTelemetryFilters()`, `useConsoleScroll()`, `useTelemetryMode()` (SRP)
  - **Integração com OpenTelemetry**: cada log exibe `traceId` e `spanId` (injetados via `Activity.Current`), e clicks no traceId abrem detalhes do trace
- **Logs sem persistência**: logs de app ficam **apenas em memória** (ring buffer circular). O banco é mantido para scan job logs (`/api/logs`). Nova API (`/api/telemetry/logs`) é exclusiva para logs em tempo real.
- **Compatibilidade**: endpoints atuais de trace/sync permanecem; `/api/logs` permanece (scan job logs); `/logs` redireciona para `/telemetry`

## Capabilities

### New Capabilities
- `telemetry-api`: API REST + SSE expõe logs com traceId/spanId do OpenTelemetry (ring buffer em memória)
- `telemetry-view`: View unificada com seletor de modo (Console/Timeline/Table), filtros, clear logs

### Modified Capabilities
- `spa-views`: adiciona `telemetry` como nova rota principal de logs/traces, `/logs` → redirect para `/telemetry`

## Impact

- **Novos arquivos**: `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs`, `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs`, `src/PlexAutoplay.Web/src/views/TelemetryView.vue`, `src/PlexAutoplay.Web/src/components/ModeSelector.vue`, `ConsolePanel.vue`, `TimelinePanel.vue`, `TablePanel.vue`, `TraceDetailDrawer.vue`, composables
- **Arquivos modificados**: `Program.cs` (mapeamento), `router/index.ts` (rotas), `services/api.ts` (novos endpoints), i18n locales
- **Sem breaking changes**: endpoints atuais de trace/sync permanecem; `/api/logs` permanece (compatibilidade)
- **Dependências**: nenhuma nova dependência NuGet ou npm (usa Serilog + OpenTelemetry + Channel<T> já presentes)
