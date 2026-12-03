# Spec Delta

## Purpose

Define sincronização filesystem-first: o sistema começa escaneando os arquivos no disco, busca apenas o necessário do Plex, e detecta marcadores (intro/credits) apenas para episódios com arquivos locais.

## ADDED Requirements

### Requirement: Varredura começa pelo filesystem
O sistema SHALL escanear os `MediaRoots` configurados, identificar todas as séries e episódios com arquivos existentes no disco, e usar esses como ponto de partida para sincronização.

#### Scenario: Scan do disco identifica séries e episódios
- **WHEN** o `FileSystemAwareSyncUseCase` é executado em modo `All`
- **THEN** o sistema varre todos os `MediaRoots`, extrai nomes de séries e números de temporada/episódio dos arquivos

#### Scenario: Apenas séries com arquivos locais são processadas
- **WHEN** uma série existe no Plex mas não tem arquivos nos `MediaRoots`
- **THEN** a série é ignorada pelo filesystem-first sync

#### Scenario: Episódios sem arquivo local são ignorados
- **WHEN** um episódio existe no Plex mas o arquivo de vídeo não foi encontrado no disco
- **THEN** o episódio é ignorado pelo filesystem-first sync

### Requirement: Busca no Plex é otimizada por título
O sistema SHALL usar o parâmetro `titleQuery` da API do Plex para buscar apenas a série necessária, ao invés de buscar todas as séries da biblioteca.

#### Scenario: Busca por título da série
- **WHEN** o sistema precisa encontrar uma série no Plex
- **THEN** ele chama `GetSeriesAsync` com o parâmetro `titleQuery` contendo o nome da série

#### Scenario: Séries com títulos semelhantes são desambiguadas
- **WHEN** múltiplas séries no Plex têm títulos semelhantes ao procurado
- **THEN** o sistema compara metadados adicionais (género, ano) ou marca como ambíguo para o usuário

### Requirement: Match episódio Plex ↔ disco por temporada/episódio
O sistema SHALL identificar o episódio correspondente no Plex comparando número de temporada e número de episódio.

#### Scenario: Match por S01E03
- **WHEN** um arquivo `S01E03.mkv` é encontrado no disco
- **THEN** o sistema busca o episódio com `ParentIndex=1` e `Index=3` na resposta Plex da série correspondente

#### Scenario: Episódio sem match no Plex
- **WHEN** um episódio é encontrado no disco mas não há episódio correspondente no Plex (por título ou número)
- **THEN** o episódio é registrado como "no Plex found" no trace e ignorado para detecção de marcadores

### Requirement: Skip se já tem marcador
O sistema SHALL verificar se o episódio já possui marcadores antes de executar ffprobe, evitando re-processamento.

#### Scenario: Episódio com intro já existe
- **WHEN** o episódio já tem marcador `intro` no banco de dados
- **THEN** o sistema pula a detecção de intro para este episódio

#### Scenario: Episódio com ambos marcadores existentes
- **WHEN** o episódio já tem marcadores `intro` e `credits` no banco de dados
- **THEN** o sistema pula toda detecção de marcadores para este episódio

### Requirement: Modo manual (executar agora) SHALL varrer tudo
O `POST /api/sync/run` com modo `All` SHALL executar varredura filesystem-first completa, não apenas o episódio afetado.

#### Scenario: Botão "executar agora" dispara varredura completa
- **WHEN** o usuário envia `POST /api/sync/run` sem especificar biblioteca/série/episódio
- **THEN** o sistema executa varredura completa de todos os `MediaRoots` (filesystem-first)

#### Scenario: Executar agora em modo seletivo
- **WHEN** o usuário envia `POST /api/sync/run` com `LibraryKey` ou `SeriesKey` específicos
- **THEN** o sistema executa varredura apenas na biblioteca/série indicada (filesystem-first)

## REMOVED Requirements

### Requirement: Sync unificado começa pelo catálogo Plex
O `UnifiedSyncUseCase` NÃO deve mais ser usado como único executor de sincronização. A ordem de busca é invertida: disco primeiro, Plex depois.

**Reason**: Começar pelo Plex gera chamadas desnecessárias para séries/episódios sem arquivos locais.

**Migration**: Substituir `UnifiedSyncUseCase` por `FileSystemAwareSyncUseCase` em `SynchronizationBackgroundService` e `PlexEndpoints`.
