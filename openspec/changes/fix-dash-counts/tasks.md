# Tasks

## 1. Backend: Add lastSyncAt to dashboard summary

- [ ] 1.1 Adicionar campo `lastSyncAt` ao response de `GET /api/dashboard/summary` no DashboardEndpoints.cs usando scanJobs.GetLatestAsync() — verificar: response JSON inclui lastSyncAt em formato ISO 8601

## 2. Backend: Create POST /api/dashboard/refresh endpoint

- [ ] 2.1 Criar endpoint `POST /api/dashboard/refresh` que executa CatalogSyncUseCase.RunAsync() e retorna jobId — verificar: endpoint retorna 202 Accepted com jobId
- [ ] 2.2 Expor jobId no response do refresh para frontend acompanhar progresso — verificar: response contém jobId

## 3. Frontend: Display lastSyncAt and add Sync Now button

- [ ] 3.1 Adicionar exibição de lastSyncAt no card de processamento do dashboard — verificar: UI mostra "Última sincronização: há X minutos" ou "Nunca sincronizado"
- [ ] 3.2 Adicionar botão "Sync Now" no dashboard com spinner durante sync — verificar: botão desabilita e mostra spinner ao clicar

## 4. Frontend: Auto-sync when data is stale

- [ ] 4.1 Implementar auto-sync ao montar dashboard se lastSyncAt for null ou > 5min — verificar: banner "Sincronizando..." aparece e contagens atualizam
- [ ] 4.2 Atualizar contagens automaticamente após sync concluído — verificar: cards de estatísticas refletem novos valores após sync

## 5. QA: Build validation

- [ ] 5.1 Rodar dotnet build e verificar que solution compila sem erros — verificar: dotnet build PlexAutoplay.slnx retorna sucesso
