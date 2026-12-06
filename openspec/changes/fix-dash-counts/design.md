## Design

### Overview

O dashboard precisa refletir dados atualizados. A solução adiciona um endpoint de refresh que dispara o catálogo sync e markers sync, e atualiza o frontend para mostrar o timestamp do último sync e permitir refresh manual.

### Architecture Decision

**Manter o padrão atual de DB-first** (dashboard lê do SQLite) mas garantir que o DB seja atualizado antes da leitura. Não mudar para Plex-first porque:
- O dashboard é uma ferramenta de monitoramento local
- Plex API pode estar offline temporariamente
- O DB é a fonte da verdade para marcadores (gerados por FFmpeg local)

### Components

#### 1. Novo endpoint: `POST /api/dashboard/refresh`

```
POST /api/dashboard/refresh
→ Executa CatalogSyncUseCase.RunAsync() para bibliotecas do tipo "show"
→ Retorna 202 Accepted com corpo: { jobId: "uuid" }
→ Se job já rodando (status=running), retorna mesmo jobId
→ Não bloqueia até sync completar
```

#### 2. Atualização de `GET /api/dashboard/summary`

Adicionar campo `lastSyncAt` ao response, usando `scanJobs.LastSyncAt` ou o timestamp do último job concluído.

```json
{
  "libraries": 3,
  "series": 52,
  "episodes": 487,
  "markers": 156,
  "activeSessions": 0,
  "lastProcessing": { ... },
  "lastSyncAt": "2026-12-06T03:52:00Z"
}
```

#### 3. Frontend: DashboardView.vue

- Exibir `lastSyncAt` como "Última sincronização: há X minutos"
- Adicionar botão "Sync Now" que chama `POST /api/dashboard/refresh`
- Mostrar spinner durante o sync
- Auto-sync ao montar se `lastSyncAt` for nulo ou > `SYNC_INTERVAL_MINUTES` min atrás
- Se sync falhar: exibir erro + botão retry

### Data Flow

```
Dashboard load → GET /api/dashboard/summary
  → Se lastSyncAt > SYNC_INTERVAL_MINUTES min ou null → POST /api/dashboard/refresh (optional auto-sync, non-blocking)
    → CatalogSyncUseCase.RunAsync() [async, returns jobId immediately]
    → Se job já rodando, retorna mesmo jobId (duplicação ignorada)
    → Marker sync é executado automaticamente pelo UnifiedSyncUseCase (não pelo refresh)
  → Frontend polls GET /api/sync/jobs/{jobId} (endpoint existente) para progresso
  → Atualiza contagens quando job conclui
  → Se job status = failed: exibir erro com mensagem + botão retry
```

### Constraints

- Sync é **assíncrono**: endpoint retorna 202 Accepted com jobId imediatamente, nunca bloqueia
- Não bloqueia a UI durante o sync
- Usa o mesmo mecanismo de jobs existentes (`scanJobs` repository)
- Se job já rodando (status=running), retorna mesmo jobId (ignora requisições duplicadas)
- Marker sync é separado: executado automaticamente pelo UnifiedSyncUseCase, não pelo refresh endpoint
- Limiar de stale data usa `SYNC_INTERVAL_MINUTES` do ambiente (padrão 5min), não valor hardcoded
- Error path: endpoint retorna 202 mesmo se job falhar; frontend detecta via polling do jobId
