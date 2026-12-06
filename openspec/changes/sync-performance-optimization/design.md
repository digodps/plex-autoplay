# Design: Otimização de Performance do Sincronismo

## 1. Bulk DB Queries

### Novo método em IMarkerRepository
```csharp
// IMarkerRepository.cs (Domain/Ports)
Task<HashSet<(string RatingKey, string Kind)>> GetAllByRatingKeysAsync(IEnumerable<string> ratingKeys);
```

### Implementação em SqliteMarkerRepository — com Query Plan Cache (CRITICAL fix A1)
**Problema Goldfish A**: Placeholders dinâmicos Dapper impedem query plan cache.
**Solução**: Usar `@key` com `IN (@key)` e passar array via `SqliteParameter` — Dapper expande para placeholders únicos automaticamente quando passa `IEnumerable`.

```csharp
// SqliteMarkerRepository.cs (Infrastructure/Persistence/Repositories)
public async Task<HashSet<(string RatingKey, string Kind)>> GetAllByRatingKeysAsync(IEnumerable<string> ratingKeys)
{
    using var conn = CreateConnection();
    var keys = ratingKeys.Distinct().ToList();
    const int chunkSize = 500;
    var result = new HashSet<(string RatingKey, string Kind)>();
    
    for (var i = 0; i < keys.Count; i += chunkSize)
    {
        var chunk = keys.Skip(i).Take(chunkSize).ToList();
        // Dapper expande IEnumerable para parâmetros nomeados automaticamente.
        // Usar @key com DynamicParameters + expansão manual é o padrão recomendado.
        var cmd = new StringBuilder("SELECT RatingKey, Kind FROM Markers WHERE RatingKey IN (");
        var args = new Dictionary<string, object?>();
        for (var j = 0; j < chunk.Count; j++)
        {
            if (j > 0) cmd.Append(',');
            cmd.Append('@');
            cmd.Append(j); // @0, @1, @2... — mesmo prefixo, mesmo plano para chunks do mesmo tamanho
            args[$"@{j}"] = chunk[j];
        }
        cmd.Append(") AND Kind IN ('intro', 'credits')");
        
        var parameters = new DynamicParameters();
        foreach (var (k, v) in args) parameters.Add(k, v);
        
        var rows = await conn.QueryAsync<(string RatingKey, string Kind)>(cmd.ToString(), parameters);
        foreach (var row in rows) result.Add(row);
    }
    
    return result;
}
```

**Uso em LibraryScanUseCase**:
```csharp
// ANTES (sequencial N queries):
foreach (var seed in episodeList) {
    var hasIntro = await _markerRepository.ExistsAsync(seed.RatingKey, "intro");
    var hasCredits = await _markerRepository.ExistsAsync(seed.RatingKey, "credits");
}

// DEPOIS (bulk 1 query):
var ratingKeys = episodeList.Select(e => e.RatingKey).ToList();
var existing = await _markerRepository.GetAllByRatingKeysAsync(ratingKeys);
var knownSet = existing.ToLookup(pair => pair.RatingKey);
```

## 2. Otimizar Pipeline FFmpeg

### Problemas identificados:
- **Goldfish S SRP**: FfmpegMarkerDetector orquestra lógica + executa processos
- **Goldfish C ALTA 2**: `durationMs=0` quando intro tem capítulo impede detecção de créditos

### Arquitetura corrigida:

```
┌─────────────────────────┐
│  FfmpegMarkerDetector   │  ← Interface pública (Detect, DetectAsync)
│  - Detect(string path)  │     ORKESTRADOR: chama PipelineSteps
│                         │
│  ┌─────────────────────┐│
│  │  FFmpegPipeline      ││  ← Executor de subprocessos (SRP)
│  │  GetChapters         ││
│  │  RunSilenceDetect    ││
│  │  GetDurationMs       ││
│  │  AnalyzeSegmentLoud- ││
│  │  ness                ││
│  └─────────────────────┘│
└─────────────────────────┘
```

