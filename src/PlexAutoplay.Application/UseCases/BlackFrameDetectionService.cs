namespace PlexAutoplay.Application.UseCases;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

/// <summary>
/// Serviço de alto nível para detecção de créditos via Black Frame analysis.
/// Orquestra a análise de keyframes na janela de créditos de cada episódio.
/// Baseado na estratégia do Intro Skipper BlackFrameAnalyzer.
/// </summary>
public sealed class BlackFrameDetectionService : IBlackFrameDetectionService
{
    private readonly IBlackFrameDetector _detector;
    private readonly ILogger<BlackFrameDetectionService> _logger;

    public BlackFrameDetectionService(
        IBlackFrameDetector detector,
        ILogger<BlackFrameDetectionService> logger)
    {
        _detector = detector;
        _logger = logger;
    }

    /// <summary>
    /// Analisa a janela de créditos de um episódio para detectar roll/card credits.
    /// </summary>
    /// <param name="filePath">Caminho do arquivo de vídeo.</param>
    /// <param name="episodeDurationMs">Duração total do episódio em ms.</param>
    /// <param name="ratingKey">RatingKey para log/contexto.</param>
    /// <param name="creditsWindowStartMs">Início da janela de créditos (opcional).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Segmentos de créditos detectados.</returns>
    public async Task<BlackFrameDetectionResult> AnalyzeCreditsAsync(
        string filePath,
        long episodeDurationMs,
        string ratingKey,
        long? creditsWindowStartMs = null,
        CancellationToken ct = default)
    {
        if (!_detector.IsAvailable)
        {
            _logger.LogDebug("[BlackFrame] FFmpeg indisponível — pulando análise de créditos de {RatingKey}", ratingKey);
            return BlackFrameDetectionResult.NoDetection(ratingKey, filePath);
        }

        if (!File.Exists(filePath))
        {
            _logger.LogWarning("[BlackFrame] Arquivo não encontrado: {FilePath}", filePath);
            return BlackFrameDetectionResult.Failed(ratingKey, filePath, "file not found");
        }

        var segments = await _detector.DetectCreditsAsync(filePath, episodeDurationMs, creditsWindowStartMs, ct);

        if (segments.Count == 0)
            return BlackFrameDetectionResult.NoDetection(ratingKey, filePath);

        var rollCredits = segments.Where(s => s.Kind == "roll_credits").ToList();
        var cardCredits = segments.Where(s => s.Kind == "card").ToList();

        // Selecionar melhor credits: prefer roll_credits sobre card
        var best = rollCredits.Count > 0
            ? rollCredits.OrderByDescending(s => s.DurationMs).First()
            : cardCredits.OrderByDescending(s => s.DurationMs).First();

        _logger.LogInformation("[BlackFrame] Créditos detectados em {RatingKey}: {StartMs}-{EndMs} ({Duration}s, tipo={Kind})",
            ratingKey, best.StartMs, best.EndMs, best.DurationMs / 1000.0, best.Kind);

        return BlackFrameDetectionResult.Detected(
            ratingKey, filePath,
            best.StartMs, best.EndMs, best.Kind);
    }
}
