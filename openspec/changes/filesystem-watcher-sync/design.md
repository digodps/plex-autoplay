# Design

## Context

O sistema atual usa `UnifiedSyncUseCase` acionado por `SynchronizationBackgroundService` com polling agendado. A cada N minutos, o serviço busca todas as séries e episódios do Plex, resolve caminhos locais, e detecta marcadores via ffprobe. Isso é ineficiente quando:
- A biblioteca do Plex é grande mas poucos arquivos estão no disco
- Episódios foram adicionados/removidos entre ciclos
- O usuário quer indexação imediata após copiar arquivos

## Goals / Non-Goals

**Goals:**
- Indexação imediata de arquivos adicionados ao disco via FileSystemWatcher
- Eliminar chamadas de API desnecessárias para séries/episódios sem arquivos
- Manter compatibilidade com o botão "executar agora" (`/api/sync/run`)
- Manter o mesmo formato de job/trace (compatível com frontend SSE)

**Non-Goals:**
- Migrar para evento-driven architecture (SignalR, Redis pub/sub, etc.)
- Suporte a NAS remoto com latência alta (apenas caminhos locais montados)
- Reindexação incremental seletiva de marcadores (intro vs credits individuais)
- Suporte a streaming de vídeo via PMS (apenas filesystem local)

## Decisions

### D1: FileSystemWatcher nativo do .NET com subdiretórios
- **Escolha**: Usar `System.IO.FileSystemWatcher` com `IncludeSubdirectories = true`
- **Racional**: A biblioteca do Plex é tipicamente hierárquica (Temporada 1/, Temporada 2/). Precisa detectar arquivos em qualquer nível. FSEvents (macOS) e inotify (Linux) suportam recursão nativamente
- **Cuidado**: Para bibliotecas com milhares de arquivos, monitorar recursivamente pode ser intensivo. O debounce por pasta mitiga o impacto de eventos em cascata
- **Alternativa considerada**: Watch apenas no primeiro nível — descartado porque episódios ficam em pastas de temporada

### D2: Debounce configurável via `WATCHER_DEBOUNCE_SECONDS`
- **Escolha**: Timer por pasta com janela configurável (padrão 5s, ajustável via env var)
- **Racional**: Downloads grandes podem gerar eventos múltiplos; 5s é suficiente para a maioria dos casos mas o usuário pode precisar ajustar (ex: cópias lentas)
- **Implementação**: `ConcurrentDictionary<string, Timer>` — um timer por pasta, resetado em cada evento
- **Alternativa considerada**: `Channel<T>` com processamento em batch — overkill para este caso; timer é mais simples e eficaz

### D3: Mapeamento MediaRoot → Biblioteca via API Plex
- **Escolha**: Extrair `Location[].path` de `GET /library/sections` e comparar com `MediaRoots` configurados
- **Implementação**: 
  1. Parser adiciona `Location?[] Locations` ao `PlexDirectoryItem` no `PlexResponseParser`
  2. `PlexLibraryDto` adiciona prop `Locations`
  3. `LibraryLocationResolver` constrói um `Dictionary<string, PlexLibraryDto>` mapeando path → biblioteca
  4. Quando o watcher detecta um arquivo, verifica qual MediaRoot ele está sob e resolve para a biblioteca Plex correspondente
- **Fallback**: Se o MediaRoot não corresponde a nenhuma Location (ex:PLEX usa caminho diferente do local), usa inferência por título da série
- **Alternativa considerada**: Mapeamento explícito nas configurações (nova setting `LIBRARY_ROOTS`) — descartado por ser redundante com a API do Plex

### D4: Manter fila de jobs existente ao invés de execução direta
- **Escolha**: O watcher enfileira um `ScanJob` (trigger="watcher") que é processado pelo `SynchronizationBackgroundService` (agora sem timer)
- **Racional**: Reusa infraestrutura de job/trace/log já existente; mantém compatibilidade com frontend SSE; debounce já natural (eventos da mesma pasta são coalescidos antes de enfileirar)
- **Alternativa considerada**: Executar sync diretamente no thread do watcher — descartado por bloquear o watcher e não ter fila de jobs

### D5: `FileSystemAwareSyncUseCase` ao invés de estender `UnifiedSyncUseCase`
- **Escolha**: Criar novo use case ao invés de modificar o existente
- **Racional**: `UnifiedSyncUseCase` é complexo (trace detalhado, cascade delete, filmes, múltiplos modos); duplicar a lógica de varredura do disco evita acoplamento e regressões
- **Nota**: `UnifiedSyncUseCase` pode ser descomissionado gradualmente

### D6: Novo endpoint `/api/sync/watcher/reload` ao invés de auto-reload
- **Escolha**: Endpoint explícito para recarregar watchers
- **Racional**: Separação de responsabilidades; o endpoint de settings já valida MediaRoots; o reload é acionado explicitamente pelo frontend após sucesso na validação
- **Alternativa considerada**: Auto-reload ao detectar mudança em settings — descartado por risco de race condition e dificuldade de testing

## Risks / Trade-offs

| Risco | Impacto | Mitigação |
|-------|---------|-----------|
| Perda de evento FileSystemWatcher em sistemas de arquivos com alta taxa de writes (ex: download direto) | Episódios não são indexados | Debounce de 5s já ajuda; o botão "executar agora" como fallback; log de advertência |
| Watcher não sobrevive a crash do processo | Eventos durante crash são perdidos | O próximo startup reinicia todos os watchers automaticamente |
| Regex de inferência falha para nomes não-padrão | Job de varredura completa é criado (mais lento) | Fallback seguro — varredura da série inteira é aceitável |
| Múltiplos watchers competindo na mesma pasta (ex: Docker volume mount) | Sincronização duplicada | Debounce por pasta isola; job na fila evita duplicação real |
| MediaRoot com milhares de arquivos e IncludeSubdirectories=true | FileSystemWatcher consome memória | Monitorar apenas o nível necessário; log de advertência se root tiver >10k arquivos |
| Caminho Plex vs caminho local incompatíveis | Mapeamento MediaRoot→Plex falha | Fallback por título da série via titleQuery da API; log de advertência |

## Migration Plan

1. **Deploy do novo código** — `MediaFileWatcherService` é registrado como `IHostedService`; `SynchronizationBackgroundService` continua rodando mas sem timer
2. **Primeiro startup** — watchers são iniciados automaticamente com `MediaRoots` existentes; se não há roots configurados, watcher é noop
3. **Atualização do parser** — `PlexResponseParser` passa a extrair `Location[].path` de cada biblioteca
4. **Resolução de caminhos** — ao detectar arquivo, o sistema verifica se o MediaRoot tem uma biblioteca Plex correspondente via `Location`
5. **Primeira execução de botão "executar agora"** — usa `FileSystemAwareSyncUseCase` (filesystem-first) ao invés de `UnifiedSyncUseCase`
6. **Remoção de SyncIntervalMinutes** — campo permanece no DB mas é ignorado; frontend para de exibir o campo
7. **Rollback** — se necessário, o `SynchronizationBackgroundService` pode ser revertido a ter o timer (fallback para polling)

## Open Questions

_Nenhuma — todas as perguntas do design anterior foram resolvidas:_
1. Debounce: padrão 5s, configurável via `WATCHER_DEBOUNCE_SECONDS`
2. Subpastas: `IncludeSubdirectories = true`
3. Mapeamento MediaRoot→Plex: via `Location[].path` da API `/library/sections`
