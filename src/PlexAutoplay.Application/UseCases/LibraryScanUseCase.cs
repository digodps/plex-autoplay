using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

public record EpisodeSeed(string RatingKey, string SeriesRatingKey, int SeasonNumber, int EpisodeNumber, string Title, string FilePath);

public record ScanSummary(int Processed, int Skipped, int Errors);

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
        string? origin = null,
        string? jobId = null,
        IScanJobLogStore? scanJobLogs = null)
    {
        var processed = 0;
        var skipped = 0;
        var errors = 0;

        var episodeList = seeds.ToList();
        Log("info", $"[ESCANEAMENTO] {episodeList.Count} episódios para processar", jobId, scanJobLogs);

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
                    Log("info", $"[EP {ratingKey}] ⏭ PULADO (já tem intro e credits): {episodeId} - {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                    continue;
                }

                var localPath = _pathResolver.Resolve(mediaRoots, seed.FilePath);
                if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                {
                    skipped++;
                    Log("warning", $"[EP {ratingKey}] ⏭ PULADO (arquivo não encontrado): {episodeId} | Caminho resolvido: '{localPath ?? "null"}' - {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                    continue;
                }

                Log("debug", $"[EP {ratingKey}] 🔍 Detectando marcadores: {episodeId} | Arquivo: {localPath}", jobId, scanJobLogs);

                var detectStopwatch = Stopwatch.StartNew();
                var markers = _markerDetector.Detect(localPath).ToList();
                detectStopwatch.Stop();

                if (markers.Count == 0)
                {
                    Log("info", $"[EP {ratingKey}] ⚠ NENHUM MARCADOR DETECTADO: {episodeId} - Detecção: {FormatDuration(detectStopwatch.Elapsed)} - Total: {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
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
                        Log("info", $"[EP {ratingKey}] ✓ MARCADOR {marker.Kind.ToUpper()} ADICIONADO: {episodeId} | Início: {marker.StartMs / 1000.0:F2}s, Fim: {marker.EndMs / 1000.0:F2}s - {FormatDuration(markerStopwatch.Elapsed)}", jobId, scanJobLogs);
                    }
                    else
                    {
                        Log("info", $"[EP {ratingKey}] = MARCADOR {marker.Kind.ToUpper()} JÁ EXISTE: {episodeId} - {FormatDuration(markerStopwatch.Elapsed)}", jobId, scanJobLogs);
                    }
                }

                if (addedMarkers > 0)
                {
                    Log("info", $"[EP {ratingKey}] ✅ PROCESSADO COM SUCESSO: {episodeId} | Marcadores novos: {addedMarkers}/{markers.Count} - Detecção: {FormatDuration(detectStopwatch.Elapsed)} - Total: {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                }
                else
                {
                    Log("info", $"[EP {ratingKey}] = INALTERADO (marcadores já existentes): {episodeId} - Detecção: {FormatDuration(detectStopwatch.Elapsed)} - Total: {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                }
            }
            catch (Exception ex)
            {
                errors++;
                Log("error", $"[EP {ratingKey}] ✗ ERRO: {episodeId} - {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
            }
        }

        Log("info", $"[ESCANEAMENTO] Concluído: {processed} processados, {skipped} pulados, {errors} erros", jobId, scanJobLogs);
        return new ScanSummary(processed, skipped, errors);
    }

    private void Log(string level, string message, string? jobId, IScanJobLogStore? scanJobLogs)
    {
        if (!string.IsNullOrEmpty(jobId) && scanJobLogs != null)
        {
            _ = Task.Run(async () => await scanJobLogs.AddLogAsync(jobId, level, message));
        }
        // Also log to standard logger
        switch (level.ToLower())
        {
            case "debug":
                _logger.LogDebug(message);
                break;
            case "info":
                _logger.LogInformation(message);
                break;
            case "warning":
                _logger.LogWarning(message);
                break;
            case "error":
                _logger.LogError(message);
                break;
            default:
                _logger.LogInformation(message);
                break;
        }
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
