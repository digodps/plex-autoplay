using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Serviço para detecção de marcadores (intro/credits) em episódios.
/// Extraído de LibraryScanUseCase para reutilização no fluxo unificado.
/// </summary>
public interface IMarkerDetectionService
{
    /// <summary>
    /// Detecta marcadores para um episódio e retorna resultado estruturado.
    /// </summary>
    /// <param name="seed">Dados do episódio.</param>
    /// <param name="mediaRoots">Roots de mídia.</param>
    /// <param name="knownMarkers">
    /// Conjunto pré-computado de RatingKeys que já possuem marcadores.
    /// Quando fornecido, evita queries individuais ao repositório.
    /// </param>
    /// <param name="origin">Origem do marcador.</param>
    /// <param name="ct">Token de cancelamento.</param>
    Task<MarkerDetectionResult> DetectAsync(
        EpisodeSeed seed,
        IReadOnlyList<string> mediaRoots,
        ISet<string>? knownMarkers = null,
        string? origin = null,
        CancellationToken ct = default);
}

/// <summary>
/// Resultado da detecção de marcadores para um episódio.
/// </summary>
public sealed record MarkerDetectionResult(
    bool Success,
    string? MarkerType,        // "intro", "credits", "intro+credits", "none"
    int? IntroStartMs,
    int? IntroEndMs,
    int? CreditsStartMs,
    int? CreditsEndMs,
    string? ErrorMessage,
    string? FilePath)
{
    public static MarkerDetectionResult Detected(
        string markerType,
        int? introStartMs, int? introEndMs,
        int? creditsStartMs, int? creditsEndMs,
        string filePath) =>
        new(true, markerType, introStartMs, introEndMs, creditsStartMs, creditsEndMs, null, filePath);

    public static MarkerDetectionResult Skipped(string reason, string filePath) =>
        new(true, "skipped", null, null, null, null, reason, filePath);

    public static MarkerDetectionResult Failed(string error, string? filePath = null) =>
        new(false, null, null, null, null, null, error, filePath);

    public string ToMarkerDetailsJson() =>
        System.Text.Json.JsonSerializer.Serialize(new
        {
            markerType = MarkerType,
            introStartMs = IntroStartMs,
            introEndMs = IntroEndMs,
            creditsStartMs = CreditsStartMs,
            creditsEndMs = CreditsEndMs
        }, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        });
}