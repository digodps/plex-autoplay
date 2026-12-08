# Design: Chromaprint + Black Frame Detection

## Visão Geral

Extensão do pipeline de detecção existente com duas novas técnicas de detecção:
- **Chromaprint:** Comparação de fingerprint de áudio entre episódios da mesma temporada
- **Black Frame:** Análise de frames de vídeo (keyframes) na janela de créditos

A estrutura Clean Architecture existente é preservada:
```
Domain/Ports/          → Interfaces (IChromaprintDetector, IBlackFrameDetector)
Application/UseCases/  → ChromaprintDetectionService, BlackFrameDetectionService
Infrastructure/        → FfmpegChromaprintDetector, FfmpegBlackFrameDetector
```

## Arquitetura

```
┌─────────────────────────────────────────────────────────────────────────┐
│                          MarkerDetectionService                         │
│  (Application/UseCases)                                                 │
│                                                                         │
│  1. Tenta cap. embutidos → se tem intro+credits, retorna               │
│  2. Tenta Chromaprint (season comparison) → se tem, armazena           │
│  3. Tenta Black Frame credits → se tem, armazena                       │
│  4. Fallback: silence detection (existente)                            │
└──────────┬──────────────────────────────┬───────────────────────────────┘
           │                              │
    ┌──────▼──────────┐          ┌────────▼────────────────┐
    │Chromaprint      │          │ Black Frame             │
    │DetectionService │          │ DetectionService        │
    │                 │          │                         │
    │ - SeasonCompare │          │ - KeyframeScan          │
    │ - FingerPrintEx │          │ - SceneDetection        │
    │ - CandidateSel  │          │ - BlackFrameAnalysis    │
    └──────┬──────────┘          └────────┬────────────────┘
           │                              │
    ┌──────▼──────────┐          ┌────────▼────────────────┐
    │FfmpegChromaprint│          │FfmpegBlackFrameDetector │
    │Detector         │          │                         │
    │                 │          │ - KeyframePipe          │
    │ - Fingerprint() │          │ - MeasureFrame()        │
    │ - ComparePairs()│          │ - DetectScenes()        │
    │ - InvertedIndex │          │ - LetteringGate()       │
    └─────────────────┘          └─────────────────────────┘
```

## Componentes

### 1. IChromaprintDetector (Domain/Ports)

```csharp
public interface IChromaprintDetector
{
    /// <summary>
    /// Extrai fingerprint Chromaprint de um arquivo de vídeo.
    /// </summary>
    byte[] Fingerprint(string filePath, int sampleRate = 16000);

    /// <summary>
    /// Compara fingerprints de dois episódios e retorna regiões compartilhadas.
    /// </summary>
    IReadOnlyList<SharedRegion> CompareFingerprints(
        Guid episodeA, uint[] fingerprintA,
        Guid episodeB, uint[] fingerprintB);

    /// <summary>
    /// Verifica se o ffmpeg suport chromaprint está disponível.
    /// </summary>
    bool IsAvailable { get; }
}

public readonly record struct SharedRegion(
    Guid EpisodeId,
    long StartMs,
    long EndMs,
    long DurationMs,
    double Confidence);
```

### 2. FfmpegChromaprintDetector (Infrastructure)

**Fingerprint extraction:**
```bash
ffmpeg -i <file> -vn -sn -dn -af aresample=16000 -acodec aptx -f rawvideo -
```
O aptx codec no jellyfin-ffmpeg gera fingerprints Chromaprint no formato nativo.
Alternativa: usar `chromaprint` CLI ou `ffmpeg -af echoprint` (depende da versão).

**Comparação (índice invertido):**
```csharp
// Para cada ponto de fingerprint no episódio A
foreach (var point in fingerprintA) {
    // Buscar pontos exatos (ou com tolerância) no episódio B
    foreach (var shift in possibleShifts) {
        // Alinhar e encontrar runs contíguos
        var runs = FindContiguousRuns(fingerprintA, fingerprintB, shift);
        // Guardar o run mais longo
    }
}
```

