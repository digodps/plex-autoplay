# Proposal

## Why

A sincronização de marcadores está extremamente lenta (minutos a horas) porque:
- Faz milhares de queries individuais ao SQLite por existência de marcadores
- Re-escreve bibliotecas e séries no banco a cada episódio (12+ vezes por série)
- Chama a API do Plex uma vez por série em vez de batch
- Processa tudo sequencialmente sem paralelismo

Cada re-sincronização recarrega dados que já foram buscados, e o `CleanupOldLogsAsync` deletava jobs ativos acidentalmente por usar `NOT IN` num subquery vazio.

## What Changes

- **Bulk marker existence cache**: Pré-carrega todos os RatingKeys com marcadores num `HashSet` (uma query) antes do loop de episódios, eliminando 2000+ queries individuais
- **Persistência una vez por série**: Bibliotecas e séries são salvas uma vez por série, não por episódio (elimina N writes redundantes)
- **Dictionary de bibliotecas**: Mapeia bibliotecas por key num `Dictionary<string, PlexLibraryDto>` uma vez, substituindo O(n) `FirstOrDefault` por O(1)
- **Batch episode fetch**: Usa `GetEpisodesAsync(sectionKey)` para buscar todos os episódios de uma biblioteca num único call Plex API, filtrando localmente
- **Parallel episode processing**: Aplica `Parallel.ForEachAsync` com concurrency limit (como `LibraryScanUseCase` já faz) para detecção de marcadores (FFmpeg é o gargalo)
- **Fix cleanup**: `CleanupOldLogsAsync` agora só deleta jobs órfãos que também são antigos (`CreatedAt < cutoff`)
- **Parallel library iteration**: Itera bibliotecas em paralelo na indexação de série
- **In-memory disk scan cache**: Cache de resultados de scan do disco durante a execução (evita re-reads redundantes)

## Capabilities

### New Capabilities
- `sync/performance`: Otimização de performance na sincronização de marcadores — bulk loads, caching in-memory, paralelismo controlado, e batch API calls

### Modified Capabilities
<!-- None — este change adiciona novas capacidades de performance sem alterar requisitos existentes de comportamento observable -->

## Impact

- **Code**: `FileSystemAwareSyncUseCase.cs`, `SqliteScanJobLogStore.cs`, `SynchronizationBackgroundService.cs`, `PlexApiClient.cs`
- **DB Schema**: Nenhuma mudança
- **API**: Nenhuma mudança — comportamento externo idêntico, apenas mais rápido
- **Dependencies**: Nenhuma nova dependência
- **Risk**: Médio — paralelismo exige cuidado com race conditions no SQLite (já configurado com WAL mode)
