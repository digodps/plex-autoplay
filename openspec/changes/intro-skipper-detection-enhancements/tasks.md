# Tasks: Chromaprint + Black Frame Detection

## Tarefa 1: Domain — Interfaces IChromaprintDetector e IBlackFrameDetector

- [ ] 1.1 Criar `Domain/Ports/IChromaprintDetector.cs` com métodos `Fingerprint()`, `CompareFingerprints()`, `IsAvailable`
- [ ] 1.2 Criar record `SharedRegion` em `Domain/` (EpisodeId, StartMs, EndMs, DurationMs, Confidence)
- [ ] 1.3 Criar `Domain/Ports/IBlackFrameDetector.cs` com método `DetectCredits()` e record `BlackFrameSegment`
- [ ] 1.4 Criar enums `MarkerSource` (Chapter, Chromaprint, Silence, BlackFrame) em `Domain/Entities/`
- [ ] 1.5 Adicionar propriedade `Source` ao record `Marker` em `Domain/Entities/Marker.cs`
- [ ] 1.6 Build limpo: `dotnet build PlexAutoplay.slnx`

## Tarefa 2: Infrastructure — FfmpegChromaprintDetector

- [ ] 2.1 Criar `Infrastructure/Detection/FfmpegChromaprintDetector.cs`
- [ ] 2.2 Implementar `Fingerprint()` — extrair fingerprint via ffmpeg (aresample=16000 + aptx/echoprint)
- [ ] 2.3 Implementar `IsAvailable` — verificar capability do ffmpeg (tentar fingerprint de arquivo vazio)
- [ ] 2.4 Implementar `CompareFingerprints()` — inverted index + shift alignment
- [ ] 2.5 Implementar `FindContiguousRuns()` — runs contíguos com gap tolerance (MaximumTimeSkip)
- [ ] 2.6 Implementar `SelectLongestRegion()` — selecionar maior região compartilhada
- [ ] 2.7 Adicionar parâmetros configuráveis via env vars (CHROMAPRINT_MIN_INTRO_DURATION_MS, etc.)
- [ ] 2.8 Adicionar logging e telemetry (ActivitySource, counters)
- [ ] 2.9 Build limpo

## Tarefa 3: Infrastructure — FfmpegBlackFrameDetector

- [ ] 3.1 Criar `Infrastructure/Detection/FfmpegBlackFrameDetector.cs`
- [ ] 3.2 Implementar `DetectCredits()` — keyframe scan da janela de créditos
- [ ] 3.3 Implementar `ExtractKeyframes()` — pipe de keyframes via FFmpeg (select='eq(pict_type,I)')
- [ ] 3.4 Implementar `MeasureFrame()` — black % + luma % + saturation por keyframe
- [ ] 3.5 Implementar `DetectScenes()` — agrupar runs de frames pretos
- [ ] 3.6 Implementar `LetteringGate()` — rejeitar cenas com texto (>50% frames lettered)
- [ ] 3.7 Implementar `TrimLeadIn()` — remover keyframes cinza-escuro antes do roll
- [ ] 3.8 Implementar `DetectRollEnd()` — encontrar fim do roll credits
- [ ] 3.9 Adicionar parâmetros configuráveis via env vars (BLACK_FRAME_THRESHOLD, etc.)
- [ ] 3.10 Build limpo

## Tarefa 4: Application — ChromaprintDetectionService

- [ ] 4.1 Criar `Application/UseCases/IChromaprintDetectionService.cs`
- [ ] 4.2 Criar `Application/UseCases/ChromaprintDetectionService.cs`
- [ ] 4.3 Implementar `AnalyzeSeasonAsync()` — pairwise comparison de temporada inteira
- [ ] 4.4 Implementar `AnalyzeEpisodeAsync()` — análise individual com fallback
- [ ] 4.5 Implementar `GetCandidates()` — coletar candidatos de todos os pares
- [ ] 4.6 Implementar `SelectBestCandidate()` — melhor candidato por episódio
- [ ] 4.7 Implementar `ApplyTimeAdjustment()` — snapping para 0 se começa nos primeiros 5s
- [ ] 4.8 Adicionar `ChromaprintSeasonResult` e `ChromaprintEpisodeResult` records
- [ ] 4.9 Build limpo

## Tarefa 5: Application — BlackFrameDetectionService

- [ ] 5.1 Criar `Application/UseCases/IBlackFrameDetectionService.cs`
- [ ] 5.2 Criar `Application/UseCases/BlackFrameDetectionService.cs`
- [ ] 5.3 Implementar `AnalyzeCreditsAsync()` — orchestrator do black frame analysis
- [ ] 5.4 Implementar `DetermineCreditsWindow()` — calcular janela de créditos (últimos X minutos)
- [ ] 5.5 Integrar com `FfmpegBlackFrameDetector` existente
- [ ] 5.6 Adicionar `BlackFrameResult` record
- [ ] 5.7 Build limpo

