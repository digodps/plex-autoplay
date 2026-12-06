## Why
O dashboard exibe contagens de séries, episódios e marcadores lidas diretamente do SQLite via `SELECT COUNT(*)`. Porém essas contagens ficam desatualizadas porque o sync do catálogo roda em intervalos configuráveis (`SYNC_INTERVAL_MINUTES`) ou manualmente, e o usuário não tem visibilidade nem ação imediata para atualizar. O usuário vê números diferentes entre o dashboard e o que realmente existe no Plex.

## What Changes
- O dashboard executa **catalog sync** automático ao carregar, se o último sync foi há mais de 5 minutos ou nunca rodou
- Adiciona botão "Sync Now" explícito no dashboard com feedback visual de progresso
- Exibe timestamp do último sync bem-sucedido
- Endpoint `GET /api/dashboard/summary` já retorna `lastSyncAt` para o frontend
- Frontend usa `lastSyncAt` para decidir quando solicitar sync automático

## Impact
- `DashboardEndpoints.cs` — adiciona campo `lastSyncAt` na resposta
- `DashboardView.vue` — exibe timestamp, botão sync, auto-sync ao montar
- `CatalogSyncUseCase.cs` — já existe, será chamado via endpoint novo
- Novo endpoint: `POST /api/dashboard/refresh` — executa catalog sync + markers sync se necessário
