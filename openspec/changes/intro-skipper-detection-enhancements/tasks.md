# Tasks: Chromaprint + Black Frame Detection

## Tarefa 1: Domain — Interfaces IChromaprintDetector e IBlackFrameDetector

- [x] 1.1 Criar `Domain/Ports/IChromaprintDetector.cs` com métodos `Fingerprint()`, `CompareFingerprints()`, `IsAvailable`
- [x] 1.2 Criar record `SharedRegion` em `Domain/` (EpisodeId, StartMs, EndMs, DurationMs, Confidence)
- [x] 1.3 Criar `Domain/Ports/IBlackFrameDetector.cs` com método `DetectCredits()` e record `BlackFrameSegment`
- [x] 1.4 Criar enums `MarkerSource` (Chapter, Chromaprint, Silence, BlackFrame) em `Domain/Entities/`
- [x] 1.5 Adicionar propriedade `Source` ao record `Marker` em `Domain/Entities/Marker.cs`
- [x] 1.6 Criar `ChromaprintEpisodeData` para dados de episódio necessários ao fingerprint
- [x] 1.7 Build limpo: `dotnet build PlexAutoplay.slnx`

## Tarefa 2: Infrastructure — FfmpegChromaprintDetector

- [x] 2.1 Criar `Infrastructure/Detection/FfmpegChromaprintDetector.cs`
- [x] 2.2 Implementar `Fingerprint()` — extrair fingerprint via fpcalc CLI (chromaprint-tools)
- [x] 2.3 Implementar `IsAvailable` — verificar se fpcalc está instalado
- [x] 2.4 Implementar `CompareFingerprints()` — inverted index + shift alignment
- [x] 2.5 Implementar `FindContiguousRuns()` — runs contíguos com gap tolerance (MaximumTimeSkip)
- [x] 2.6 Implementar `ParseFingerprint()` — parse JSON por linha do fpcalc
- [x] 2.7 Implementar `MergeOverlappingRegions()` — bridge/join de runs
- [x] 2.8 Configuração via env vars (ChromaprintConfig)
- [x] 2.9 Telemetry com ActivitySource
- [x] 2.10 Build limpo

## Tarefa 3: Infrastructure — FfmpegBlackFrameDetector

- [x] 3.1 Criar `Infrastructure/Detection/FfmpegBlackFrameDetector.cs`
- [x] 3.2 Implementar `DetectCredits()` — keyframe scan da janela de créditos
- [x] 3.3 Implementar `ExtractKeyframeDataAsync()` — pipe de keyframes via FFmpeg
- [x] 3.4 Implementar `ExtractWithSignalStatsAsync()` — fallback com signalstats filter
- [x] 3.5 Implementar `DetectScenes()` — agrupar runs de frames pretos
- [x] 3.6 Implementar `ApplyLetteringGate()` — rejeitar cenas com texto
- [x] 3.7 Implementar `TrimLeadIn()` — remover keyframes cinza-escuro antes do roll
- [x] 3.8 Implementar `DetectRollEnd()` — encontrar fim do roll credits
- [x] 3.9 Configuração via env vars (BlackFrameConfig)
- [x] 3.10 Telemetry com ActivitySource
- [x] 3.11 Build limpo

## Tarefa 4: Application — ChromaprintDetectionService

- [x] 4.1 Criar `Application/UseCases/IChromaprintDetectionService.cs`
- [x] 4.2 Criar `Application/UseCases/ChromaprintDetectionService.cs`
- [x] 4.3 Implementar `AnalyzeSeasonAsync()` — pairwise comparison de temporada inteira
- [x] 4.4 Implementar `ApplyConsensus()` — validar intros em >=2 comparações
- [x] 4.5 Criar record `ChromaprintDetectionResult`
- [x] 4.6 Build limpo

## Tarefa 5: Application — BlackFrameDetectionService

- [x] 5.1 Criar `Application/UseCases/IBlackFrameDetectionService.cs`
- [x] 5.2 Criar `Application/UseCases/BlackFrameDetectionService.cs`
- [x] 5.3 Implementar `AnalyzeCreditsAsync()` — orchestrator do black frame analysis
- [x] 5.4 Criar record `BlackFrameDetectionResult`
- [x] 5.5 Build limpo

## Tarefa 6: Infrastructure — CreditsCandidateCombiner

