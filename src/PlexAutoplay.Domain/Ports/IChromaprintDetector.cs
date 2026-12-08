namespace PlexAutoplay.Domain.Ports;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Extrai fingerprints Chromaprint de arquivos de áudio/vídeo e compara fingerprints
/// entre episódios para detectar intros e créditos por similaridade de áudio.
/// Implementado via CLI fpcalc (chromaprint-tools) para máxima compatibilidade.
/// </summary>
public interface IChromaprintDetector
{
    /// <summary>
    /// Verifica se o fpcalc (chromaprint CLI) está disponível no ambiente.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Extrai fingerprint Chromaprint de um arquivo de mídia.
    /// </summary>
    /// <param name="filePath">Caminho do arquivo de áudio/vídeo.</param>
    /// <param name="ct">Token de cancelamento.</param>
    /// <returns>Fingerprints como array de uint (pontos chromaprint).</returns>
    Task<uint[]> FingerprintAsync(string filePath, CancellationToken ct = default);

    /// <summary>
    /// Compara fingerprints de dois episódios usando índice invertido + shift alignment.
    /// Retorna todas as regiões de áudio compartilhadas entre os dois episódios.
    /// </summary>
    /// <param name="episodeA">ID do episódio A.</param>
    /// <param name="fingerprintA">Fingerprint do episódio A.</param>
    /// <param name="episodeB">ID do episódio B.</param>
    /// <param name="fingerprintB">Fingerprint do episódio B.</param>
    /// <returns>Regiões compartilhadas (início, fim, duração, confiança).</returns>
    IReadOnlyList<SharedRegion> CompareFingerprints(
        Guid episodeA, uint[] fingerprintA,
        Guid episodeB, uint[] fingerprintB);
}
