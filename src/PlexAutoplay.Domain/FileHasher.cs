namespace PlexAutoplay.Domain;

/// <summary>
/// Utilitário para cálculo de hash SHA-256 de arquivos (primeiros 4KB).
/// Usado pelo cache de arquivos de mídia para detectar mudanças sem ffprobe.
/// </summary>
public static class FileHasher
{
    private const int MaxBytes = 4096; // 4KB

    /// <summary>
    /// Calcula hash SHA256 dos primeiros 4KB de um arquivo.
    /// Retorna string hex minúscula, ou null se o arquivo não existir.
    /// </summary>
    public static async Task<string?> ComputeFileHashAsync(string filePath)
    {
        if (!File.Exists(filePath))
            return null;

        await using var stream = File.OpenRead(filePath);
        var buffer = new byte[Math.Min(MaxBytes, stream.Length)];
        var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length));
        if (bytesRead == 0)
            return null;

        var hash = System.Security.Cryptography.SHA256.HashData(buffer.AsSpan(0, bytesRead));
        return Convert.ToHexStringLower(hash);
    }
}
