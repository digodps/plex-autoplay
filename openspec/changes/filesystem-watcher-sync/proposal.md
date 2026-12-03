# Proposal

## Why

O sistema atualmente usa polling por agendamento (`SyncIntervalMinutes`) que varre **todas** as séries e episódios do Plex a cada N minutos, mesmo quando nenhum arquivo novo foi adicionado. Isso gera chamadas de API desnecessárias, processa episódios sem arquivos locais, e não reage a mudanças em tempo real. Quando o usuário adiciona episódios ao disco, precisa esperar até o próximo ciclo agendado para eles serem indexados.

## What Changes

- **Remover** polling agendado do `SynchronizationBackgroundService` — o serviço continua processando jobs da fila, mas sem timer de intervalo
- **Adicionar** `MediaFileWatcherService` — background service que monitora os `MediaRoots` via `FileSystemWatcher`, com debounce de 5s por pasta
- **Criar** `FileSystemAwareSyncUseCase` — sincronização filesystem-first: para cada episódio detectado no disco, resolve o caminho, busca no Plex, detecta marcadores e persiste. Se o episódio já tem marcador, pula o ffprobe
- **Novo endpoint** `POST /api/sync/watcher/reload` — recarrega os watchers ao alterar `MediaRoots`
- **Alterar** `ScanJob.Trigger` para incluir `"watcher"`
- **Remover** campo `SyncIntervalMinutes` das configurações (frontend e backend)
- **"Executar agora"** (`POST /api/sync/run`) continua funcionando — enfileira job que dispara varredura completa filesystem-first

## Capabilities

### New Capabilities

- `sync/filesystem-watcher`: Serviço em background que monitora arquivos de mídia no disco, detecta mudanças com debounce, e dispara sincronização seletiva (apenas episódios afetados) para o Plex Autoplay
- `sync/filesystem-first-sync`: Modo de sincronização que começa pelo filesystem (não pelo Plex), escaneia apenas arquivos existentes, e usa title query para buscar no Plex somente o necessário

### Modified Capabilities

- `api/plex`: Novo endpoint `/api/sync/watcher/reload` e mudança no comportamento do `/api/sync/run` (filesystem-first ao invés de Plex-first)

## Impact

| Área | Mudança |
|------|---------|
| Infrastructure | Novo `MediaFileWatcherService`, remoção de polling do `SynchronizationBackgroundService` |
| Application | Novo `FileSystemAwareSyncUseCase`, remoção de `SyncIntervalMinutes` |
| Domain | Novo trigger `"watcher"` em `ScanJob` |
| Api | Novo `WatcherEndpoints`, alteração em `PlexEndpoints` |
| Config | Remoção de `SyncIntervalMinutes` das settings |
| Frontend | Remoção do campo de intervalo da UI de configurações |
| DB | Nenhuma mudança de esquema |
