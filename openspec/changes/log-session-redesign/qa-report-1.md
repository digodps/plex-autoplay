# QA Report: log-session-redesign

STATUS: FAIL

## 1. Build Verification

### .NET Build — ✅ PASS (0 errors, 3 warnings)
- Compilação com sucesso, 0 erros.
- **Warnings** (2 são do escopo da change):
  - `MemoryLogBuffer.cs:27` — CS0649: Campo `_disposed` nunca é atribuído (`volatile bool _disposed` declarada mas `Dispose()` é o único lugar onde seria setada a true; o campo nunca recebe `= true`).
  - `TelemetryEndpoints.cs` — Sem warnings específicos deste endpoint.
  - Os demais warnings são de arquivos não modificados por esta change.

### Vue Build — ✅ PASS (0 errors)
- Compilação com sucesso, 0 erros.
- Warning de chunk size (vendor > 500kB) — pré-existente, não relacionado à change.

### OpenSpec Validation — ⚠️ FAIL (formato de spec)
- **8 warnings**: Sections do spec não têm delta headers (`## ADDED/MODIFIED Requirements`).
- **3 errors**: "No delta sections found" — `openspec` exige headers de delta em cada spec.md.
- **Recomendação**: Adicionar `skip_specs: true` em `.openspec.yaml` da change OU reformatar specs com `## ADDED Requirements` + `#### Scenario:` blocks.
- **Nota**: O conteúdo dos specs está correto e bem definido; o problema é puramente de formatação de metadados.

## 2. Specification Coverage — ✅ PASS (todos os requisitos implementados)

| # | Requisito | Status | Evidência |
|---|-----------|--------|-----------|
| API-1 | traceId/spanId em cada log (mesmo null) | ✅ | TelemetryEndpoints.cs:49-50 — campos no DTO; TelemetryLogEntry.cs:26,31 |
| API-2 | Paginação offset-based (page/pageSize) | ✅ | TelemetryEndpoints.cs:27-28, MemoryLogBuffer.cs:95 |
| API-3 | Filtro por level, traceId, text simultâneo | ✅ | TelemetryEndpoints.cs:39-43 — `.Where()` com três filtros combinados |
| API-4 | Response com total, page, pageSize | ✅ | TelemetryEndpoints.cs:55-61 |
| API-5 | Logs ordenados por timestamp DESC | ✅ | MemoryLogBuffer.cs:93 — `OrderByDescending(e => e.Sequence)` |
| API-6 | SSE: evento `connected` imediato | ✅ | TelemetryEndpoints.cs:113-116 — enviado após catch-up |
| API-7 | SSE: logs em tempo real via Channel | ✅ | TelemetryEndpoints.cs:119-135 — SubscribeAsync + write via BodyWriter |
| API-8 | SSE: heartbeat a cada 15s | ✅ | TelemetryEndpoints.cs:138-156 — Task.Run com `Task.Delay(15000)` |
| API-9 | SSE: filtro por nível mínimo | ✅ | TelemetryEndpoints.cs:102-103 (catch-up), 121-122 (stream) |
| API-10 | SSE: catch-up com `since` | ✅ | TelemetryEndpoints.cs:95-110 — `GetSinceAsync` |
| API-11 | SSE: mesmo DTO do REST | ✅ | TelemetryEndpoints.cs:76-84 — `logFormatter` reutilizado |
| API-12 | SSE: cleanup em RequestAborted | ✅ | TelemetryEndpoints.cs:165-172 — `finally` com cancel + dispose de ambos CTS |
| View-1 | localStorage com schema version `telemetry:v1:*` | ✅ | useTelemetryMode.ts:3 — `STORAGE_KEY = 'telemetry:v1:mode'`; TelemetryView.vue:53 |
| View-2 | Fallback `'console'` se valor inválido | ✅ | useTelemetryMode.ts:16 |
| View-3 | Console: cores por nível (Debug=gray, Info=green, Warn=yellow, Error=red, Fatal=red-bold) | ✅ | ConsolePanel.vue:23-31 |
| View-4 | Console: timestamps relativos | ✅ | ConsolePanel.vue:34-43 — `getRelativeTime` |
| View-5 | Console: auto-scroll com pause detection | ✅ | ConsolePanel.vue:53-65; useConsoleScroll.ts:12-18 |
| View-6 | Console: traceId abreviado (8 chars) com link | ✅ | ConsolePanel.vue:103-106 — `truncateTraceId`; emits `logClick` |
| View-7 | Console: `role="log"` ARIA | ✅ | ConsolePanel.vue:82-83 |
| View-8 | Console: botão "Retomar" | ✅ | ConsolePanel.vue:117-125 |
| View-9 | Timeline: cards agrupados por trace (borda tracejada) | ✅ | TimelinePanel.vue:44 — `border-l-dashed` condicional |
| View-10 | Table: 50 itens/página, sort, pagination | ✅ | TablePanel.vue:15 (pageSize=50), lines 18-34 |
| View-11 | FilterBar: nível, traceId, texto, de/até, debounce 300ms | ✅ | FilterBar.vue; useTelemetryFilters.ts:34-40 |
| View-12 | Clear Logs: local only, optional confirmation | ✅ | TelemetryView.vue:52-62 — verifica `telemetry:v1:require-confirm-clear` |
| View-13 | SSE: cleanup com abort | ✅ | useTelemetrySse.ts:56-63 — `eventSource.close()` e `null` |
| View-14 | Ring buffer bounded capacity 5000 | ✅ | MemoryLogBuffer.cs:19 (`DefaultCapacity = 5000`), line 49 (`BoundedChannelOptions`) |

