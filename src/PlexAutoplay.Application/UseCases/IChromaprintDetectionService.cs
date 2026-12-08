namespace PlexAutoplay.Application.UseCases;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Resultado da análise Chromaprint para um episódio.
/// </summary>
public sealed record ChromaprintDetectionResult(
    bool HasIntros,
    bool HasCredits,
    long? IntroStartMs,
    long? IntroEndMs,
    long? CreditsStartMs,
    long? CreditsEndMs,
    Guid EpisodeId,
    string? FilePath,
    int? EpisodeNumber)
{
    /// <summary>
    /// Cria resultado indicando que não foi possível extrair fingerprint.
    /// </summary>
    public static ChromaprintDetectionResult NoFingerprint(ChromaprintEpisodeData episode) =>
        new(false, false, null, null, null, null, episode.EpisodeId, episode.FilePath, episode.EpisodeNumber);

    /// <summary>
    /// Cria resultado com intros/credits detectados.
    /// </summary>
    public static ChromaprintDetectionResult Detected(
        ChromaprintEpisodeData episode,
        long? introStartMs, long? introEndMs,
        long? creditsStartMs, long? creditsEndMs) =>
        new(
            introStartMs.HasValue,
            creditsStartMs.HasValue,
            introStartMs, introEndMs,
            creditsStartMs, creditsEndMs,
            episode.EpisodeId,
            episode.FilePath,
            episode.EpisodeNumber);
}

/// <summary>
/// Interface para o serviço de detecção de marcadores via Chromaprint.
/// </summary>
public interface IChromaprintDetectionService
{
    /// <summary>
    /// Analisa uma temporada inteira para detectar intros/credits via Chromaprint.
    /// Realiza comparação par-a-par de todos os episódios da temporada.
    /// </summary>
    /// <param name="seriesRatingKey">RatingKey da série.</param>
    /// <param name="seasonNumber">Número da temporada.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Resultados de detecção por episódio.</returns>
    Task<IReadOnlyList<ChromaprintDetectionResult>> AnalyzeSeasonAsync(
        string seriesRatingKey,
        int seasonNumber,
        CancellationToken ct = default);
}
