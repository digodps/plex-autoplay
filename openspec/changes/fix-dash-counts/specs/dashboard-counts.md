# Spec: dashboard-counts

## Requirements

### DSH-01: Dashboard exibe contagens sincronizadas do banco

O dashboard em `DashboardView.vue` deve exibir contagens de séries, episódios e marcadores que refletem o estado atual do banco SQLite.

**Requisitos:**
- `GET /api/dashboard/summary` retorna `series`, `episodes`, `markers` como contagens do SQLite
- O frontend exibe esses valores nos cards de estatísticas
- Contagens são atualizadas após cada execução de sync (catalog sync + marker sync)

**Aceitação:**
- Após um sync completo bem-sucedido, as contagens no dashboard batem com o banco
- Se 50 séries existem no Plex e o sync rodou, `series` no dashboard é 50
- Se 500 episódios foram processados, `episodes` no dashboard é 500

### DSH-02: Timestamp do último sync no dashboard

O dashboard deve exibir quando foi a última sincronização bem-sucedida.

**Requisitos:**
- `GET /api/dashboard/summary` retorna campo `lastSyncAt` (ISO 8601) ou `null`
- Se nunca houve sync, exibir "Nunca sincronizado"
- Se houve sync, exibir "Última sincronização: há X minutos"
- `lastSyncAt` é o `updatedAt` do último job de scan com status `completed`

**Aceitação:**
- Primeiro acesso sem sync exibe "Nunca sincronizado"
- Após sync, exibe tempo relativo (ex.: "há 3 minutos")
- O timestamp é atualizado após cada sync bem-sucedido

### DSH-03: Botão "Sync Now" no dashboard

O dashboard deve fornecer um botão explícito para forçar sincronização manual.

**Requisitos:**
- Botão "Sync Now" no topo do dashboard (junto do header ou card de processamento)
- Ao clicar: chama `POST /api/dashboard/refresh`
- Durante sync: botão desabilitado + spinner
- Após sync: atualiza contagens e `lastSyncAt` automaticamente
- Em caso de erro: exibe toast de erro

**Aceitação:**
- Clique no botão inicia sync e o botão fica desabilitado com spinner
- Após conclusão, contagens são atualizadas e `lastSyncAt` é refrescado
- Erro no sync mostra mensagem de erro visível
- Botão reabilita após sucesso ou erro

### DSH-04: Auto-sync quando dados desatualizados

O dashboard deve detectar automaticamente quando os dados estão desatualizados e executar sync.

**Requisitos:**
- Ao montar o dashboard, comparar `lastSyncAt` com o tempo atual
- Se `lastSyncAt` é `null` ou > 5 minutos atrás, exibir banner "Dados desatualizados — sincronizando..."
- Executar `POST /api/dashboard/refresh` em background
- Não bloquear a UI: sync roda em background, contagens atualizam ao finalizar
- Banner some quando sync conclui

**Aceitação:**
- Se último sync foi há 10 minutos, banner aparece e sync inicia automaticamente
- Contagens são atualizadas após o sync em background
- Banner desaparece após sync concluído com sucesso
- Se sync falha, banner mostra erro e botão "Retry" aparece
