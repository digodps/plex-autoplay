namespace PlexAutoplay.Domain.Ports;

using System.Buffers.Binary;

/// <summary>
/// Entry cache para arquivos de mídia — armazena hash SHA256 (primeiros 4KB),
/// tamanho, mtime e timestamp de detecção para evitar ffprobe desnecessário.
/// </summary>
public record FileCacheEntry(
    string FilePath,
    long LastSize,
    string LastHash,
    long LastMtimeTicks,
    DateTime LastDetected);

/// <summary>
/// Entry de fingerprint Chromaprint cacheado.
/// </summary>
public record ChromaprintFingerprintEntry(
    string RatingKey,
    string FileHash,
    byte[] FingerprintData,
    DateTime CreatedAt);

/// <summary>
/// Cache persistente de hashes de arquivos de mídia.
/// Usado para skip de ffprobe quando o arquivo não mudou.
/// </summary>
public interface IMarkerFileCache
{
    /// <summary>
    /// Tenta obter uma entrada do cache para o caminho informado.
    /// Retorna null se não encontrado, caso contrário retorna a entrada.
    /// </summary>
    Task<FileCacheEntry?> TryGetAsync(string filePath);

    /// <summary>
    /// Armazena uma nova entrada no cache.
    /// </summary>
    Task SetAsync(string filePath, long size, string hash, long mtimeTicks, DateTime detected);

    /// <summary>
    /// Remove entradas expiradas (LastDetected > 24h atrás).
    /// </summary>
    Task CleanupAsync();

    // ── Chromaprint Fingerprint Cache ──────────────────────────────────

    /// <summary>
    /// Armazena fingerprint Chromaprint para um episódio.
    /// A chave é ratingKey + file hash — se o arquivo mudou, o cache é invalidado.
    /// </summary>
    Task StoreFingerprintAsync(string ratingKey, string fileHash, uint[] fingerprint, CancellationToken ct = default);

    /// <summary>
    /// Recupera fingerprint cacheado. Retorna null se não há cache válido para o ratingKey.
    /// </summary>
    Task<uint[]?> GetFingerprintAsync(string ratingKey, CancellationToken ct = default);

    /// <summary>
    /// Invalida cache de fingerprint para um episódio.
    /// </summary>
    Task InvalidateFingerprintAsync(string ratingKey, CancellationToken ct = default);

    /// <summary>
    /// Verifica se há fingerprint cacheado para um episódio.
    /// </summary>
    Task<bool> HasFingerprintAsync(string ratingKey, CancellationToken ct = default);
}
