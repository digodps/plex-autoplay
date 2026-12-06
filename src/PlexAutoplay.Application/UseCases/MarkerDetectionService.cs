using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Implementação da detecção de marcadores para um único episódio.
/// </summary>
public sealed class MarkerDetectionService : IMarkerDetectionService
{
    private readonly IMarkerDetector _markerDetector;
    private readonly IMarkerRepository _markerRepository;
    private readonly ISeriesEpisodeRepository _episodeRepository;
    private readonly IPathResolver _pathResolver;
    private readonly ILogger<MarkerDetectionService> _logger;

    public MarkerDetectionService(
        IMarkerDetector markerDetector,
        IMarkerRepository markerRepository,
        ISeriesEpisodeRepository episodeRepository,
        IPathResolver pathResolver,
        ILogger<MarkerDetectionService> logger)
    {
        _markerDetector = markerDetector;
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

            var detectStopwatch = Stopwatch.StartNew();
            var markers = _markerDetector.Detect(localPath).ToList();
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
            // This avoids FOREIGN KEY constraint failures caused by WAL snapshot visibility gaps
            // when UpsertAsync and AddAsync are called from different connections.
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
                markers.Select(m => m with { RatingKey = ratingKey, Origin = origin ?? m.Origin }));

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
}