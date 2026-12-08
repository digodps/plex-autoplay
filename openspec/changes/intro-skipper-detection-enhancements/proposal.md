# Proposal: Detecção de Marcadores por Audio Fingerprint (Chromaprint) e Black Frame Analysis

## Problem

A detecção atual de marcadores usa **apenas** capítulos embutidos + silence detection. Isso tem limitações:

1. **Capítulos ausentes:** Muitos vídeos (animes, downloads de torrents,rips caseiros) não têm capítulos embutidos.
2. **Silence detection impreciso:** Detecta apenas gaps de silêncio. Falsos positivos com música ambiente suave. Falsos negativos com intros sem silêncio (música continua suave).
3. **Sem contexto de temporada:** A detecção atual é **por arquivo isolado**. Não compara episódios da mesma temporada — a estratégia que torna o Intro Skipter confiável.
4. **Créditos incompletos:** A detecção de créditos por silence detection (last 15%) falha quando há música na abertura dos créditos ou diálogos.

Compara-se com o Intro Skipper (plugin Jellyfin mais popular da categoria, 10k+ downloads):

| Técnica | Plex Autoplay | Intro Skipper |
|---|---|---|
| Capítulos embutidos | ✅ | ✅ |
| Silence detection | ✅ | ❌ |
| Loudness analysis | ✅ | ❌ |
| **Chromaprint fingerprint (season comparison)** | ❌ | ✅ |
| **Black frame analysis (keyframes)** | ❌ | ✅ |
| Subtitle text analysis | ❌ | ✅ |
| Recap detection | ❌ | ✅ |
| Preview detection | ❌ | ✅ |

**Chromaprint** é a técnica que detecta intros comparando **o conteúdo do áudio** entre episódios — não apenas silêncio. O Intro Skipper extrai fingerprints Chromaprint de cada episódio da temporada, compara par-a-par usando índice invertido, e encontra regiões de áudio idêntico. É o gold standard para detecção de intros.

## Solution

### Fase 1: Chromaprint Audio Fingerprint (Prioridade máxima)

1. **Extrair fingerprint Chromaprint** de cada episódio usando `jellyfin-ffmpeg` (o fork do ffmpeg que inclui chromaprint).
2. **Comparação por temporada:** Para cada temporada, comparar fingerprints par-a-par de todos os pares de episódios.
3. **Índice invertido + shift alignment:** Para cada ponto de fingerprint exato, calcular o shift necessário para alinhar os dois episódios. Usar todos os shifts descobertos para encontrar regiões contíguas de áudio similar.
4. **Seleção do melhor candidato:** A região mais longa entre todos os pares é o marcador de intro. Regiões que começam nos primeiros 5s são snapped para 0.
5. **Bridge/join de runs:** Gaps entre runs similares podem ser unidos se ambos os runs têm ≥8s e o gap ≤ metade do menor run.
6. **Caching:** Fingerprints cacheados por episódio (chave: ratingKey + file mtime). Se arquivo não mudou, re-usa fingerprint.
7. **Fallback chain:** Capítulos → Chromaprint → Silence detection (ordem de prioridade).

### Fase 2: Black Frame Analysis para Créditos (Prioridade alta)

1. **Keyframe scan:** Decodificar keyframes da janela de créditos (últimos X minutos do episódio) via FFmpeg pipe.
2. **Medir por frame:** Para cada keyframe, calcular:
   - Black percentage (% de pixels abaixo do threshold)
   - Luma percentiles (10th, 50th, 90th)
   - Saturation média
   - Frame difference (YDIF)
3. **Scene detection:** Runs de frames pretos formam cenas candidatas.
4. **Lettering gate:** Cenas pretas com texto em >50% dos frames são descartadas (não são créditos, são title cards).
5. **Roll end:** Continuar até encontrar frame que não é preto.
6. **Integração com Chromaprint:** Credits de créditos detectados por Chromaprint (shared audio no final) + credits de black frame → combinar.

### Fase 3: Recap e Preview Detection (Prioridade baixa)

1. **Recap:** Detectar "previously on" via subtitle matching (patterns para EN, PT, ES, FR, DE, etc.) + Chromaprint sting detection.
2. **Preview:** Detectar preview do próximo episódio no final do arquivo via capítulo embutido + Chromaprint (shared audio entre final de um e início do próximo).

## Scope

### In Scope (Fase 1 + 2)
- Chromaprint fingerprint extraction via jellyfin-ffmpeg
- Season-based pairwise comparison engine
- Inverted index + shift alignment algorithm
- Black frame analysis (keyframe scan)
- Credits candidate combiner (Chromaprint + Black Frame)
- Fingerprint cache (IMarkerFileCache extendido)
- Interface `IChromaprintDetector` e `IBlackFrameDetector`
- Configuração via env vars e dashboard
- Integração ao `MarkerDetectionService` existente

### Out of Scope (Fase 3 — backlog)
- Recap detection (subtitle + Chromaprint sting)
- Preview detection
- Subtitle text analysis para outros usos
- Hardware acceleration (VAAPI/CUDA) para keyframe scan
- UI para exibição de confiança/verificação manual

## Risks & Mitigations

| Risk | Mitigation |
|------|-----------|
| Chromaprint não disponível no ffmpeg do container | Detectar capability no startup, fallback para silence detection |
| Comparação par-a-par O(n²) lenta em temporadas grandes | Bounded concurrency, limit a 10 episódios mais recentes, cached fingerprints |
| Falso positivo de intro (música repetitiva no episódio) | Minimum duration (60-90s), maximum duration (180s), consensus entre pares |
| Black frame detecta cenas escuras como créditos | Lettering gate + saturation check + minimum duration (30s) |
| Mudança de API no jellyfin-ffmpeg | Abstrair via `IFFmpegService`, pin version, test against specific version |

## Success Criteria

1. Intro detectado com Chromaprint em ≥90% dos episódios que não têm capítulos
2. Créditos detectados por black frame em ≥80% dos episódios com créditos rolantes
3. Falso positivo <2% (intro detectado onde não existe)
4. Tempo de detecção por episódio <30s (Chromaprint) + <15s (black frame)
5. Zero regressões nos testes existentes
6. Build limpo em todas as plataformas (Linux, macOS)