**Parâmetros configuráveis:**
- `CHROMAPRINT_MIN_INTRO_DURATION_MS` (default: 75000)
- `CHROMAPRINT_MAX_INTRO_DURATION_MS` (default: 105000)
- `CHROMAPRINT_MAX_TIME_SKIP` (default: 5s entre runs)
- `CHROMAPRINT_BRIDGE_MIN_RUN_MS` (default: 8000)
- `CHROMAPRINT_MAX_FINGERPRINT_DIFF` (default: 4 bits)
- `CHROMAPRINT_INVERTED_INDEX_SHIFT` (default: ±100)

### 3. IBlackFrameDetector (Domain/Ports)

```csharp
public interface IBlackFrameDetector
{
    /// <summary>
    /// Analisa a janela de créditos de um episódio para detectar roll credits.
    /// </summary>
    IReadOnlyList<BlackFrameSegment> DetectCredits(
        string filePath,
        TimeSpan? creditsWindowStart = null,
        CancellationToken ct = default);

    /// <summary>
    /// Verifica se o ffmpeg suporta análise de black frame.
    /// </summary>
    bool IsAvailable { get; }
}

public readonly record struct BlackFrameSegment(
    long StartMs,
    long EndMs,
    long DurationMs,
    double BlackPercentage,
    string Kind); // "roll_credits" | "card" | "black_scene"
```

### 4. FfmpegBlackFrameDetector (Infrastructure)

**Keyframe pipe:**
```bash
ffmpeg -hide_banner -nostats -nostdin \
  -ss <credits_start> -i <file> \
  -vf "select='eq(pict_type,I)+eq(pict_type,PICT_TYPE_I)',showinfo" \
  -f null -
```

**Medição por keyframe:**
```bash
# black percentage
ffmpeg -i <file> -vf blackframe=amount=90 -f null -

# signal stats (luma, saturation)
ffmpeg -i <file> -vf signalstats=stat=std+crop+brs -f null -
```

**Pipeline:**
1. Extrair keyframes da janela de créditos
2. Medir black % + luma % + saturation de cada keyframe
3. Agrupar runs de frames pretos (>90% black)
4. Aplicar lettering gate (rejeitar se >50% dos frames têm texto)
5. Aplicar lead-in trimming (keyframes cinza-escuro antes do roll)
6. Calcular roll end (continuar enquanto frames são pretos ou roll pages)

### 5. ChromaprintDetectionService (Application/UseCases)

```csharp
public interface IChromaprintDetectionService
{
    /// <summary>
    /// Analisa uma temporada completa para intros via Chromaprint.
    /// Compara pares de episódios e retorna candidatos por episódio.
    /// </summary>
    Task<ChromaprintSeasonResult> AnalyzeSeasonAsync(
        string seasonKey,
        IReadOnlyList<EpisodeMarkerData> episodes,
        CancellationToken ct = default);

    /// <summary>
    /// Analisa um único episódio (sem comparação de temporada).
    /// Usa silence fallback se Chromaprint falhar.
    /// </summary>
    Task<ChromaprintEpisodeResult> AnalyzeEpisodeAsync(
        EpisodeMarkerData episode,
        CancellationToken ct = default);
}

public sealed record ChromaprintSeasonResult(
    IReadOnlyDictionary<Guid, Marker?> Markers,
    int EpisodesAnalyzed,
    int FingerprintsExtracted,
    IReadOnlyList<string> Errors);
```

### 6. BlackFrameDetectionService (Application/UseCases)

```csharp
public interface IBlackFrameDetectionService
{
    Task<BlackFrameResult> AnalyzeCreditsAsync(
        string filePath,
        long episodeDurationMs,
        TimeSpan? creditsWindowStart = null,
        CancellationToken ct = default);
}

public sealed record BlackFrameResult(
    bool Success,
    IReadOnlyList<BlackFrameSegment> Segments,
    string? Error,
    TimeSpan ScanDuration);
```

### 7. CreditsCandidateCombiner

```csharp
public static class CreditsCandidateCombiner
{
    /// <summary>
    /// Combina candidatos de Chromaprint e Black Frame em segmentos de créditos.
    /// Candidatos que se sobrepõem ou estão ≤20s se fundem.
    /// </summary>
    public static IReadOnlyList<Marker> Combine(
        Marker? chromaprintCredits,
        IReadOnlyList<BlackFrameSegment> blackFrameSegments,
        Marker? chapterCredits);
}
```

## Caching

### Fingerprint Cache (existente IMarkerFileCache estendido)

