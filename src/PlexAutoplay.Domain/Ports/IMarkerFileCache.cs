namespace PlexAutoplay.Domain.Ports;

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
}
