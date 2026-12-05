# Design

## Arquitetura

```
┌─────────────────────────────────────────────────────────┐
│                   TelemetryView.vue (container)           │
│  ┌────────────┐ ┌───────────────┐ ┌──────────────────┐  │
│  │  Mode      │ │   FilterBar   │ │  Clear Logs      │  │
│  │  Selector  │ │ (debounce)    │ │  (local only)    │  │
│  │            │ │               │ │                  │  │
│  │ ┌──────┐   │ │ ┌──────────┐   │                  │  │
│  │ │Console│  │ │ │ Reload   │   │                  │  │
│  │ │Timeline│  │ │ └──────────┘   │                  │  │
│  │ │Table  │   │ │               │                  │  │
│  │ └──────┘   │ │               │                  │  │
│  └────────────┘ │               │                  │  │
│                 └───────────────┘                  │  │
│                                                     │  │
│  ┌─────────────────────────────────────────────────┐│  │
│  │  Console Panel (useConsoleScroll)                ││  │
│  │  ┌─────────────────────────────────────────────┐││  │
│  │  │ 2025-12-05 10:30:01 [INFO] ...              │││  │
│  │  │ 2025-12-05 10:30:02 [DEBUG] ...             │││  │
│  │  │ 2025-12-05 10:30:03 [ERROR] ...             │││  │
│  │  │ ... auto-scroll, monospace                   │││  │
│  │  └─────────────────────────────────────────────┘││  │
│  └─────────────────────────────────────────────────┘│  │
│  ┌─────────────────────────────────────────────────┐│  │
│  │  Timeline Panel                                  ││  │
│  │  ┌─── Card trace:abc123 ──────────────────────┐││  │
│  │  │ [INFO] Request handled ┃ traceId ┃ 12ms    │││  │
│  │  └─────────────────────────────────────────────┘││  │
│  │  ┌─── Card trace:abc123 ──────────────────────┐││  │
│  │  │ [DEBUG] DB query    ┃ spanId  ┃ 8ms       │││  │
│  │  └─────────────────────────────────────────────┘││  │
│  └─────────────────────────────────────────────────┘│  │
│  ┌─────────────────────────────────────────────────┐│  │
│  │  Table Panel (paginated)                         ││  │
│  │  ┌─────────────────────────────────────────────┐││  │
│  │  │ TS │ Level │ TraceId │ Msg │ Page: 1/5     │││  │
│  │  └─────────────────────────────────────────────┘││  │
│  └─────────────────────────────────────────────────┘│  │
└─────────────────────────────────────────────────────────┘
```

## Backend: Telemetry Endpoints

### `GET /api/telemetry/logs`
Retorna logs do Serilog (ring buffer em memória) com paginação offset-based (`page`/`pageSize`).
Cada log inclui traceId e spanId injetados via `Activity.Current`.

**Query params**: `level`, `traceId`, `text`, `page` (default: 1), `pageSize` (default: 50, max: 500)

**Response**:
```json
{
  "logs": [
    {
      "timestamp": "2025-12-05T10:30:01.1234567Z",
      "level": "Information",
      "message": "Request completed",
      "traceId": "abc123",
      "spanId": "def456",
      "properties": { "DurationMs": 42, "StatusCode": 200 }
    }
  ],
  "total": 150,
  "page": 1,
  "pageSize": 50
}
```

**Implementação**: `MemoryLogBuffer` — ring buffer circular com `Channel<T> bounded capacity 5000`
- `WriteAsync()` — push do Serilog → Channel
- `GetRecentAsync(page, pageSize)` — snapshot do buffer ordenado DESC
- DTO único `TelemetryLogEntry` (timestamp, level, message, traceId, spanId, properties)
- **Sem persistência no banco**: logs são apenas em memória

### `GET /api/telemetry/logs/stream` (SSE)
Streaming em tempo real de logs via SSE.

- Envia `connected` no início
- Envia logs novos via `Channel<T>` subscriber (bounded queue 5000, blocking when full)
- Heartbeat a cada 15s se nenhum log novo
- Suporta filtro por `level` via query param
- **Catch-up**: parâmetro `since` (ISO timestamp) para recuperar logs perdidos na reconexão
- **Cleanup**: remoção do subscriber em `HttpContext.RequestAborted`
- **DTO**: mesmo `TelemetryLogEntry` do REST, wrapped em `{ type: "log", data: TelemetryLogEntry }`

## Serilog Enrichment
- Usar `Activity.Current?.TraceId?.ToHexString()` e `Activity.Current?.SpanId?.ToHexString()`
- `LogContext.PushProperty()` por request via middleware/action filter
- Não usar pacotes adicionais — enrichment manual

## Frontend: TelemetryView.vue

### Arquitetura de Composables (SRP)
TelemetryView.vue é **apenas** um container que usa composables:
- `useTelemetrySse()` — gerencia EventSource, reconexão (1-2s delay), catch-up com `since`, cleanup
- `useTelemetryFilters()` — estado de filtros, debounce 300ms na busca de texto
- `useConsoleScroll()` — auto-scroll, pause detection (scroll manual para cima), botão "Retomar"
- `useTelemetryMode()` — mode state + localStorage (`telemetry:v1:mode`), fallback `'console'`

### Estado do Composable Principal
- `mode: 'console' | 'timeline' | 'table'` (persiste em `telemetry:v1:mode`)
- `logs: TelemetryLogEntry[]` (array local, bounded 5000 entries circular)
- `filters: { level?, traceId?, text?, from?, to? }`
- `autoFollow: boolean` (persiste em `telemetry:v1:autoFollow`, fallback `true`)

### Componentes internos
- `ModeSelector.vue`: pills/tabs (Console/Timeline/Table)
- `FilterBar.vue`: barra de filtros unificada com debounce
- `ConsolePanel.vue`: painel estilo terminal com monospace, cores por nível, auto-scroll
- `TimelinePanel.vue`: cards com traceId destacada, agrupados por trace
- `TablePanel.vue`: tabela paginada (reutiliza padrões existentes)
- `TraceDetailDrawer.vue`: drawer com trace details (traceId completo, spans, duração)

### Console Mode (destaque)
- Fonte monospace (Inter Mono ou JetBrains Mono)
- Cores por nível: INFO=verde, WARN=amarelo, ERROR=vermelho, DEBUG=cinza, FATAL=vermelho+bold
- Auto-scroll com "pause" ao scroll manual para cima
- Efeito de digitação suave para novos logs
- Timestamp relativo (agora, 2s atrás, 1min atrás) ou absoluto
- `role="log"` ARIA live region

### Clear Logs
- Botão "Limpar Logs" no topo da view
- Apenas limpa o array local de logs (não chama API)
- Confirmação opcional: se `telemetry:v1:require-confirm-clear` for truthy

### OpenTelemetry Integration
- traceId/spanId injetados via `Activity.Current`
- Cada log exibe `traceId` abreviado (8 chars) + ícone clicável
- Click no traceId abre `TraceDetailDrawer.vue`

## Persistência localStorage (schema version)
- `telemetry:v1:mode` — `'console'` | `'timeline'` | `'table'`, fallback `'console'`
- `telemetry:v1:autoFollow` — `'true'` | `'false'`, fallback `'true'`
- `telemetry:v1:require-confirm-clear` — `'true'` | `'false'`, fallback `'false'`

## Rutas
- `/telemetry` → `TelemetryView.vue` (nova)
- `/logs` → redirect para `/telemetry` (compatibilidade)
- `/trace` → `TraceView.vue` (mantido para sync timeline)
