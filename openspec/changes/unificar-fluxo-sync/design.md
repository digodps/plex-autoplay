# Design: Unificar Fluxo de Sync

## Visão Geral

Unificar o Fluxo de Sincronização eliminando a redundância do modo `Episode` que ignora `EpisodeRatingKey`, introduzindo o modo `DeltaEpisode`, e adicionando dedup de jobs por série.

## Mudanças de Código

### 1. `FileSystemAwareSyncUseCase.cs` — Filtro de EpisodeRatingKey

**Arquivo:** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs`

**Mudança:** No loop `foreach (var diskEp in scan.EpisodePaths)` (linha ~252), adicionar filtro:

```csharp
// Novo bloco antes do processamento do episódio
if (request.Mode == SyncMode.Episode && !string.IsNullOrEmpty(request.EpisodeRatingKey))
{
    // plexEp já resolvido antes deste loop — precisa match por RatingKey
    if (plexEp.RatingKey != request.EpisodeRatingKey)
    {
        continue; // não é o episódio alvo
    }
}
```

**Lógica:**
- Antes de verificar marcadores existentes, checar se `plexEp.RatingKey` bate com `request.EpisodeRatingKey`
- Se não bater, `continue` — pular este episódio
- Isso garante que apenas o episódio alvo seja processado

**Atenção:** O `plexEp` é resolvido dentro do loop via `episodesResult.Episodes.FirstOrDefault(...)`. Preciso verificar se o `request.EpisodeRatingKey` está disponível no escopo do loop.

### 2. `FileSystemAwareSyncUseCase.cs` — Novo modo DeltaEpisode

**Arquivo:** `src/PlexAutoplay.Application/UseCases/FileSystemAwareSyncUseCase.cs`

**Mudança:** No enum `SyncMode` (linha 58):

```csharp
public enum SyncMode
{
    All,
    Library,
    Series,
    Episode,          // Alias para compatibilidade
    DeltaEpisode = 4  // Modo dedicado: processa apenas um episódio específico
}
```

Ou apenas adicionar uma propriedade/alias:

```csharp
public enum SyncMode
{
    All,
    Library,
    Series,
    DeltaEpisode
}
```

E ajustar o switch no endpoint e background service.

### 3. `PlexEndpoints.cs` — Atualizar mapeamento do modo

**Arquivo:** `src/PlexAutoplay.Api/Endpoints/PlexEndpoints.cs`

**Mudança:** Linha ~64 — adicionar `DeltaEpisode`:

```csharp
var mode = request.Mode switch
{
    "Library" when !string.IsNullOrEmpty(request.LibraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
    "Series" when !string.IsNullOrEmpty(request.SeriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
    "Episode" when !string.IsNullOrEmpty(request.EpisodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
    "DeltaEpisode" when !string.IsNullOrEmpty(request.EpisodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
    _ => FileSystemAwareSyncUseCase.SyncMode.All
};
```

### 4. `SynchronizationBackgroundService.cs` — Dedup + Atualização do mapeamento

**Arquivo:** `src/PlexAutoplay.Infrastructure/Sync/SynchronizationBackgroundService.cs`

**Mudança 1:** Mapeamento do trigger (linha ~141):

```csharp
var mode = trigger switch
{
    "watcher" => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
    "websocket" when !string.IsNullOrEmpty(episodeRatingKey) => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
    "websocket" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
    "websocket" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
    "websocket" => FileSystemAwareSyncUseCase.SyncMode.All,
    "manual" when !string.IsNullOrEmpty(seriesKey) => FileSystemAwareSyncUseCase.SyncMode.Series,
    "manual" when !string.IsNullOrEmpty(libraryKey) => FileSystemAwareSyncUseCase.SyncMode.Library,
    _ => FileSystemAwareSyncUseCase.SyncMode.All
};
```

**Mudança 2:** Dedup de jobs por série para DeltaEpisode:

```csharp
// Dedup para modo Episode/DeltaEpisode: remover jobs da mesma série
if (mode == FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode)
{
    using var scopeDedup = _serviceProvider.CreateScope();
    var scanJobsDedup = scopeDedup.ServiceProvider.GetRequiredService<IScanJobRepository>();
    
    // Remover jobs pendentes de mesma série (mesmo que fonte diferente)
    var removedCount = await scanJobsDedup.RemovePendingJobsBySeriesAsync(jobId, ...);
    if (removedCount > 0)
    {
        _logger.LogInformation("Dedup: removed {Count} pending episode jobs for series", removedCount);
    }
}
```

### 5. `IScanJobRepository.cs` — Novo método de dedup (opcional)

Se necessário um método específico, adicionar à interface e implementação SQLite.

## Diagrama de Fluxo

```
Antes:
  Full Sync → FFprobe ALL episodes
  Delta Job → FFprobe ALL episodes (redundante) ❌
  Delta Job → SKIP (marcadores já existem) ✅ (terceira vez)

Depois:
  Full Sync → FFprobe ALL episodes
  Delta Job → FFprobe ONLY target episode ✅
  Delta Job → SKIP (marcadores já existem) ✅ (segunda vez)
```

## Segurança

- Nenhuma exposição de dados sensíveis
- Filtro de episode rating key é apenas comparação de string
- Dedup de jobs é interno, não expõe dados ao usuário

## Testes

- Unit tests: verificar que `SyncMode.DeltaEpisode` filtra corretamente
- Unit tests: verificar dedup de jobs na mesma série
- Integration: simular job delta com episode rating key específico
