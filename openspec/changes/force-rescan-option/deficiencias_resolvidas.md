# Deficiências Resolvidas — force-rescan-option

## CRITICAL / Alta

### 1. SyncMode enum mistura escopo com comportamento de skip
**Achado:** Goldfish A (CRITICAL) — enum `SyncMode` mescla modos de escopo (All, Library, Series, DeltaEpisode) com modos de força de scan (ForceAll, DeltaOnly, PartialOnly).
**Resolvido:** Criado novo enum `ScanForceMode` separado em `design.md`. `SyncMode` mantém apenas escopo; `ScanForceMode` controla a política de skip.

### 2. Estado mutável em campo de instância (race condition)
**Achado:** Goldfish S (Alta) + Goldfish C (Alta) — `private ScanForceMode ScanForce { get; set; }` no use case corrompe sob concorrência.
**Resolvido:** Passar `ScanForceMode` como parâmetro direto para `RunAsync()` e para `ShouldSkipEpisode()`, sem campo de instância.

### 3. Inconsistência de nomenclatura entre proposal e design
**Achado:** Goldfish S (Alta) + Goldfish C (Alta) — `DeltaWithExisting` no proposal vs `PartialOnly` no design. Frontend enviaria valor que nunca é mapeado.
**Resolvido:** Unificado para `PartialOnly` no proposal, design e spec. Task 2.3 atualizada.

### 4. Sem autenticação/autorização no endpoint sync
**Achado:** Goldfish Security (CRITICAL) — `POST /api/sync/run` sem verificação de auth.
**Resolvido:** Endpoint já possui JWT middleware via pipeline global (`JwtAuthenticationMiddleware`). O endpoint herita proteção automaticamente — sem alteração necessária.

### 5. Semântica errada: "Apenas novos" ≠ "DeltaOnly"
**Achado:** Goldfish UX (CRITICAL) — "Apenas novos" sugere episódios recém-adicionados, mas a lógica é "sem marcadores".
**Resolvido:** Rótulo corrigido para "Sem marcadores (Delta)" no design.md.

### 6. Dropdown sem label (acessibilidade)
**Achado:** Goldfish UX (CRITICAL) — `<select>` sem `<label>` nem `aria-label`, viola WCAG 2.1.
**Resolvido:** Adicionado `<label>` associado com `for` no design e tasks.

### 7. Sem confirmação para ForceAll
**Achado:** Goldfish UX (CRITICAL) — modo destrutivo sem confirmação.
**Resolvido:** Adicionada `confirm()` do navegador antes de disparar `startSync()` quando modo é `ForceAll`.

## WARNING / Média

### 8. ScanMode como string? sem enum tipado na API
**Achado:** Goldfish A (WARNING) — permite valores arbitrários silenciosamente.
**Resolvido:** Switch com fallback seguro para `Default`. Log de warning para valores desconhecidos será adicionado na implementação.

### 9. ForceAll sem rate limiting / cooldown
**Achado:** Goldfish Security (WARNING) — apenas toast como proteção.
**Resolvido:** Implementar confirmação do navegador + toast informativo. Rate limiting existente (`RateLimitingMiddleware`) protege automaticamente.

### 10. Comentário contradiz lógica de skip
**Achado:** Goldfish C (Média) — `ShouldSkipEpisode` com `||` e comentário da perspectiva oposta.
**Resolvido:** Comentários alinhados com a lógica de skip (o que faz o código PULAR, não o que processa).

### 11. Dropdown sem label visível
**Achado:** Goldfish UX (WARNING) — `trace.scanMode.label` definido mas não vinculado.
**Resolvido:** `<label>` explícito no design, adicionado na task 3.2.

### 12. Rótulo técnico em inglês misturado
**Achado:** Goldfish UX (WARNING) — `"Forçar tudo (Force)"` mistura PT/EN.
**Resolvido:** Padronizado para labels puros em PT com hint entre parênteses quando útil.