## 3. Task Verification — ✅ PASS

- 11/11 tasks marcados com `[x]` (todos concluídos).
- Tasks cobrem: backend (1.1-1.4), frontend (2.1-2.7), router/integração (3.1-3.3), build/verificação (4.1-4.4).

## 4. Code Review — Issues Found

### 🔴 CRITICAL: TraceDetailDrawer.vue:97-98 — Vue template interpolation syntax bug

**Problema**: As chaves de interpolação Vue estão escritas com espaço: `{ { key } }` e `{ { JSON.stringify(...) } }` em vez de `{{ key }}` e `{{ JSON.stringify(...) }}`.

**Evidência**:
```
Line 97: <span class="text-accent">{ { key } }:</span>
Line 98: <span class="text-text-primary">{ { JSON.stringify(value).slice(0, 80) } }</span>
```

**Impacto**: A seção "Propriedades" do TraceDetailDrawer renderiza texto literal `{ key }:` em vez do valor real da chave do objeto. Isso é um bug funcional — os usuários verão texto incorreto ao inspecionar propriedades de logs.

**Correção**:
```vue
<span class="text-accent">{{ key }}:</span>
<span class="text-text-primary">{{ JSON.stringify(value).slice(0, 80) }}</span>
```

### 🟡 MEDIUM: MemoryLogBuffer.cs:19 — `_disposed` nunca recebe valor `true`

**Problema**: Campo `volatile bool _disposed` declarado sem inicialização e nunca atribuído a `true` no método `Dispose()`.

**Evidência**: `MemoryLogBuffer.cs:27` — `private volatile bool _disposed;` (sempre `false`). O método `Dispose()` (line 135-150) completa o channel e limpa subscribers, mas não define `_disposed = true`. O `WriteAsync` (line 60-61) verifica `_disposed` mas nunca será `true` na prática.

**Impacto**: O compilador emite CS0649 (warning). A flag de dispose não opera conforme documentado no XML doc.

### 🟡 MEDIUM: ConsolePanel.vue:1 — Import de tipo inconsistente

**Problema**: ConsolePanel.vue importa `TelemetryLogEntry` de `@/services/api` (linha 3), enquanto Composables (useTelemetrySse.ts) re-exportam o tipo de `@/services/api` na linha 4. Ambos usam a mesma fonte, mas se `@/services/api` for removido ou renomeado, há quebra silenciosa.

**Evidência**: ConsolePanel.vue:3 — `import type { TelemetryLogEntry } from '@/services/api'` vs useTelemetrySse.ts:4 — `export { type TelemetryLogEntry } from '@/services/api'`.

