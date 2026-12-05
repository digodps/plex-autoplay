# Deficiências Resolvidas — log-session-redesign

## Goldfish A — Architecture Review

### [A1] Serilog sem sink de banco de dados (CRITICAL) ✅ ACEITO
- **Resolução:** Logs ficam **apenas em memória** (ring buffer). Sem persistência no banco.
- **Arquivos alterados:** `design.md`, `proposal.md`

### [A2] Serilog sem traceId/spanId enrichment (CRITICAL) ✅ ACEITO
- **Resolução:** Enrichment manual via `Activity.Current` + `LogContext.PushProperty()`. Sem pacotes adicionais.
- **Arquivos alterados:** `design.md`, `tasks.md`

### [A3] Duplicação de SSE (WARNING) ✅ ACEITO
- **Resolução:** `/api/logs/stream` permanece (compatibilidade). `/api/telemetry/logs/stream` é novo.
- **Arquivos alterados:** `proposal.md`, `design.md`

### [A4] ILogEventSink como pub/sub é anti-pattern (WARNING) ✅ ACEITO
- **Resolução:** Usar `Channel<T>` com bounded capacity em vez de ILogEventSink customizado.
- **Arquivos alterados:** `design.md`

### [A5] Confusão entre scan logs e app logs (WARNING) ✅ ACEITO
- **Resolução:** Separar claramente: `/api/logs` → scan job logs, `/api/telemetry/logs` → app logs em memória.
- **Arquivos alterados:** `proposal.md`, `design.md`

## Goldfish S — SOLID Review

### [S1] TelemetryView como God Component (CRITICAL) ✅ ACEITO
- **Resolução:** Composables: `useTelemetrySse()`, `useTelemetryFilters()`, `useConsoleScroll()`, `useTelemetryMode()`.
- **Arquivos alterados:** `design.md`, `specs/telemetry-view/spec.md`, `tasks.md`

### [S2] SqliteLogRepository viola SRP + ISP (CRITICAL) ✅ ACEITO
- **Resolução:** Substituir por `MemoryLogBuffer` com Channel<T> (ring buffer bounded).
- **Arquivos alterados:** `design.md`, `tasks.md`

### [S3] DTO inconsistente entre REST e SSE (CRITICAL) ✅ ACEITO
- **Resolução:** DTO único `TelemetryLogEntry` com campos completos para ambos endpoints.
- **Arquivos alterados:** `specs/telemetry-api/spec.md`

### [S5] OCP violado nos modos (WARNING) ✅ ACEITO
- **Resolução:** Composables resolvem o padrão. Extensibilidade via novo composable + panel component.
- **Arquivos alterados:** `design.md`

## Goldfish C — Clean Code Review

### [C1] Memory leak no ring buffer (CRITICAL) ✅ ACEITO
- **Resolução:** `Channel.CreateBounded(5000)` — circular overwrite, drop oldest.
- **Arquivos alterados:** `design.md`, `tasks.md`

### [C2] Paginação ambígua (CRITICAL) ✅ ACEITO
- **Resolução:** Manter offset-based (`page`/`pageSize`).
- **Arquivos alterados:** `specs/telemetry-api/spec.md`

### [C3] SSE sem reconexão/backpressure/bounded queue (CRITICAL) ✅ ACEITO
- **Resolução:** Bounded queue + cleanup RequestAborted + catch-up com `since`.
- **Arquivos alterados:** `design.md`, `specs/telemetry-api/spec.md`

### [C5] localStorage sem versioning (WARNING) ✅ ACEITO
- **Resolução:** Schema version `telemetry:v1:*`, fallback para cada chave.
- **Arquivos alterados:** `design.md`, `specs/telemetry-view/spec.md`
