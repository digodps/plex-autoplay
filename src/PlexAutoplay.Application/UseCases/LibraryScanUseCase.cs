using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

public record EpisodeSeed(string RatingKey, string SeriesRatingKey, int SeasonNumber, int EpisodeNumber, string Title, string FilePath);

public record ScanSummary(int Processed, int Skipped);

/// <summary>
/// Fronteira de escaneamento de bibliotecas: skip-se-já-tem-intro-e-credits,
/// resolve o caminho local, detecta marcadores (ffprobe) e grava no repositório.
/// </summary>
public class LibraryScanUseCase
{
    private readonly IMarkerDetector _markerDetector;
    private readonly IMarkerRepository _markerRepository;
    private readonly ISeriesEpisodeRepository _episodeRepository;
    private readonly IPathResolver _pathResolver;
    private readonly ILogger<LibraryScanUseCase> _logger;

    public LibraryScanUseCase(
        IMarkerDetector markerDetector,
        IMarkerRepository markerRepository,
        ISeriesEpisodeRepository episodeRepository,
        IPathResolver pathResolver,
        ILogger<LibraryScanUseCase> logger)
    {
        _markerDetector = markerDetector;
        _markerRepository = markerRepository;
        _episodeRepository = episodeRepository;
        _pathResolver = pathResolver;
        _logger = logger;
    }

    public async Task<ScanSummary> ScanLibraryAsync(
        IEnumerable<EpisodeSeed> seeds,
        IReadOnlyList<string> mediaRoots,
        string? origin = null)
    {
        var processed = 0;
        var skipped = 0;
        var errors = 0;

        var episodeList = seeds.ToList();
        _logger.LogInformation("  [ESCANEAMENTO] {Count} episódios para processar", episodeList.Count);

        foreach (var seed in episodeList)
        {
            var episodeStopwatch = Stopwatch.StartNew();
            var ratingKey = seed.RatingKey;
            var episodeId = $"S{seed.SeasonNumber:D2}E{seed.EpisodeNumber:D2} \"{seed.Title}\"";

            try
            {
                // Upsert episode metadata
                await _episodeRepository.UpsertAsync(new SeriesEpisode
                {
                    RatingKey = ratingKey,
                    SeriesRatingKey = seed.SeriesRatingKey,
                    SeasonNumber = seed.SeasonNumber,
                    EpisodeNumber = seed.EpisodeNumber,
                    Title = seed.Title,
                    UpdatedAt = DateTime.UtcNow
                });

                // Check if already has both markers
                var hasIntro = await _markerRepository.ExistsAsync(ratingKey, "intro");
                var hasCredits = await _markerRepository.ExistsAsync(ratingKey, "credits");

                if (hasIntro && hasCredits)
                {
                    skipped++;
                    _logger.LogInformation("    [EP {RatingKey}] ⏭ PULADO (já tem intro e credits): {EpisodeId} - {Duration}", 
                        ratingKey, episodeId, FormatDuration(episodeStopwatch.Elapsed));
                    continue;
                }

                var localPath = _pathResolver.Resolve(mediaRoots, seed.FilePath);
                if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                {
                    skipped++;
                    _logger.LogWarning("    [EP {RatingKey}] ⏭ PULADO (arquivo não encontrado): {EpisodeId} | Caminho resolvido: '{LocalPath}' - {Duration}", 
                        ratingKey, episodeId, localPath ?? "null", FormatDuration(episodeStopwatch.Elapsed));
                    continue;
                }

                _logger.LogDebug("    [EP {RatingKey}] 🔍 Detectando marcadores: {EpisodeId} | Arquivo: {LocalPath}", 
                    ratingKey, episodeId, localPath);

                var detectStopwatch = Stopwatch.StartNew();
                var markers = _markerDetector.Detect(localPath).ToList();
                detectStopwatch.Stop();

                if (markers.Count == 0)
                {
                    _logger.LogInformation("    [EP {RatingKey}] ⚠ NENHUM MARCADOR DETECTADO: {EpisodeId} - Detecção: {DetectDuration} - Total: {Duration}", 
                        ratingKey, episodeId, FormatDuration(detectStopwatch.Elapsed), FormatDuration(episodeStopwatch.Elapsed));
                    continue;
                }

                var addedMarkers = 0;
                foreach (var marker in markers)
                {
                    var markerStopwatch = Stopwatch.StartNew();
                    if (!await _markerRepository.ExistsAsync(ratingKey, marker.Kind))
                    {
                        await _markerRepository.AddAsync(marker with { RatingKey = ratingKey, Origin = origin ?? marker.Origin });
                        processed++;
                        addedMarkers++;
                        _logger.LogInformation("    [EP {RatingKey}] ✓ MARCADOR {Kind} ADICIONADO: {EpisodeId} | Início: {Start:F2}s, Fim: {End:F2}s - {Duration}", 
                            ratingKey, marker.Kind.ToUpper(), episodeId, marker.StartMs / 1000.0, marker.EndMs / 1000.0, FormatDuration(markerStopwatch.Elapsed));
                    }
                    else
                    {
                        _logger.LogInformation("    [EP {RatingKey}] = MARCADOR {Kind} JÁ EXISTE: {EpisodeId} - {Duration}", 
                            ratingKey, marker.Kind.ToUpper(), episodeId, FormatDuration(markerStopwatch.Elapsed));
                    }
                }

                if (addedMarkers > 0)
                {
                    _logger.LogInformation("    [EP {RatingKey}] ✅ PROCESSADO COM SUCESSO: {EpisodeId} | Marcadores novos: {Added}/{Total} - Detecção: {DetectDuration} - Total: {Duration}", 
                        ratingKey, episodeId, addedMarkers, markers.Count, FormatDuration(detectStopwatch.Elapsed), FormatDuration(episodeStopwatch.Elapsed));
                }
                else
                {
                    _logger.LogInformation("    [EP {RatingKey}] = INALTERADO (marcadores já existentes): {EpisodeId} - Detecção: {DetectDuration} - Total: {Duration}", 
                        ratingKey, episodeId, FormatDuration(detectStopwatch.Elapsed), FormatDuration(episodeStopwatch.Elapsed));
                }
            }
            catch (Exception ex)
            {
                errors++;
                _logger.LogError(ex, "    [EP {RatingKey}] ✗ ERRO: {EpisodeId} - {Duration}", 
                    ratingKey, episodeId, FormatDuration(episodeStopwatch.Elapsed));
            }
        }

        _logger.LogInformation("  [ESCANEAMENTO] Concluído: {Processed} processados, {Skipped} pulados, {Errors} erros", processed, skipped, errors);
        return new ScanSummary(processed, skipped);
    }

    private static string FormatDuration(TimeSpan ts)
    {
        if (ts.TotalSeconds < 1)
            return $"{ts.TotalMilliseconds:F0}ms";
        if (ts.TotalMinutes < 1)
            return $"{ts.TotalSeconds:F1}s";
        if (ts.TotalHours < 1)
            return $"{ts.TotalMinutes:F1}min";
        return $"{ts.TotalHours:F1}h";
    }
}
