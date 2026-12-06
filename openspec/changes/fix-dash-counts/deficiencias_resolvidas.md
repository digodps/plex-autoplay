# Deficiências Resolvidas — Goldfish Review

## Goldfish A (Arquitetura)

### 1. CRITICAL — Auto-sync sem mecanismo de concorrência
**Aceito.** Resolvido:
- `POST /api/dashboard/refresh` é 100% assíncrono (202 Accepted imediato)
- Se job já rodando, retorna mesmo jobId (ignora duplicação)
- CatalogSyncUseCase já usa CancellationToken

### 2. CRITICAL — Endpoint refresh ambíguo (blocking vs async)
**Aceito.** Resolvido no design:
- Documento atualizado: retorna 202 Accepted com jobId IMEDIATAMENTE
- Frontend polls `/api/sync/jobs/{jobId}` para acompanhar progresso

### 3. WARNING — MarkerSyncUseCase sem critério de disparo
**Aceito.** Resolvido:
- Refresh NÃO executa MarkerSyncUseCase
- Marker sync é executado automaticamente pelo UnifiedSyncUseCase

### 4. WARNING — lastSyncAt sem atomicidade
**Rejeitado.** O `scanJobs` repository já persiste timestamps via `UpdatedAt`. `lastSyncAt` é lido do job completed existente — sem update separado.

### 5. WARNING — Sem validação de parâmetros
**Aceito.** Endpoint executa para todas bibliotecas "show" (padrão existente do `POST /api/sync/run`). Dashboard mostra progresso via polling.

## Goldfish S (SOLID)

### 1. Violação SRP — endpoint executa use-case diretamente
**Rejeitado.** Padrão existente da codebase: todas as minimal APIs invocam use-cases diretamente (ver `SeriesEndpoints.cs`, `PlexEndpoints.cs`). Manter consistência.

### 2. Violação OCP — acoplamento concreto ao CatalogSyncUseCase
**Rejeitado.** Mesmo padrão da codebase. Mudança futura seria refatorar todas as APIs.

### 3. Contrato de API ambíguo
**Aceito.** Resolvido: response é `{ jobId: "uuid" }` no corpo do 202 Accepted.

### 4. DIP — endpoint conhece use-case de domínio
**Rejeitado.** Padrão existente em toda a codebase.

### 5. ISP — polling sem especificação
**Aceito.** `GET /api/sync/jobs/{jobId}` já existe na codebase (DashboardEndpoints.cs linha 63). Resposta já inclui `status` e `errorMessage`.

## Goldfish C (Clean Code)

### 1. CRITICAL — 202 Accepted sem endpoint de status
**Rejeitado.** Endpoint `GET /api/sync/jobs/{jobId}` já existe na codebase. Apenas referenciado no design.

### 2. WARNING — Limiar "5 minutos" hardcoded
**Aceito.** Resolvido: usar `SYNC_INTERVAL_MINUTES` do ambiente (padrão 5min) ao invés de valor hardcoded.

### 3. WARNING — Race condition summary → refresh
**Aceito.** Resolvido: UI mostra "sincronizando..." imediatamente após clicar. `lastSyncAt` é atualizado após polling detectar job completed.

### 4. WARNING — Responsabilidade fragmentada refresh ≠ marker sync
**Aceito.** Clarificado no design: refresh garante catalog sync; marker sync é executado automaticamente pelo UnifiedSyncUseCase.

### 5. CRITICAL — Ausência de error path
**Aceito.** Resolvido no design:
- Frontend detecta falha via polling do jobId (status = failed)
- Exibir mensagem de erro + botão retry
- Endpoint retorna 202 mesmo se job falhar
