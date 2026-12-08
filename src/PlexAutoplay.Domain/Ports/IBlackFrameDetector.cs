namespace PlexAutoplay.Domain.Ports;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Analisa frames de vídeo (keyframes) na janela de créditos para detectar
/// roll credits (texto rolando sobre fundo preto) e card credits (fundo uniforme).
/// Implementado via FFmpeg pipe de keyframes.
/// </summary>
public interface IBlackFrameDetector
{
    /// <summary>
    /// Verifica se o FFmpeg suporta análise de black frame.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Analisa a janela de créditos de um episódio para detectar roll credits.
    /// </summary>
    /// <param name="filePath">Caminho do arquivo de vídeo.</param>
    /// <param name="episodeDurationMs">Duração total do episódio em milissegundos.</param>
    /// <param name="creditsWindowStartMs">Início da janela de créditos (opcional, default = últimos 5 min).</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Segmentos de frames pretos detectados como créditos.</returns>
    Task<IReadOnlyList<BlackFrameSegment>> DetectCreditsAsync(
        string filePath,
        long episodeDurationMs,
        long? creditsWindowStartMs = null,
        CancellationToken ct = default);
}
