## Problem

O dashboard exibia contagens de séries, episódios e marcadores desatualizadas porque o banco SQLite local não era sincronizado automaticamente quando os dados estavam antigos.

## Solution

### Backend
- **`GET /api/dashboard/summary`** — agora retorna `lastSyncAt` (timestamp do último sync completado)
- **`POST /api/dashboard/refresh`** — novo endpoint assíncrono que dispara `CatalogSyncUseCase` em background, retorna `202 Accepted` com `jobId`

### Frontend
- Exibe `lastSyncAt` como "Última sincronização: há X minutos" ou "Nunca sincronizado"
- Botão **"Sincronizar agora"** com spinner e tratamento de erro
- **Auto-sync** ao carregar se dados estiverem com mais de `SYNC_INTERVAL_MINUTES` (5min)
- Polling do job status para atualizar contagens automaticamente ao finalizar

## QA

**Iteração 1 — FAIL → corrigido:**
- Bug 1: `await startSync()` bloqueava a UI → removido await
- Bug 2: Banner de sync oculto por `!isStale()` → removida condição

**Iteração 2 — PASS** ✅
- Build .NET 10: 0 erros, 0 avisos
- Build frontend: 1837 modules, 0 erros

## Files Changed

| File | Lines | Change |
|------|-------|--------|
| `src/PlexAutoplay.Api/Endpoints/DashboardEndpoints.cs` | +71 | lastSyncAt no summary + novo endpoint refresh |
| `src/PlexAutoplay.Web/src/views/DashboardView.vue` | +95/-15 | lastSyncAt display, Sync Now button, auto-sync, polling |
| `src/PlexAutoplay.Web/src/composables/useApi.ts` | +2 | API.refresh() |
| `src/PlexAutoplay.Web/src/i18n/locales/*.json` | +9 por arquivo | Chaves de sync |

## Spec Coverage

- DSH-01 ✅ Dashboard exibe contagens sincronizadas do banco
- DSH-02 ✅ Timestamp do último sync no dashboard
- DSH-03 ✅ Botão "Sync Now" no dashboard
- DSH-04 ✅ Auto-sync quando dados desatualizados

## Next Steps

1. Rebuild and test container: `cd infra && docker compose up -d`
2. Acesse http://localhost:8080/dashboard e valide:
   - Contagens atualizadas após clicar "Sync Now"
   - Banner aparece durante sync
   - Auto-sync funciona em primeira execução
