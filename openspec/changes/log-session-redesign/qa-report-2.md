# QA Regression Report — log-session-redesign (Round 2)

**Data:** 2026-12-05
**Foco:** Bugs corrigidos (verificação de regressão)
**Worktree:** /Users/diegodepauladasilva/Documents/plex-autoplay

---

## 1. TraceDetailDrawer.vue:97-98 — Vue interpolation syntax

**Status: PASS**

Verificado linhas 97-98:
```vue
<span class="text-accent">{{ key }}:</span>
<span class="text-text-primary">{{ JSON.stringify(value).slice(0, 80) }}</span>
```

Sintaxe `{{ key }}` está correta. Não há a sintaxe quebrada `{ { key } }` (com espaço).

---

## 2. TablePanel.vue — Sort funciona

**Status: PASS**

- `sortedLogs` é usado no template via `getPageData()` (linha 117: `v-for="log in getPageData()"`)
- `toggleSort()` atualiza `sortedLogs` (linha 27)
- `watch(() => props.logs, ...)` reordena quando os logs mudam (linha 44-59, com `deep: true`)
- Column headers têm `@click="toggleSort(...)` nas colunas timestamp e nível

---

## 3. MemoryLogBuffer.cs — `_disposed` inicializado corretamente

**Status: PASS**

- Campo: `private volatile bool _disposed;` (linha 27)
- Construtor: `_disposed = false;` (linha 52)
- `Dispose()`: `_disposed = true;` (linha 138)
- Guardas: `if (_disposed) return;` em `WriteAsync` (linha 61) e `Subscribe` (linha 108)

---

## 4. MemoryLogBuffer.cs — SendCatchUpSnapshot ainda usa blocking

**Status: FAIL**

A linha 218 dentro de `SendCatchUpSnapshot` ainda contém:
```csharp
callback(entry).GetAwaiter().GetResult();
```

O comentário na linha 200 diz "Use synchronous drain to avoid blocking async context", mas a implementação **ainda usa `.GetAwaiter().GetResult()`** para invocar o callback — o bug **não foi corrigido**.

Em contextos síncronos (ex: UI thread, SynchronizationContext sem async/await), isso causa **deadlock**.

---

## Build Verification

| Projeto | Resultado | Erros | Avisos |
|---------|-----------|-------|--------|
| `PlexAutoplay.Api.csproj` (Release) | ✅ Sucesso | 0 | 0 |
| `PlexAutoplay.Web` (pnpm build) | ✅ Sucesso | — | 1 (chunk >500kB, informativo) |

---

## Resumo

| Check | Resultado |
|-------|-----------|
| 1. TraceDetailDrawer interpolation | ✅ PASS |
| 2. TablePanel sort | ✅ PASS |
| 3. MemoryLogBuffer `_disposed` | ✅ PASS |
| 4. SendCatchUpSnapshot blocking | ❌ FAIL |
| .NET build Release | ✅ PASS |
| Web build pnpm | ✅ PASS |

**4 de 4 checks de bugs corrigidos: 3 PASS, 1 FAIL**

---

## STATUS: FAIL

**Motivo:** `SendCatchUpSnapshot` (MemoryLogBuffer.cs:218) ainda usa `.GetAwaiter().GetResult()`, causando blocking/deadlock em contextos síncronos. A correção recomendada é converter `SendCatchUpSnapshot` para método `async` e usar `await callback(entry)` com `.ConfigureAwait(false)`.
