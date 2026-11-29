using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Etapa 2: varredura de marcadores dos episódios das bibliotecas de séries.
/// </summary>
public sealed class EpisodeMarkerSyncUseCase
{
    private readonly IPlexApiClient _plexClient;
    private readonly LibraryScanUseCase _libraryScan;
    private readonly IAppSettingsStore _settings;
    private readonly ILogger<EpisodeMarkerSyncUseCase> _logger;

    public EpisodeMarkerSyncUseCase(
        IPlexApiClient plexClient,
        LibraryScanUseCase libraryScan,
        IAppSettingsStore settings,
        ILogger<EpisodeMarkerSyncUseCase> logger)
    {
        _plexClient = plexClient;
        _libraryScan = libraryScan;
        _settings = settings;
        _logger = logger;
    }

    /// <summary>
    /// Para cada biblioteca de séries, busca episódios e roda detecção de marcadores.
    /// </summary>
    /// <returns>Contagens: processed, skipped, errors.</returns>
    public async Task<MarkerSyncResult> RunAsync(CancellationToken ct)
    {
        var overallStopwatch = Stopwatch.StartNew();
        _logger.LogInformation("═══ INÍCIO MARCADORES ═══");

        var librariesResult = await _plexClient.GetLibrariesAsync();
        if (librariesResult.Failed)
        {
            _logger.LogWarning("Falha ao buscar bibliotecas do Plex (marcadores): {ErrorMessage}", librariesResult.ErrorMessage);
            overallStopwatch.Stop();
            _logger.LogInformation("═══ FIM MARCADORES (FALHA) - {Duration} ═══", FormatDuration(overallStopwatch.Elapsed));
            return MarkerSyncResult.Fail(librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex");
        }

        var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        var settings = await _settings.GetAsync();

        int processed = 0;
        int skipped = 0;
        int errors = 0;

        _logger.LogInformation("Encontradas {Count} bibliotecas de séries para varredura de marcadores", seriesLibraries.Count);

        foreach (var lib in seriesLibraries)
        {
            ct.ThrowIfCancellationRequested();
            var libStopwatch = Stopwatch.StartNew();

            try
            {
                var episodesResult = await _plexClient.GetEpisodesAsync(lib.Key);
                if (episodesResult.Failed)
                {
                    errors++;
                    _logger.LogWarning("  [BIBLIOTECA {LibKey}] Falha ao buscar episódios: {ErrorMessage} - {Duration}", 
                        lib.Key, episodesResult.ErrorMessage, FormatDuration(libStopwatch.Elapsed));
                    continue;
                }

                _logger.LogInformation("  [BIBLIOTECA {LibKey}] \"{LibTitle}\" - {EpisodeCount} episódios encontrados - {Duration}", 
                    lib.Key, lib.Title, episodesResult.Episodes.Count, FormatDuration(libStopwatch.Elapsed));

                var episodeStopwatch = Stopwatch.StartNew();
                var seeds = episodesResult.Episodes.Select(e => new EpisodeSeed(
                    e.RatingKey,
                    e.ParentRatingKey,
                    e.ParentIndex,
                    e.Index,
                    e.Title,
                    e.FilePath));
                var summary = await _libraryScan.ScanLibraryAsync(seeds, settings.MediaRoots, origin: "detected");
                episodeStopwatch.Stop();

                processed += summary.Processed;
                skipped += summary.Skipped;

                _logger.LogInformation("  [BIBLIOTECA {LibKey}] Concluída: processados={Processed} pulados={Skipped} - {Duration}", 
                    lib.Key, summary.Processed, summary.Skipped, FormatDuration(episodeStopwatch.Elapsed));
                _logger.LogInformation("  [BIBLIOTECA {LibKey}] Total - {Duration}", lib.Key, FormatDuration(libStopwatch.Elapsed));
            }
            catch (Exception ex)
            {
                errors++;
                _logger.LogWarning(ex, "  [BIBLIOTECA {LibKey}] Erro ao escanear - {Duration}", lib.Key, FormatDuration(libStopwatch.Elapsed));
            }
        }

        overallStopwatch.Stop();
        _logger.LogInformation("Varredura de marcadores concluída: {Processed} processados, {Skipped} pulados, {Errors} erros - Duração total: {TotalDuration}", processed, skipped, errors, FormatDuration(overallStopwatch.Elapsed));
        _logger.LogInformation("═══ FIM MARCADORES - {Duration} ═══", FormatDuration(overallStopwatch.Elapsed));

        return MarkerSyncResult.Ok(processed, skipped, errors);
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

/// <summary>Resultado da etapa 2 (marcadores).</summary>
public sealed record MarkerSyncResult(
    bool Success,
    int Processed,
    int Skipped,
    int Errors,
    string? ErrorMessage)
{
    public static MarkerSyncResult Ok(int processed, int skipped, int errors) =>
        new(true, processed, skipped, errors, null);

    public static MarkerSyncResult Fail(string error) =>
        new(false, 0, 0, 0, error);
}