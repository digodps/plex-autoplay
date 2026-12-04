# Spec Delta

## Purpose

Define performance requirements for the marker synchronization process: bulk loading, in-memory caching, parallel execution, and batch API calls — all while preserving data consistency under SQLite WAL mode.

## ADDED Requirements

### Requirement: Bulk marker existence cache

A sincronização deve pré-carregar todos os RatingKeys que já possuem marcadores de intro e credits num HashSet em memória antes de iniciar o loop de episódios, eliminando queries individuais por episódio.

#### Scenario: Bulk load markers before episode processing
- **GIVEN** uma biblioteca com 1000 episódios cadastrados
- **GIVEN** 600 episódios já possuem marcadores de intro e/ou credits
- **WHEN** o usuário inicia uma sincronização completa
- **THEN** o sistema executa exatamente UMA query ao banco para obter todos os RatingKeys com marcadores
- **THEN** o sistema armazena o resultado num `HashSet<(string RatingKey, string Kind)>` em memória
- **THEN** para cada episódio, a verificação de existência é feita contra o HashSet (O(1))
- **THEN** nenhuma query adicional ao banco é feita para verificar existência de marcadores

### Requirement: Series/library persistence once per series

Bibliotecas e séries devem ser salvas no banco de dados uma única vez por série, não por episódio.

#### Scenario: Library upserted once per sync
- **GIVEN** uma série com 12 episódios num arquivo
- **GIVEN** a biblioteca "Animes" não está no banco
- **WHEN** a sincronização processa a série
- **THEN** a biblioteca é upsertada exatamente uma vez durante o processamento da série
- **THEN** o upsert da biblioteca NÃO ocorre novamente para os outros 11 episódios

#### Scenario: Series upserted once per series
- **GIVEN** uma série não está no banco
- **WHEN** a sincronização processa seus episódios
- **THEN** a série é upsertada exatamente uma vez durante o processamento dos episódios
- **THEN** o upsert da série NÃO ocorre para cada episódio individualmente

### Requirement: Dictionary-based library lookup

A lookup de bibliotecas por key deve usar um Dictionary<string, PlexLibraryDto> construído uma vez, com busca O(1).

#### Scenario: O(1) library lookup via dictionary
- **GIVEN** 10 bibliotecas no Plex
- **WHEN** a sincronização é iniciada
- **THEN** todas as bibliotecas são carregadas num Dictionary<string, PlexLibraryDto>
- **WHEN** um episódio precisa resolver sua biblioteca
- **THEN** a lookup usa dictionary[key] comComplexidade O(1)
- **THEN** nenhum FirstOrDefault na lista é executado

### Requirement: Batch episode fetch from library section

O sistema deve usar `GetEpisodesAsync(sectionKey)` para buscar todos os episódios de uma biblioteca num único call de API Plex, filtrando localmente.

#### Scenario: Single API call per library for all episodes
- **GIVEN** uma biblioteca com 50 séries
- **GIVEN** cada série tem em média 10 episódios
- **WHEN** o sistema precisa buscar episódios
- **THEN** ele chama `GetEpisodesAsync(sectionKey)` uma vez por biblioteca
- **THEN** o sistema filtra localmente os episódios que correspondem às séries do disco
- **THEN** o total de chamadas API Plex é O(number_of_libraries) em vez de O(number_of_series)

#### Scenario: Fallback when episodes not available in section
- **GIVEN** GetEpisodesAsync falha para uma biblioteca
- **THEN** o sistema faz graceful degradation para a chamada per-series (mantém funcionalidade existente)
- **THEN** nenhuma exceção não tratada é lançada

### Requirement: Parallel episode processing

A detecção de marcadores (FFmpeg) deve ser executada em paralelo com concurrency limit configurável (padrão: `Environment.ProcessorCount`).

#### Scenario: Parallel marker detection with controlled concurrency
- **GIVEN** Environment.ProcessorCount é 4
- **WHEN** 20 episódios precisam de detecção de marcadores
- **THEN** até 4 episódios são processados em paralelo
- **THEN** a detecção de marcadores para cada episódio ocorre de forma concorrente
- **THEN** todos os episódios são eventualmente processados sem perda de dados

#### Scenario: Graceful degradation on SQLite concurrency conflict
- **GIVEN** múltiplas tarefas paralelas escrevem no SQLite simultaneamente
- **WHEN** um `SQLITE_BUSY` ou `SQLITE_LOCKED` ocorre
- **THEN** o sistema faz retry com backoff exponencial (até 3 tentativas)
- **THEN** nenhuma exceção é lançada ao chamador

### Requirement: Disk scan result caching

Resultados de scan do disco devem ser cacheados em memória durante a execução da sincronização, evitando re-leituras redundantes.

#### Scenario: In-memory disk scan cache
- **GIVEN** um disco com 75 séries
- **WHEN** a sincronização executa ScanDisk()
- **THEN** o resultado é armazenado num Dictionary<string, ScanEntry[]> em memória
- **THEN** chamadas subsequentes ao mesmo diretório retornam do cache
- **THEN** o cache é limpo automaticamente ao final da sincronização

### Requirement: Atomic cleanup with age gate

A limpeza de logs antigos deve preservar jobs ativos ou recentes que não tenham logs associados.

#### Scenario: Old logs cleanup preserves recent orphaned jobs
- **GIVEN** um job criado há 5 minutos sem registros de log
- **GIVEN** a retenção de logs é de 30 dias
- **WHEN** a limpeza de logs executa CleanupOldLogsAsync()
- **THEN** o job com 5 minutos NÃO é deletado
- **THEN** apenas jobs com CreatedAt mais antigo que o cutoff são removidos

#### Scenario: Old orphaned jobs are cleaned up
- **GIVEN** um job criado há 60 dias sem registros de log
- **WHEN** a limpeza de logs executa
- **THEN** o job é deletado
- **THEN** os logs antigos são deletados

### Requirement: Parallel library iteration

A indexação de séries por biblioteca deve processar bibliotecas em paralelo quando possível.

#### Scenario: Parallel library series indexing
- **GIVEN** 5 bibliotecas SHOW
- **WHEN** o sistema carrega o índice de séries
- **THEN** bibliotecas são processadas em paralelo com concurrency limit
- **THEN** o resultado final é um índice completo de todas as séries