- [x] 6.1 Criar `Infrastructure/Detection/CreditsCandidateCombiner.cs`
- [x] 6.2 Implementar `Combine()` — unir Chromaprint + Black Frame + Chapter credits
- [x] 6.3 Implementar merge logic: candidatos ≤20s se fundem
- [x] 6.4 Implementar `ExtendToWindowEnd()` — estender para o fim se dentro do min duration
- [x] 6.5 Implementar `ApplyOrphanRule()` — descartar partes isoladas >180s das outras
- [x] 6.6 Build limpo

## Tarefa 7: Domain/Infrastructure — Fingerprint Cache

- [x] 7.1 Estender `Domain/Ports/IMarkerFileCache.cs` com `StoreFingerprintAsync()`, `GetFingerprintAsync()`, `HasFingerprintAsync()`, `InvalidateFingerprintAsync()`
- [x] 7.2 Criar record `ChromaprintFingerprintEntry` em `Domain/Ports/`
- [x] 7.3 Implementar em `SqliteMarkerFileCache.cs` com blob storage para fingerprint
- [x] 7.4 Migration 56: Criar tabela `ChromaprintFingerprints`
- [x] 7.5 Build limpo

## Tarefa 8: Infrastructure — Black Frame Cache Migration

- [x] 8.1 Migration 55: Adicionar coluna `Source INTEGER` à tabela `Markers`
- [x] 8.2 Build limpo

## Tarefa 9: API — Registro DI e Configuração

- [x] 9.1 Registrar `IChromaprintDetector` (Singleton) em `ServiceCollectionExtensions.cs`
- [x] 9.2 Registrar `IBlackFrameDetector` (Singleton) em `ServiceCollectionExtensions.cs`
- [x] 9.3 Registrar `IChromaprintDetectionService` (Singleton)
- [x] 9.4 Registrar `IBlackFrameDetectionService` (Singleton)
- [x] 9.5 Atualizar `MarkerDetectionService` DI (novos parâmetros)
- [x] 9.6 Build limpo

## Tarefa 10: Docker — Instalar fpcalc

- [x] 10.1 Adicionar `libchromaprint-tools` ao Dockerfile (instala fpcalc)
- [x] 10.2 Atualizar comentário do RUN apt-get

## Tarefa 11: Application — Integrar ao MarkerDetectionService

- [x] 11.1 Atualizar `MarkerDetectionService.cs` para usar IChromaprintDetector e IBlackFrameDetector
- [x] 11.2 Implementar fallback chain: Capítulos → Chromaprint → Black Frame → Silence
- [x] 11.3 Integrar `DetectCreditsWithBlackFrameAsync()` no pipeline
- [x] 11.4 Build limpo

## Tarefa 12: Frontend — Settings UI para Novas Detecções

- [ ] 12.1 Adicionar `chromaprintEnabled`, `chromaprintMinIntroDurationMs`, `chromaprintMaxIntroDurationMs` em `IAppSettingsStore.cs`
- [ ] 12.2 Implementar persistence em `SqliteAppSettingsStore.cs` (migration)
- [ ] 12.3 Adicionar endpoints em `SettingsEndpoints.cs`
- [ ] 12.4 Adicionar toggle + config no `SettingsView.vue` (nova aba "Detecção Avançada")
- [ ] 12.5 Build frontend + backend

## Tarefa 13: Testes

- [x] 13.1 Criar `CreditsCandidateCombinerTests.cs` — 11 testes para merge logic
- [x] 13.2 Criar `FfmpegChromaprintDetectorTests.cs` — 5 testes para fingerprint comparison
- [x] 13.3 Criar `FfmpegBlackFrameDetectorTests.cs` — 3 testes para file handling + extending
- [x] 13.4 Atualizar `MarkerDetectionServiceTests.cs` para novo construtor
- [ ] 13.5 Rodar `dotnet test` — validar todos testes passam
- [ ] 13.6 Build limpo

## Tarefa 14: Validação Final

- [x] 14.1 Rodar `dotnet build PlexAutoplay.slnx -c Release` — build limpo
- [ ] 14.2 Rodar `dotnet test` — todos testes passam
- [ ] 14.3 Rodar `dotnet format --verify-no-changes` — formatting limpo
- [ ] 14.4 Validar `openspec validate intro-skipper-detection-enhancements --strict`
- [ ] 14.5 Teste manual: detectar marcadores em vídeo real com intros conhecidos