```csharp
public interface IMarkerFileCache
{
    // ... métodos existentes ...

    /// <summary>
    /// Armazena fingerprint Chromaprint para um episódio.
    /// </summary>
    Task StoreFingerprintAsync(string ratingKey, uint[] fingerprint, CancellationToken ct);

    /// <summary>
    /// Recupera fingerprint cacheado. Retorna null se não há cache válido.
    /// </summary>
    Task<uint[]?> GetFingerprintAsync(string ratingKey, CancellationToken ct);

    /// <summary>
    /// Invalida cache de fingerprint para um episódio.
    /// </summary>
    Task InvalidateFingerprintAsync(string ratingKey, CancellationToken ct);
}
```

**Chave do cache:** `ratingKey + SHA256(first_4kb_file)`
**TTL:** Infinito (invalidado por mudança de mtime/hash)

### Black Frame Cache

```sql
CREATE TABLE IF NOT EXISTS black_frame_cache (
    rating_key TEXT NOT NULL,
    window_start REAL NOT NULL,
    segments TEXT NOT NULL,  -- JSON serialized
    file_mtime BIGINT NOT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (rating_key, window_start)
);
```

## Configuração

### Environment Variables

```bash
# Chromaprint
CHROMAPRINT_ENABLED=true                        # Ativar/desativar
CHROMAPRINT_MIN_INTRO_DURATION_MS=75000         # Min 75s
CHROMAPRINT_MAX_INTRO_DURATION_MS=105000        # Max 105s
CHROMAPRINT_MIN_CREDITS_DURATION_MS=120000      # Min 120s
CHROMAPRINT_MAX_TIME_SKIP=5                     # Seconds
CHROMAPRINT_INVERTED_INDEX_SHIFT=100

# Black Frame
BLACK_FRAME_ENABLED=true                        # Ativar/desativar
BLACK_FRAME_THRESHOLD=28                        # Black % threshold (0-255)
BLACK_FRAME_MIN_CREDITS_DURATION_MS=120000      # Min 120s
BLACK_FRAME_MAX_CREDITS_DURATION_MS=600000      # Max 10 min
```

### Dashboard Settings

```typescript
interface ChromaprintSettings {
  enabled: boolean;
  minIntroDurationMs: number;
  maxIntroDurationMs: number;
}

interface BlackFrameSettings {
  enabled: boolean;
  threshold: number;
  minCreditsDurationMs: number;
}
```

## Integração com Pipeline Existente

```
FfmpegMarkerDetector.Detect()  (EXISTENTE)
    │
    ├─ 1. GetChapters() → FindChapterMarker()
    │   ├─ intro via capítulo? → YES → return {intro}
    │   └─ credits via capítulo? → YES → return {credits}
    │
    ├─ 2. ChromaprintDetectionService.AnalyzeEpisodeAsync()
    │   ├─ Fingerprint extracted? → YES → Compare (fallback a season)
    │   └─ Shared region found? → YES → return {intro} ou {credits}
    │
    ├─ 3. BlackFrameDetectionService.AnalyzeCreditsAsync()
    │   └─ Roll credits found? → YES → return {credits}
    │
    ├─ 4. Silence detection (EXISTENTE)
    │   ├─ Intro gaps found? → YES → AnalyzeLoudness()
    │   └─ Credits silence? → YES → return {credits}
    │
    └─ Result: combinar todos os marcadores encontrados
```

## Testes

### Unit Tests

1. `ChromaprintDetectorTests` — fingerprint extraction (mock ffmpeg output)
2. `ChromaprintComparisonTests` — inverted index + shift alignment
3. `BlackFrameDetectorTests` — frame measurement (mock keyframe data)
4. `CreditsCandidateCombinerTests` — merge logic with overlapping segments
5. `BlackFrameSceneDetectionTests` — scene grouping + lettering gate

### Integration Tests

1. Real video files with known intros (e.g., standard anime openings)
2. Season comparison: 3+ episodes with matching intro
3. Black frame credits: episode with roll credits (text on black)
4. False positive tests: dark scenes, title cards, non-credits black frames

### Fixture Strategy

- Usar arquivos de teste existentes se possível
- Gerar vídeos sintéticos para black frame tests (frames pretos gerados via ffmpeg)
- Para Chromaprint: mock `Fingerprint()` e `CompareFingerprints()` com dados fixos
