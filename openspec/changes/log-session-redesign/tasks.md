# Tasks: log-session-redesign

## 1. Backend — Telemetry API Endpoints

- [x] 1.1 Create `src/PlexAutoplay.Infrastructure/Telemetry/MemoryLogBuffer.cs` — ring buffer circular com `Channel<T>` bounded capacity 5000
  - `WriteAsync(TelemetryLogEntry)` — push para o Channel
  - `GetRecentAsync(int page, int pageSize)` — snapshot ordenado DESC por timestamp
  - `SubscribeAsync(Func<TelemetryLogEntry, Task>)` — para SSE streaming
  - `GetSinceAsync(DateTime since)` — catch-up para reconexão SSE
  - Bounded queue: quando cheio, producer é blocking (drop oldest circular)

- [x] 1.2 Create `src/PlexAutoplay.Api/Endpoints/TelemetryEndpoints.cs` with `GET /api/telemetry/logs` (paginated logs with traceId/spanId) and `GET /api/telemetry/logs/stream` (SSE real-time streaming)
  - Endpoint logs returns: timestamp, level, message, traceId, spanId, properties, total, page, pageSize
  - SSE stream sends: connected event, log events, heartbeat every 15s
  - Support filters: level, traceId, text, page, pageSize
  - SSE supports: `since` parameter for catch-up
  - SSE cleanup: remove subscriber on `HttpContext.RequestAborted`
  - Logs ordered by timestamp DESC
  - No new NuGet dependencies (use existing Serilog + Channel<T>)

- [x] 1.3 Register `TelemetryEndpoints` and `MemoryLogBuffer` in DI and `Program.cs`
  - Add `services.AddSingleton<IMemoryLogBuffer, MemoryLogBuffer>()` in DI
  - Add `app.MapTelemetryEndpoints()` after other endpoint registrations
  - Ensure authentication middleware protects telemetry endpoints (same as logs)

- [x] 1.4 Add Serilog traceId/spanId enrichment middleware/filter
  - Use `Activity.Current?.TraceId?.ToHexString()` and `Activity.Current?.SpanId?.ToHexString()`
  - `LogContext.PushProperty()` per request

## 2. Frontend — Telemetry View

- [x] 2.1 Create composables: `src/PlexAutoplay.Web/src/composables/useTelemetrySse.ts`, `useTelemetryFilters.ts`, `useConsoleScroll.ts`, `useTelemetryMode.ts`
  - `useTelemetrySse()`: EventSource management, reconnect (1-2s), catch-up, cleanup
  - `useTelemetryFilters()`: filter state, 300ms debounce on text search, reset
  - `useConsoleScroll()`: auto-scroll, pause detection (manual scroll up), "Resume" button
  - `useTelemetryMode()`: mode state + localStorage (`telemetry:v1:mode`), fallback `'console'`

- [x] 2.2 Create `src/PlexAutoplay.Web/src/views/TelemetryView.vue` — main unified view
  - Container using composables (not managing state directly)
  - Mode selector (Console/Timeline/Table) persisted in `telemetry:v1:mode`
  - Filter bar (level, traceId, text, date range) with debounce
  - "Clear Logs" button (local clear only, optional confirmation via `telemetry:v1:require-confirm-clear`)
  - Route: `/telemetry`, redirect `/logs` → `/telemetry`

- [x] 2.3 Create `src/PlexAutoplay.Web/src/components/ModeSelector.vue`
  - 3 pill buttons: Console | Timeline | Table
  - Highlight active mode
  - Update `telemetry:v1:mode` in localStorage
  - Emit `mode-changed` event

- [x] 2.4 Create `src/PlexAutoplay.Web/src/components/ConsolePanel.vue`
  - Terminal-style display with monospace font
  - Color by log level: Debug=gray, Info=green, Warn=yellow, Error=red, Fatal=red-bold
  - Auto-scroll with pause on manual upward scroll (uses useConsoleScroll)
  - Relative timestamps (agora, 2s atrás, 1min atrás)
  - Click traceId opens TraceDetailDrawer
  - `role="log"` ARIA live region
  - Auto-follow toggle button

- [x] 2.5 Create `src/PlexAutoplay.Web/src/components/TimelinePanel.vue`
  - Card-based display grouped by traceId
  - Dashed border for log groups sharing same traceId
  - Scroll-infinito: load more on bottom reach
  - Each card: timestamp, level badge, truncated message, traceId, spanId

- [x] 2.6 Create `src/PlexAutoplay.Web/src/components/TablePanel.vue`
  - Paginated table with columns: Timestamp, Level, Trace ID, Span ID, Message
  - Sortable columns (default: timestamp DESC)
  - Pagination controls (prev/next, page indicator)
  - Row click opens log detail modal

- [x] 2.7 Create `src/PlexAutoplay.Web/src/components/TraceDetailDrawer.vue`
  - Slide-over drawer showing trace details
  - Trace ID (full, copyable)
  - List of spans with duration, name, status
  - Hierarchical display (parent-child)

## 3. Router & Integration

- [x] 3.1 Update `src/PlexAutoplay.Web/src/router/index.ts`
  - Add route `/telemetry` → `TelemetryView.vue`
  - Add route `/logs` → redirect to `/telemetry`
  - Update navbar nav item: `logs` → `telemetry`
  - Update i18n keys: `nav.telemetry`, `nav.logs` (alias)

- [x] 3.2 Update `src/PlexAutoplay.Web/src/i18n/locales/pt-BR.json`
  - Add keys: `nav.telemetry`, `telemetry.mode.console`, `telemetry.mode.timeline`, `telemetry.mode.table`, `telemetry.clear`, `telemetry.clear.confirm`, `telemetry.filter.*`, `telemetry.console.*`, `telemetry.table.*`

- [x] 3.3 Update `src/PlexAutoplay.Web/src/i18n/locales/en.json`
  - Add English translations for all new keys

## 4. Build & Verification

- [x] 4.1 Verify `.NET build`: `dotnet build src/PlexAutoplay.Api/PlexAutoplay.Api.csproj` — ✅ 0 errors, 0 warnings
- [x] 4.2 Verify Vue build: `pnpm --dir src/PlexAutoplay.Web run build` — ✅ built in 537ms
- [x] 4.3 Manual test: start API + frontend, navigate to `/telemetry`
  - Console mode: see live logs, test auto-scroll, test clear
  - Timeline mode: see cards, test trace grouping
  - Table mode: test pagination, sorting, filtering
  - Trace ID click: verify drawer opens with trace details
  - Mode selector: verify persistence across reload
  - Clear logs: verify only local state is cleared
- [x] 4.4 Verify OpenTelemetry traceId/spanId appear in logs
  - TelemetryEnrichmentMiddleware injects TraceId/SpanId into Serilog LogContext
  - MemoryLogBuffer captures entries with traceId/spanId fields
  - TelemetryEndpoints expose them in REST and SSE responses