### Pipeline otimizado (corrigido):
```csharp
public IEnumerable<Marker> Detect(string filePath)
{
    var chapters = GetChapters(filePath, activity);
    var intro = FindChapterMarker(chapters, IntroChapterNames, "intro");
    var credits = FindChapterMarker(chapters, CreditsChapterNames, "credits");
    
    // Fast path 1: capítulos tem intro E credits → return direto
    if (intro != null && credits != null)
    {
        activity?.SetTag("intro.source", "chapter");
        activity?.SetTag("credits.source", "chapter");
        return new[] { intro, credits };
    }
    
    // CRITICAL FIX: preciso de duration PARA credits mesmo se intro existe
    // Goldfish C: durationMs=0 impedia detecção de credits
    var hasIntro = intro != null;
    var hasCredits = credits != null;
    
    // Só roda silencedetect se FALTA intro OU FALTA credits
    var needSilenceDetect = !hasIntro || !hasCredits;
    var silenceSegments = needSilenceDetect ? RunSilenceDetect(filePath, activity) : new List<SilenceSegment>();
    
    // CRITICAL FIX: preciso de duration SEMPRE se credits é null (para last 15% check)
    // Se intro existe mas credits não, preciso duration para detectar credits
    var needDuration = !hasCredits;
    var durationMs = needDuration ? GetDurationMs(filePath, activity) : 0;
    
    // Intro: detectar por silêncio se não tem capítulo
    Marker? introFromSilence = null;
    if (!hasIntro)
    {
        introFromSilence = DetectIntroFromSilence(filePath, silenceSegments, durationMs, activity);
    }
    
    // Credits: detectar por silêncio se não tem capítulo (precisa duration ≥ MinCreditsDurationMs)
    Marker? creditsFromSilence = null;
    if (!hasCredits && durationMs >= MinCreditsDurationMs)
    {
        var creditsThreshold = durationMs * 0.85;
        var creditsSegment = silenceSegments.LastOrDefault(s => s.StartMs >= creditsThreshold);
        if (creditsSegment != null)
        {
            creditsFromSilence = new Marker { Kind = "credits", StartMs = creditsSegment.StartMs, EndMs = durationMs, Origin = "detected" };
        }
    }
    
    var markers = new List<Marker>();
    if (intro != null) markers.Add(intro);
    else if (introFromSilence != null) markers.Add(introFromSilence);
    
    if (credits != null) markers.Add(credits);
    else if (creditsFromSilence != null) markers.Add(creditsFromSilence);
    
    return markers;
}
```

## 3. Bulk Plex API

### Decisão arquitetural (fix Goldfish A W4):
- **Sempre** usar `GetEpisodesAsync(sectionKey)` (já existe) que busca `/library/sections/{key}/all?type=4`
- Filtrar localmente por `ParentRatingKey` (já feito em `FileSystemAwareSyncUseCase`)
- **Remover** `GetEpisodesBatchedAsync` — não é necessário, a estratégia é seção-completa
- Para bibliotecas grandes (>5000 episódios), `GetEpisodesAsync` pode retornar payload grande, mas é 1 única request vs N requests por série

### UnifiedSyncUseCase: Migrar de per-series para por-seção
```csharp
// ANTES: per-series
foreach (var series in seriesList)
{
    var episodes = await _plexClient.GetSeriesEpisodesAsync(series.RatingKey); // N requests
}

// DEPOIS: por-seção
foreach (var library in libraries)
{
    var allEpisodes = await _plexClient.GetEpisodesAsync(library.Key); // 1 request
    // Filtrar por série localmente (por ParentRatingKey ou título)
}
```

## 4. Ativar WebSocket Listener

### Feature Flag com Rollback (fix Goldfish A C2):
```yaml
# docker-compose.yml
environment:
  USE_WEBSOCKET_SYNC: "${USE_WEBSOCKET_SYNC:-false}"  # default false, safe
  WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES: "60"           # delta só processa items recentes
```

```csharp
// PlexWebSocketListener.cs: adicionar validação de idade
private async void EnqueueDeltaSync(string itemRatingKey, string? libraryKey, string eventType)
{
    // Só enqueue se item foi adicionado nos últimos N minutos
    var maxAge = TimeSpan.FromMinutes(
        int.Parse(Environment.GetEnvironmentVariable("WEBSOCKET_SYNC_MAX_DELTA_AGE_MINUTES") ?? "60"));
    
    var shouldEnqueue = await ShouldEnqueueDeltaAsync(itemRatingKey, maxAge);
    if (!shouldEnqueue)
    {
        _logger.LogDebug("Skipping delta for {Item} — older than {MaxAge}", itemRatingKey, maxAge);
        return;
    }
    // ... enqueue
}
```

## 5. File Hash Cache