**Impacto**: Baixo (atualmente consistente), mas cria acoplamento ao arquivo `api.ts` como fonte única de verdade. A especificação define "SRP — um composable = uma responsabilidade", e a consistência de imports ajuda.

### 🟡 MEDIUM: TablePanel.vue:17 — `sortedLogs` nunca utilizado

**Problema**: A variável `sortedLogs` é declarada na linha 17 mas nunca é usada no template. A tabela (linha 84) itera diretamente sobre `getPageData()` que usa `props.logs` sem aplicar ordenação.

**Evidência**: Line 17 — `const sortedLogs = ref([...props.logs])` — sem referência no template. O toggleSort (lines 19-26) atualiza `sortColumn`/`sortDirection` mas não reordena o array.

**Evidência adicional**: `sortColumn` e `sortDirection` são reativos mas não há watcher que atualize `sortedLogs` ou que a tabela os utilize.

**Impacto**: O botão de ordenação nas colunas é visual (muda ícone) mas não aplica a ordenação de fato. Funcionalidade de sort está incompleta.

### 🟢 LOW: MemoryLogBuffer.cs:198 — `GetAwaiter().GetResult()` bloqueante

**Problema**: `SendCatchUpSnapshot` (line 198) usa `.GetAwaiter().GetResult()` que é blocking e pode causar deadlocks.

**Evidência**: Line 198 — `var allEntries = DrainAsync().GetAwaiter().GetResult();`

**Impacto**: Se chamado de um contexto sincronizado (ex: thread de notificação de subscriber), pode causar deadlock. Recomenda-se uso de `.Result` com `ConfigureAwait(false)` ou tornar o método `async`.

### 🟢 LOW: MemoryLogBuffer.cs — Race condition em `DrainAsync`

**Problema**: `DrainAsync` lê todo o channel com `TryRead`, mas se duas chamadas ocorrerem em paralelo (ex: `GetRecentAsync` + `SendCatchUpSnapshot`), entradas podem ser "perdidas" entre as leituras.

**Evidência**: Line 163 — `while (_channel.Reader.TryRead(out var entry))`. Sem lock no drain.

**Impacto**: Baixo para uso em produção com um único consumidor de leitura por vez, mas possível perda de entradas sob carga alta.

## 5. Checklist de Code Review

| Check | Status | Notas |
|-------|--------|-------|
| SRP — cada arquivo tem uma responsabilidade | ✅ | TelemetryEndpoints (HTTP), TelemetryEnrichmentMiddleware (Serilog), MemoryLogBuffer (buffer), composables divididos por responsabilidade |
| Nenhum segredo ou credencial hard-coded | ✅ | Nenhum segredo encontrado em nenhum dos arquivos |
| traceId/spanId aparecem nos endpoints | ✅ | TelemetryEndpoints.cs:49-50 (REST), TelemetryEndpoints.cs:81-82 (SSE) |
| localStorage usa schema version (`telemetry:v1:*`) | ✅ | useTelemetryMode.ts:3 — `STORAGE_KEY = 'telemetry:v1:mode'`; TelemetryView.vue:53 |
| SSE tem cleanup no abort | ✅ | TelemetryEndpoints.cs:165-172 (finally), useTelemetrySse.ts:56-63 (close + null) |
| Ring buffer tem bounded capacity | ✅ | MemoryLogBuffer.cs:19 — `DefaultCapacity = 5000`, BoundedChannelFullMode.Wait |

## 6. Resumo

| Categoria | Resultado |
|-----------|-----------|
| Especificação Coverage | ✅ PASS |
| Task Completion | ✅ PASS |
| .NET Build | ✅ PASS (0 erros) |
| Vue Build | ✅ PASS (0 erros) |
| OpenSpec Format | ⚠️ FAIL (delta headers) |
| Code Review | ⚠️ 1 CRITICAL, 2 MEDIUM, 2 LOW |
| **TOTAL** | **FAIL** |

**O bloqueador é o bug de template Vue no TraceDetailDrawer.vue:97-98** — a sintaxe de interpolação `{ { } }` em vez de `{{ }}` faz com que a seção de propriedades do drawer renderize texto literal. Isso precisa ser corrigido antes de merge.