## Tarefa 6: Infrastructure — CreditsCandidateCombiner

- [ ] 6.1 Criar `Infrastructure/Detection/CreditsCandidateCombiner.cs`
- [ ] 6.2 Implementar `Combine()` — unir Chromaprint + Black Frame + Chapter credits
- [ ] 6.3 Implementar merge logic: candidatos ≤20s se fundem
- [ ] 6.4 Implementar cap logic: chapter end marca boundary intransponível
- [ ] 6.5 Implementar `ExtendToWindowEnd()` — estender para o fim se dentro do min duration
- [ ] 6.6 Implementar `DropOrphanedParts()` — descartar partes isoladas >180s das outras
- [ ] 6.7 Build limpo

## Tarefa 7: Domain/Infrastructure — Fingerprint Cache

- [ ] 7.1 Estender `Domain/Ports/IMarkerFileCache.cs` com `StoreFingerprintAsync()` e `GetFingerprintAsync()`
- [ ] 7.2 Criar migration SQL para adicionar tabela `chromaprint_fingerprints` (rating_key, fingerprint, file_hash, created_at)
- [ ] 7.3 Implementar em `SqliteMarkerFileCache.cs` com blob storage para fingerprint
- [ ] 7.4 Implementar `ComputeFileHashAsync()` — SHA256 primeiros 4KB para chave de cache
- [ ] 7.5 Implementar `InvalidateFingerprintAsync()` — invalidar quando arquivo muda
- [ ] 7.6 Build limpo

## Tarefa 8: Integration — Atualizar MarkerDetectionService

- [ ] 8.1 Atualizar `MarkerDetectionService.cs` para orquestrar Chromaprint + Black Frame
- [ ] 8.2 Implementar fallback chain: Capítulos → Chromaprint → Black Frame → Silence
- [ ] 8.3 Integrar `ChromaprintDetectionService` e `BlackFrameDetectionService`
- [ ] 8.4 Integrar `CreditsCandidateCombiner` para credits
- [ ] 8.5 Atualizar `IMarkerDetectionService.cs` com novos parâmetros de resultado
- [ ] 8.6 Registrar novos services no DI container (`PluginServiceRegistrator.cs` ou equivalente)
- [ ] 8.7 Build limpo

## Tarefa 9: Domain — Black Frame Cache

- [ ] 9.1 Adicionar migration SQL para tabela `black_frame_cache` (rating_key, window_start, segments, file_mtime)
- [ ] 9.2 Implementar cache read/write em `SqliteMarkerFileCache.cs`
- [ ] 9.3 Implementar invalidation por file_mtime
- [ ] 9.4 Build limpo

## Tarefa 10: Frontend — Settings UI para Novas Detecções

- [ ] 10.1 Adicionar `chromaprintEnabled`, `chromaprintMinIntroDurationMs`, `chromaprintMaxIntroDurationMs` em `IAppSettingsStore.cs`
- [ ] 10.2 Implementar persistence em `SqliteAppSettingsStore.cs` (migration)
- [ ] 10.3 Adicionar endpoints em `DashboardEndpoints.cs` ou `SettingsEndpoints.cs`
- [ ] 10.4 Adicionar toggle + config no `SettingsView.vue` (nova aba "Detecção Avançada")
- [ ] 10.5 Adicionar settings de black frame (`blackFrameEnabled`, `blackFrameThreshold`)
- [ ] 10.6 Adicionar `useApi.ts` methods para salvar carregar settings
- [ ] 10.7 Build frontend: `pnpm run build`
- [ ] 10.8 Build limpo

## Tarefa 11: Testes

- [ ] 11.1 Criar `tests/FfmpegChromaprintDetectorTests.cs` — unit tests para fingerprint + comparison
- [ ] 11.2 Criar `tests/FfmpegBlackFrameDetectorTests.cs` — unit tests para keyframe analysis
- [ ] 11.3 Criar `tests/CreditsCandidateCombinerTests.cs` — tests para merge logic
- [ ] 11.4 Criar `tests/ChromaprintDetectionServiceTests.cs` — integration tests
- [ ] 11.5 Mock ffmpeg output para testes determinísticos
- [ ] 11.6 Rodar `dotnet test` — todos testes passam
- [ ] 11.7 Build limpo

## Tarefa 12: Validação Final

- [ ] 12.1 Rodar `dotnet build PlexAutoplay.slnx -c Release` — build limpo
- [ ] 12.2 Rodar `dotnet test` — todos testes passam
- [ ] 12.3 Rodar `dotnet format --verify-no-changes` — formatting limpo
- [ ] 12.4 Validar `openspec validate intro-skipper-detection-enhancements --strict`
- [ ] 12.5 Teste manual: detectar marcadores em vídeo real com intros conhecidos
