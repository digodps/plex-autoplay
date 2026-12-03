# Spec Delta

## Purpose

Permite que o sistema detecte em tempo real mudanças de arquivos de mídia no disco (criação, modificação, exclusão, renomeação) e dispare sincronização seletiva, eliminando a necessidade de polling agendado.

## ADDED Requirements

### Requirement: Watcher deve monitorar todos os MediaRoots configurados
O sistema SHALL iniciar um `FileSystemWatcher` para cada raiz de mídia configurada e acompanhar eventos de criação, modificação, exclusão e renomeação de arquivos de vídeo.

#### Scenario: Watchers iniciais ao iniciar
- **WHEN** o `MediaFileWatcherService` é iniciado
- **THEN** um `FileSystemWatcher` é criado para cada caminho na lista `MediaRoots` do `AppSettings` com `IncludeSubdirectories = true`

#### Scenario: Watchers ignoram arquivos não relacionados
- **WHEN** um arquivo que não é vídeo (extensões `mkv`, `mp4`, `avi`, `webm`, `mov`, `ts`, `m2ts`) é modificado em uma pasta monitorada
- **THEN** o watcher não gera evento de sincronização

#### Scenario: Watchers reiniciam ao alterar MediaRoots
- **WHEN** o usuário envia `POST /api/sync/watcher/reload` após alterar as configurações de `MediaRoots`
- **THEN** os watchers anteriores são parados e novos watchers são criados para o conjunto atual de raízes

### Requirement: Debounce configurável por pasta
O sistema SHALL agrupar eventos da mesma pasta em uma janela de debounce configurável (padrão 5s via `WATCHER_DEBOUNCE_SECONDS`), disparando uma única sincronização quando a janela encerrar sem novos eventos.

#### Scenario: Evento único dispara após debounce
- **WHEN** um único arquivo de vídeo é criado em uma pasta monitorada
- **THEN** a sincronização é disparada após 5 segundos (padrão) de inatividade na mesma pasta

#### Scenario: Múltiplos eventos na mesma pasta resultam em um único disparo
- **WHEN** 10 arquivos de vídeo são criados na mesma pasta dentro de 3 segundos
- **THEN** apenas uma sincronização é disparada após o debounce encerrar

#### Scenario: Debounce configurável via env var
- **WHEN** a variável de ambiente `WATCHER_DEBOUNCE_SECONDS` é definida como `10`
- **THEN** o debounce é de 10 segundos em vez de 5

#### Scenario: Eventos em pastas diferentes são independentes
- **WHEN** arquivos são criados em duas pastas diferentes simultaneamente
- **THEN** cada pasta dispara sua própria sincronização independentemente

### Requirement: Mapeamento MediaRoot → Biblioteca Plex
O sistema SHALL construir um mapa de MediaRoots para bibliotecas Plex usando o campo `Location[].path` retornado pela API `GET /library/sections`.

#### Scenario: MediaRoot coincide com Location da biblioteca
- **WHEN** o `/media/Animes` está em `MediaRoots` e a biblioteca Plex "Animes" tem `Location path="/media/Animes"`
- **THEN** o sistema mapeia `/media/Animes` → biblioteca com key correspondente

#### Scenario: MediaRoot é pai de Location da biblioteca
- **WHEN** o `/media` está em `MediaRoots` e a biblioteca Plex "Animes" tem `Location path="/media/Animes"`
- **THEN** o sistema mapeia qualquer caminho dentro de `/media` → biblioteca cuja Location é filha de `/media`

#### Scenario: MediaRoot sem biblioteca correspondente
- **WHEN** um MediaRoot não corresponde a nenhuma `Location` de biblioteca Plex
- **THEN** o sistema registra um log de aviso e usa inferência por título da série para encontrar no Plex

#### Scenario: Biblioteca com múltiplas Locations
- **WHEN** uma biblioteca Plex tem múltiplas `Location` paths
- **THEN** todas as locations são mapeadas para a mesma biblioteca

### Requirement: Inferência de série/episódio a partir do caminho
O sistema SHALL extrair números de temporada e episódio do caminho ou nome do arquivo para identificar qual episódio foi afetado.

#### Scenario: Arquivo com padrão S01E03
- **WHEN** o arquivo `S01E03 - Episodio.mkv` é criado
- **THEN** o sistema identifica Temporada 1, Episódio 3

#### Scenario: Arquivo com padrão numérico 01-03
- **WHEN** o arquivo `01 - Episodio.mkv` é criado em uma pasta de temporada 1
- **THEN** o sistema identifica Temporada 1, Episódio 1

#### Scenario: Arquivo sem padrão reconhecível
- **WHEN** um arquivo de vídeo sem padrão de temporada/episódio é criado
- **THEN** o sistema cria um job de varredura para a série inteira da pasta pai

### Requirement: Disparo de job seletivo
O sistema SHALL criar um `ScanJob` com `Trigger = "watcher"` contendo apenas a série e episódio afetado, e enfileirar para processamento pelo background service.

#### Scenario: Job de watcher enfileirado
- **WHEN** um evento de arquivo é confirmado após o debounce
- **THEN** um `ScanJob` é criado com `Status = "queued"`, `Trigger = "watcher"` e trace preenchido com série/episódio alvo

#### Scenario: Watcher não bloqueia a fila de jobs
- **WHEN** existem jobs "manual" e "scheduled" na fila além do job do watcher
- **THEN** o background service processa os jobs na ordem FIFO, independentemente do trigger

### Requirement: Exclusão de arquivo remove marcador do episódio
O sistema SHALL registrar no trace quando um episódio é removido do disco, permitindo que o backend marque o marcador como inválido.

#### Scenario: Arquivo deletado
- **WHEN** um arquivo de episódio é deletado de uma pasta monitorada
- **THEN** um job de watcher é criado com trace indicando que o episódio foi removido

## REMOVED Requirements

### Requirement: SynchronizationBackgroundService com polling por intervalo
O `SynchronizationBackgroundService` NÃO deve mais criar jobs agendados automaticamente com intervalo. O serviço continua processando jobs da fila quando existem, mas sem timer de intervalo configurável.

**Reason**: O FileSystemWatcher substitui o polling; intervalos configuráveis são desnecessários e geram trabalho redundante.

**Migration**: O campo `SyncIntervalMinutes` é removido das configurações. O serviço passa a ser idle até alguém enfileirar um job.
