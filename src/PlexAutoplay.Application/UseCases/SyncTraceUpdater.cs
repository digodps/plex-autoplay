using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Helper para atualização de trace do job de sincronização (fire-and-forget).
/// Não bloqueia o fluxo principal de sincronização.
/// </summary>
public static class SyncTraceUpdater
{
    /// <summary>
    /// Atualiza trace do job de forma assíncrona sem aguardar (fire-and-forget).
    /// Exceções são ignoradas para não impactar a sincronização.
    /// </summary>
    public static void UpdateTrace(
        this IScanJobRepository scanJobs,
        string jobId,
        string step,
        string? libraryKey = null,
        string? libraryTitle = null,
        string? seriesKey = null,
        string? seriesTitle = null,
        string? episodeKey = null,
        string? episodeTitle = null,
        int? seasonNumber = null,
        int? episodeNumber = null,
        string? markerStatus = null,
        string? markerDetails = null,
        string? markerError = null,
        int? processedDelta = null,
        int? skippedDelta = null,
        int? errorsDelta = null)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await scanJobs.UpdateTraceAsync(jobId, step, libraryKey, libraryTitle, seriesKey, seriesTitle,
                    episodeKey, episodeTitle, seasonNumber, episodeNumber, markerStatus, markerDetails, markerError,
                    processedDelta, skippedDelta, errorsDelta);
            }
            catch
            {
                // Ignore trace errors - don't block sync
            }
        });
    }
}