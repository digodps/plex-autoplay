namespace PlexAutoplay.Application.UseCases;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Resultado da análise Black Frame para detecção de créditos.
/// </summary>
public sealed record BlackFrameDetectionResult(
    bool HasDetection,
    long? StartMs,
    long? EndMs,
    string? Kind,
    string EpisodeId,
    string? FilePath,
    string? ErrorMessage)
{
    /// <summary>
    /// Resultado indicando que nenhum credits foi detectado.
    /// </summary>
    public static BlackFrameDetectionResult NoDetection(string episodeId, string? filePath = null) =>
        new(false, null, null, null, episodeId, filePath, null);

    /// <summary>
    /// Resultado indicando credits detectados.
    /// </summary>
    public static BlackFrameDetectionResult Detected(
        string episodeId, string? filePath,
        long startMs, long endMs, string kind) =>
        new(true, startMs, endMs, kind, episodeId, filePath, null);

    /// <summary>
    /// Resultado indicando falha na detecção.
    /// </summary>
    public static BlackFrameDetectionResult Failed(
        string episodeId, string? filePath, string error) =>
        new(false, null, null, null, episodeId, filePath, error);
}

/// <summary>
/// Interface para o serviço de detecção de créditos via Black Frame.
/// </summary>
public interface IBlackFrameDetectionService
{
    /// <summary>
    /// Analisa a janela de créditos de um episódio.
    /// </summary>
    Task<BlackFrameDetectionResult> AnalyzeCreditsAsync(
        string filePath,
        long episodeDurationMs,
        string ratingKey,
        long? creditsWindowStartMs = null,
        CancellationToken ct = default);
}
