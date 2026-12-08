using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Implementação da detecção de marcadores para um único episódio.
/// Pipeline: Capítulos → Chromaprint (intros) → Black Frame (credits) → Silence (fallback).
/// </summary>
public sealed class MarkerDetectionService : IMarkerDetectionService
{
    private readonly IMarkerDetector _markerDetector;
    private readonly IChromaprintDetector? _chromaprintDetector;
    private readonly IBlackFrameDetector? _blackFrameDetector;
    private readonly IMarkerFileCache _fileCache;
    private readonly IMarkerRepository _markerRepository;
    private readonly ISeriesEpisodeRepository _episodeRepository;
    private readonly IPathResolver _pathResolver;
    private readonly ILogger<MarkerDetectionService> _logger;

    public MarkerDetectionService(
        IMarkerDetector markerDetector,
        IChromaprintDetector? chromaprintDetector,
        IBlackFrameDetector? blackFrameDetector,
        IMarkerFileCache fileCache,
        IMarkerRepository markerRepository,
        ISeriesEpisodeRepository episodeRepository,
        IPathResolver pathResolver,
        ILogger<MarkerDetectionService> logger)
    {
        _markerDetector = markerDetector;
        _chromaprintDetector = chromaprintDetector;
        _blackFrameDetector = blackFrameDetector;
        _fileCache = fileCache;
        _markerRepository = markerRepository;
        _episodeRepository = episodeRepository;
        _pathResolver = pathResolver;
        _logger = logger;
    }

