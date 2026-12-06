using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Etapa 2: varredura de marcadores dos episódios das bibliotecas de séries.
/// Usa bulk insert ao invés de inserts individuais para evitar corrupção SQLite.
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
    /// Coleta marcadores em memória para inserção em lote feita por LibraryScanUseCase.
    /// </summary>
    /// <returns>Contagens: processed, skipped, errors.</returns>
    public async Task<MarkerSyncResult> RunAsync(CancellationToken ct, string? jobId = null, IScanJobLogStore? scanJobLogs = null)
    {
        var overallStopwatch = Stopwatch.StartNew();
        Log("info", "═══ INÍCIO MARCADORES ═══", jobId, scanJobLogs);

        var librariesResult = await _plexClient.GetLibrariesAsync();
        if (librariesResult.Failed)
        {
            Log("warning", $"Falha ao buscar bibliotecas do Plex (marcadores): {librariesResult.ErrorMessage}", jobId, scanJobLogs);
            overallStopwatch.Stop();
            Log("info", $"═══ FIM MARCADORES (FALHA) - {FormatDuration(overallStopwatch.Elapsed)} ═══", jobId, scanJobLogs);
            return MarkerSyncResult.Fail(librariesResult.ErrorMessage ?? "Falha ao buscar bibliotecas do Plex");
        }

        var seriesLibraries = librariesResult.Libraries.Where(l => l.Type == "show").ToList();
        var settings = await _settings.GetAsync();

        int processed = 0;
        int skipped = 0;
        int errors = 0;

        Log("info", $"Encontradas {seriesLibraries.Count} bibliotecas de séries para varredura de marcadores", jobId, scanJobLogs);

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
                    Log("warning", $"[BIBLIOTECA {lib.Key}] Falha ao buscar episódios: {episodesResult.ErrorMessage} - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
                    continue;
                }

                Log("info", $"[BIBLIOTECA {lib.Key}] \"{lib.Title}\" - {episodesResult.Episodes.Count} episódios encontrados - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);

                var episodeStopwatch = Stopwatch.StartNew();
                var seeds = episodesResult.Episodes.Select(e => new EpisodeSeed(
                    e.RatingKey,
                    e.ParentRatingKey,
                    e.ParentIndex,
                    e.Index,
                    e.Title,
                    e.FilePath));
                var summary = await _libraryScan.ScanLibraryAsync(seeds, settings.MediaRoots, origin: "detected", jobId, scanJobLogs);
                episodeStopwatch.Stop();

                processed += summary.Processed;
                skipped += summary.Skipped;
                errors += summary.Errors;

                Log("info", $"[BIBLIOTECA {lib.Key}] Concluída: processados={summary.Processed} pulados={summary.Skipped} erros={summary.Errors} - {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                Log("info", $"[BIBLIOTECA {lib.Key}] Total - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
            }
            catch (Exception ex)
            {
                errors++;
                Log("error", $"[BIBLIOTECA {lib.Key}] Erro ao escanear: {ex.Message} - {FormatDuration(libStopwatch.Elapsed)}", jobId, scanJobLogs);
            }
        }

        overallStopwatch.Stop();
        Log("info", $"Varredura de marcadores concluída: {processed} processados, {skipped} pulados, {errors} erros - Duração total: {FormatDuration(overallStopwatch.Elapsed)}", jobId, scanJobLogs);
        Log("info", $"═══ FIM MARCADORES - {FormatDuration(overallStopwatch.Elapsed)} ═══", jobId, scanJobLogs);

        return MarkerSyncResult.Ok(processed, skipped, errors);
    }

    private void Log(string level, string message, string? jobId, IScanJobLogStore? scanJobLogs)
    {
        if (!string.IsNullOrEmpty(jobId) && scanJobLogs != null)
        {
            _ = Task.Run(async () => await scanJobLogs.AddLogAsync(jobId, level, message));
        }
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