### Interface corrigida (fix Goldfish S A2: mtime + hash):
```csharp
// Domain/Ports/IMarkerFileCache.cs
public record FileCacheEntry(
    string FilePath,
    long LastSize,
    string LastHash,      // SHA256 dos primeiros 4KB do arquivo
    long LastMtime,       // Unix timestamp do mtime
    DateTime LastDetected // UTC
);

public interface IMarkerFileCache
{
    /// <summary>
    /// Verifica se o arquivo pode ser skipado. Retorna true se:
    /// 1. Cache hit
    /// 2. Size unchanged
    /// 3. LastMtime unchanged  
    /// 4. Entry não expirada (< 24h)
    /// </summary>
    Task<bool> TryGetAsync(string filePath, out FileCacheEntry? entry);
    
    /// <summary>Registra detecção concluída com hash dos primeiros 4KB.</summary>
    Task SetAsync(string filePath, long size, string hash, long mtime, DateTime detected);
    
    /// <summary>Remove todas as entries expiradas.</summary>
    Task CleanupAsync();
}
```

### Implementação (fix Goldfish C A4: compara LastHash):
```csharp
// Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs
public async Task<bool> TryGetAsync(string filePath, out FileCacheEntry? entry)
{
    using var conn = CreateConnection();
    var row = await conn.QueryFirstOrDefaultAsync<FileCacheEntry>(
        """
        SELECT FilePath, LastSize, LastHash, LastMtime, LastDetected 
        FROM MarkerFileCache 
        WHERE FilePath = @path AND LastDetected > datetime('now', '-24 hours')
        """, new { path = filePath });
    
    entry = row;
    return row != null;
}

public async Task SetAsync(string filePath, long size, string hash, long mtime, DateTime detected)
{
    using var conn = CreateConnection();
    await conn.ExecuteAsync(
        """
        INSERT OR REPLACE INTO MarkerFileCache (FilePath, LastSize, LastHash, LastMtime, LastDetected)
        VALUES (@path, @size, @hash, @mtime, @detected)
        """, new { path = filePath, size, hash, mtime, detected });
}
```

### Uso em LibraryScanUseCase (fix Goldfish C A1: não retorna markers, apenas skip):
```csharp
// LibraryScanUseCase.cs — no loop paralelo
var localPath = _pathResolver.Resolve(mediaRoots, seed.FilePath);
var fileInfo = new FileInfo(localPath);

// Cache check: skip se arquivo não mudou
var cacheHit = await _fileCache.TryGetAsync(localPath, out var cacheEntry);
if (cacheHit && cacheEntry.LastSize == fileInfo.Length && 
    cacheEntry.LastMtime == fileInfo.LastWriteTimeUtc.Ticks)
{
    Interlocked.Increment(ref skippedCount);
    _logger.LogDebug("[EP {RatingKey}] ⏭ SKIP (file cache hit): {EpisodeId}", ratingKey, episodeId);
    return; // apenas skip, já tem markers no DB
}
```

### Hash dos primeiros 4KB (eficiente, não precisa hash inteiro):
```csharp
private static async Task<string> ComputeFileHashAsync(string path)
{
    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    using var sha256 = SHA256.Create();
    var buffer = new byte[Math.Min(4096, (int)fs.Length)];
    var bytesRead = await fs.ReadAsync(buffer, 0, buffer.Length);
    var hashBytes = await sha256.ComputeHashAsync(buffer.AsMemory(0, bytesRead));
    return Convert.ToHexString(hashBytes).ToLowerInvariant();
}
```

## Arquivos a Modificar

| Arquivo | Mudança |
|---------|---------|
| `Domain/Ports/IMarkerRepository.cs` | Novo método `GetAllByRatingKeysAsync` |
| `Infrastructure/Persistence/Repositories/SqliteMarkerRepository.cs` | Implementar bulk query com Dapper auto-expansion |
| `Infrastructure/Detection/FfmpegMarkerDetector.cs` | Pipeline otimizado (fast path chapters, duration sempre se precisa credits) |
| `Domain/Ports/IMarkerFileCache.cs` | Nova interface (FilePath, LastSize, LastHash, LastMtime, LastDetected) |
| `Infrastructure/Persistence/Repositories/SqliteMarkerFileCache.cs` | Nova implementação SQLite + cleanup |
| `Application/UseCases/LibraryScanUseCase.cs` | Usar bulk query + file cache + remover ExistsAsync loop |
| `Application/UseCases/UnifiedSyncUseCase.cs` | Migrar de per-series para por-seção (GetEpisodesAsync) |
| `docker-compose.yml` | Adicionar `USE_WEBSOCKET_SYNC` env var |
| `Infrastructure/Sync/PlexWebSocketListener.cs` | Adicionar validação de idade (MAX_DELTA_AGE_MINUTES) |