    public async Task<MarkerDetectionResult> DetectAsync(
        EpisodeSeed seed,
        IReadOnlyList<string> mediaRoots,
        ISet<string>? knownMarkers = null,
        string? origin = null,
        CancellationToken ct = default)
    {
        var ratingKey = seed.RatingKey;
        var episodeId = $"S{seed.SeasonNumber:D2}E{seed.EpisodeNumber:D2} \"{seed.Title}\"";

        try
        {
            // Fast path: skip detection if we already know this episode has markers
            var skipFast = knownMarkers?.Contains(ratingKey) == true;
            if (skipFast)
            {
                _logger.LogDebug("[EP {RatingKey}] ⏭ SKIP (fast path - known markers set): {EpisodeId}", ratingKey, episodeId);
                return MarkerDetectionResult.Skipped("already has markers", "");
            }

            // Fallback: check individual marker existence (for unknown episodes)
            var hasIntro = await _markerRepository.ExistsAsync(ratingKey, "intro");
            var hasCredits = await _markerRepository.ExistsAsync(ratingKey, "credits");

            if (hasIntro || hasCredits)
            {
                _logger.LogDebug("[EP {RatingKey}] ⏭ SKIP (fallback path - db check): {EpisodeId} | intro={hasIntro}, credits={hasCredits}", ratingKey, episodeId, hasIntro, hasCredits);
                return MarkerDetectionResult.Skipped("already has markers", "");
            }

            var localPath = _pathResolver.Resolve(mediaRoots, seed.FilePath);
            if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
            {
                return MarkerDetectionResult.Failed("file not found", localPath);
            }

            // Buscar duração do episódio (pode vir do cache ou ffprobe)
            var episodeInfo = await _episodeRepository.GetByRatingKeyAsync(ratingKey);
            var durationSeconds = episodeInfo?.DurationSeconds ?? 2400; // fallback: 40 min

            var detectStopwatch = Stopwatch.StartNew();
            var markers = new List<Marker>();

            // ── Step 1: Chapter-based detection (existing) ──────────────
            var chapterMarkers = _markerDetector.Detect(localPath).ToList();
            markers.AddRange(chapterMarkers);

            // ── Step 2: Chromaprint detection for intros ────────────────
            if (_chromaprintDetector?.IsAvailable == true && !chapterMarkers.Any(m => m.Kind == "intro"))
            {
                var chromaprintIntro = await DetectIntroWithChromaprintAsync(
                    localPath, ratingKey, ct);
                if (chromaprintIntro is not null)
                {
                    markers.Add(chromaprintIntro);
                    _logger.LogDebug("[EP {RatingKey}] 🎵 Chromaprint intro: {StartMs}-{EndMs}",
                        ratingKey, chromaprintIntro.StartMs, chromaprintIntro.EndMs);
                }
            }

            // ── Step 3: Black Frame detection for credits ───────────────
            if (_blackFrameDetector?.IsAvailable == true && !chapterMarkers.Any(m => m.Kind == "credits"))
            {
                var blackFrameCredits = await DetectCreditsWithBlackFrameAsync(
                    localPath, (long)(durationSeconds * 1000), ratingKey, ct);
                if (blackFrameCredits is not null)
                {
                    markers.Add(blackFrameCredits);
                    _logger.LogDebug("[EP {RatingKey}] 🖤 BlackFrame credits: {StartMs}-{EndMs}",
                        ratingKey, blackFrameCredits.StartMs, blackFrameCredits.EndMs);
                }
            }

            detectStopwatch.Stop();

            if (markers.Count == 0)
            {
                // Upsert episode metadata (no markers to insert)
                await _episodeRepository.UpsertAsync(new SeriesEpisode
                {
                    RatingKey = ratingKey,
                    SeriesRatingKey = seed.SeriesRatingKey,
                    SeasonNumber = seed.SeasonNumber,
                    EpisodeNumber = seed.EpisodeNumber,
                    Title = seed.Title,
                    UpdatedAt = DateTime.UtcNow
                });
                return MarkerDetectionResult.Detected("none", null, null, null, null, localPath);
            }

            // Upsert episode + insert markers atomically (single connection, single transaction).
            var addedMarkers = await _episodeRepository.UpsertEpisodeWithMarkersAsync(
                new SeriesEpisode
                {
                    RatingKey = ratingKey,
                    SeriesRatingKey = seed.SeriesRatingKey,
                    SeasonNumber = seed.SeasonNumber,
                    EpisodeNumber = seed.EpisodeNumber,
                    Title = seed.Title,
                    UpdatedAt = DateTime.UtcNow
                },
                markers.Select(m => m with { Origin = origin ?? m.Origin }));

            var detectedTypes = markers.Select(m => m.Kind).Distinct().ToList();

            var markerType = detectedTypes.Count switch
            {
                2 => "intro+credits",
                1 => detectedTypes[0],
                _ => "none"
            };

            int? introStartMs = null, introEndMs = null, creditsStartMs = null, creditsEndMs = null;
            foreach (var marker in markers)
            {
                if (marker.Kind == "intro")
                {
                    introStartMs = (int)marker.StartMs;
                    introEndMs = (int)marker.EndMs;
                }
                else if (marker.Kind == "credits")
                {
                    creditsStartMs = (int)marker.StartMs;
                    creditsEndMs = (int)marker.EndMs;
                }
            }

            if (addedMarkers > 0)
            {
                _logger.LogInformation("[EP {RatingKey}] ✅ PROCESSADO COM SUCESSO: {EpisodeId} | Marcadores novos: {Added}/{Total}",
                    ratingKey, episodeId, addedMarkers, markers.Count);
            }
            else
            {
                _logger.LogInformation("[EP {RatingKey}] = INALTERADO (marcadores já existentes): {EpisodeId}",
                    ratingKey, episodeId);
            }

            return MarkerDetectionResult.Detected(
                markerType,
                introStartMs, introEndMs,
                creditsStartMs, creditsEndMs,
                localPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[EP {RatingKey}] ✗ ERRO DETECÇÃO: {EpisodeId} | {Error}", ratingKey, episodeId, ex.Message);
            return MarkerDetectionResult.Failed(ex.Message, seed.FilePath);
        }
    }

    /// <summary>
    /// Tenta detectar intro via Chromaprint fingerprint.
    /// Single-episode: sem par para comparar, retorna null.
    /// A detecção real de intro por Chromaprint requer ChromaprintDetectionService (temporada inteira).
    /// </summary>
    private async Task<Marker?> DetectIntroWithChromaprintAsync(
        string filePath, string ratingKey, CancellationToken ct)
    {
        // Para detecção single-episode, Chromaprint é um fallback limitado.
        // O usuário pode forçar análise de temporada via ChromaprintDetectionService.AnalyzeSeasonAsync.
        _logger.LogDebug("[Chromaprint] Modo single-episode: intro por Chromaprint requer análise de temporada — pulando");
        return null;
    }

    /// <summary>
    /// Detecta credits via Black Frame analysis.
    /// </summary>
    private async Task<Marker?> DetectCreditsWithBlackFrameAsync(
        string filePath, long episodeDurationMs, string ratingKey, CancellationToken ct)
    {
        try
        {
            var creditsWindowStartMs = Math.Max(0, episodeDurationMs - 600_000); // últimos 10 min

            var segments = await _blackFrameDetector!.DetectCreditsAsync(
                filePath, episodeDurationMs, creditsWindowStartMs, ct);

            if (segments.Count == 0)
                return null;

            // Selecionar o maior segmento de roll_credits (preferido sobre card)
            var rollCredits = segments.Where(s => s.Kind == "roll_credits").ToList();
            var cardCredits = segments.Where(s => s.Kind == "card").ToList();

            var best = rollCredits.Count > 0
                ? rollCredits.OrderByDescending(s => s.DurationMs).First()
                : cardCredits.OrderByDescending(s => s.DurationMs).First();

            return new Marker
            {
                RatingKey = ratingKey,
                Kind = "credits",
                StartMs = best.StartMs,
                EndMs = best.EndMs,
                Origin = "detected-blackframe",
                Source = MarkerSource.BlackFrame
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[BlackFrame] Falha na detecção de credits para {FilePath}", filePath);
            return null;
        }
    }
}
