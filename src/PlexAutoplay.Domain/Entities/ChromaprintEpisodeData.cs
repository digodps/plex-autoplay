namespace PlexAutoplay.Domain.Entities;

/// <summary>
/// Região de áudio compartilhada entre dois episódios detectada via Chromaprint.
/// Usado no motor de comparação por temporada.
/// </summary>
public readonly record struct SharedRegion(
    Guid EpisodeId,
    long StartMs,
    long EndMs,
    long DurationMs,
    double Confidence);

/// <summary>
/// Dados mínimos de um episódio necessários para detecção Chromaprint.
/// </summary>
public sealed record ChromaprintEpisodeData(
    Guid EpisodeId,
    string FilePath,
    double DurationSeconds,
    int? EpisodeNumber)
{
    /// <summary>
    /// Número do episódio para ordenação na comparação de temporada.
    /// Episódios sem número são tratados como 0.
    /// </summary>
    public int SortedEpisodeNumber => EpisodeNumber ?? 0;
}
