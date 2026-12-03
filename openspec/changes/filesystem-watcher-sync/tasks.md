# Tasks

## 1. Parser Plex — extrair Location das bibliotecas

- [x] 1.1 Adicionar `Location?[] Locations` ao `PlexDirectoryItem` no `PlexResponseParser.cs` e verificar que `ParseLibraries` extrai os paths
- [x] 1.2 Adicionar propriedade `IReadOnlyList<string> Locations` ao `PlexLibraryDto` e verificar que `ParseLibraries` popula o campo
- [ ] 1.3 Confirmar com `openspec validate --strict` que specs são respeitados

## 2. Resolver MediaRoot → Biblioteca Plex

- [x] 2.1 Criar `LibraryLocationResolver` em `Infrastructure/Services/LibraryLocationResolver.cs` com método que recebe `MediaRoots` + `PlexLibraryDto[]` e retorna `Dictionary<string, PlexLibraryDto>` mapeando path → biblioteca
- [x] 2.2 Implementar lógica de fallback: se MediaRoot é prefix de Location → mapeia; se Location é prefix de MediaRoot → mapeia
- [ ] 2.3 Registrar `LibraryLocationResolver` como singleton no DI (`ServiceCollectionExtensions.cs`)
- [ ] 2.4 Adicionar unit test para os cenários de mapeamento

## 3. MediaFileWatcherService

- [x] 3.1 Criar `MediaFileWatcherService : BackgroundService` em `Infrastructure/Media/MediaFileWatcherService.cs`
- [x] 3.2 Implementar inicialização de `FileSystemWatcher` para cada `MediaRoot` com `IncludeSubdirectories = true` e `NotifyFilter` para `FileName`, `DirectoryName`
- [x] 3.3 Implementar filtragem de extensões de vídeo (`mkv`, `mp4`, `avi`, `webm`, `mov`, `ts`, `m2ts`)
- [x] 3.4 Implementar debounce por pasta: `ConcurrentDictionary<string, (Timer, CancellationTokenSource)>`, reset em cada evento, timeout configurável via `WATCHER_DEBOUNCE_SECONDS` (default 5s)
- [x] 3.5 Implementar inferência de série/episódio do caminho: regex para S01E03, padrão numérico, fallback por pasta pai
- [x] 3.6 Implementar resolução para biblioteca Plex: usar `LibraryLocationResolver` para mapear path → biblioteca
- [x] 3.7 Implementar criação de `ScanJob` com `Trigger = "watcher"` e trace preenchido
- [ ] 3.8 Implementar método `ReloadAsync()` para recarregar watchers (usado pelo endpoint `/api/sync/watcher/reload`)
- [ ] 3.9 Registrar como `IHostedService` em `ServiceCollectionExtensions.cs`
- [x] 3.10 Adicionar logging para eventos de arquivo detectado (info), arquivo não-vídeo (debug), e inferência falha (warning)

## 4. FileSystemAwareSyncUseCase

- [x] 4.1 Criar `FileSystemAwareSyncUseCase` em `Application/UseCases/FileSystemAwareSyncUseCase.cs`
- [x] 4.2 Implementar escaneamento do disco: varrer `MediaRoots`, extrair nomes de diretórios como séries e números de temporada/episódio dos arquivos
- [x] 4.3 Implementar busca otimizada no Plex: usar `GetSeriesAsync` com `titleQuery` para buscar apenas a série necessária
- [x] 4.4 Implementar match episódio Plex ↔ disco por `ParentIndex` + `Index`
- [x] 4.5 Implementar skip se já tem marcador (`intro` ou `credits` no banco)
- [x] 4.6 Implementar detecção de marcadores via `FfmpegMarkerDetector` para episódios sem marcador
- [x] 4.7 Implementar persistência de marcadores (`MarkerRepository`)
- [ ] 4.8 Implementar modo "All" (varredura completa) e modo seletivo (biblioteca/série/episódio específico)
- [ ] 4.9 Implementar trace detalhado compatível com `ScanJob` (campos de trace existentes)
- [ ] 4.10 Adicionar unit tests para os cenários principais

## 5. Atualizar SynchronizationBackgroundService

- [x] 5.1 Remover o loop de polling por intervalo (`SyncIntervalMinutes`) do `ExecuteAsync`
- [x] 5.2 Manter `TryProcessQueuedJobAsync` para processar jobs da fila quando existirem
- [x] 5.3 O serviço deve agora apenas ficar idle até alguém enfileirar um job
- [ ] 5.4 Confirmar que o serviço inicia sem erros e processa jobs manuais/watcher normalmente

## 6. Atualizar endpoints de API

- [x] 6.1 Criar `WatcherEndpoints.cs` com `POST /api/sync/watcher/reload` (autenticado, recarrega watchers)
- [x] 6.2 Atualizar `PlexEndpoints.cs` — `POST /api/sync/run` deve usar `FileSystemAwareSyncUseCase` ao invés de `UnifiedSyncUseCase`
- [x] 6.3 Adicionar validação de autenticação ao novo endpoint
- [ ] 6.4 Confirmar que ambos endpoints retornam `jobId` compatível com frontend

## 7. Atualizar configurações

- [x] 7.1 Remover `SyncIntervalMinutes` de `AppSettingKeys`, `AppSettingsSnapshot`, `AppSettingDefaults` em `AppSettings.cs`
- [x] 7.2 Remover campo `sync_interval_minutes` do `SettingsEndpoints.cs` (GET e PUT)
- [x] 7.3 Manter compatibilidade backwards: se a chave ainda existe no DB, ignorar silenciosamente
- [x] 7.4 Atualizar `ScanJob.Trigger` para incluir `"watcher"` como valor válido

## 8. Program.cs e DI

- [x] 8.1 Registrar `LibraryLocationResolver` como singleton
- [x] 8.2 Registrar `MediaFileWatcherService` como `IHostedService`
- [x] 8.3 Registrar `FileSystemAwareSyncUseCase` como scoped/transient
- [x] 8.4 Confirmar que o build compila e o app inicia sem erros

## 9. Validação e verificação

- [x] 9.1 Confirmar que `dotnet build` compila sem warnings de novo código
- [x] 9.2 Confirmar que `openspec validate --strict` passa para todos os specs do change
- [ ] 9.3 Testar manual: adicionar arquivo de vídeo ao disco e verificar que job é criado automaticamente
- [ ] 9.4 Testar manual: botão "executar agora" via `/api/sync/run` dispara varredura completa
- [ ] 9.5 Testar manual: alterar MediaRoots e verificar que `/api/sync/watcher/reload` recarrega watchers
- [ ] 9.6 Testar: debounce funciona (criar 3 arquivos rápidos → apenas 1 job criado)
