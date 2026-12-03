using System.Globalization;

namespace PlexAutoplay.Application;

/// <summary>
/// Resolve o mapeamento de MediaRoots para bibliotecas Plex usando Location[].path.
/// Suporta:
///  1. Prefix matching direto (MediaRoot é prefix de Location e vice-versa)
///  2. Cross-namespace suffix matching (ex: /mnt/media/Animes ↔ /Media/Animes)
/// </summary>
public class LibraryLocationResolver
{
    private readonly Dictionary<string, PlexLibraryDto> _rootToLibrary = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PlexLibraryDto> _libraryLocations = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PlexLibraryDto> _suffixMap = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _mediaRoots = new();

    /// <summary>
    /// Constrói o mapa de MediaRoots para bibliotecas Plex.
    /// </summary>
    public void Build(IReadOnlyList<string> mediaRoots, IReadOnlyList<PlexLibraryDto> libraries)
    {
        _rootToLibrary.Clear();
        _libraryLocations.Clear();
        _suffixMap.Clear();
        _mediaRoots.Clear();

        foreach (var mediaRoot in mediaRoots)
        {
            var normalizedRoot = Normalize(mediaRoot);
            if (string.IsNullOrEmpty(normalizedRoot))
                continue;

            _mediaRoots.Add(normalizedRoot);

            PlexLibraryDto? matched = null;

            // Primeiro: tenta match direto (prefix/suffix)
            foreach (var lib in libraries)
            {
                if (matched != null) break;

                if (lib.Locations == null || lib.Locations.Count == 0)
                    continue;

                foreach (var location in lib.Locations)
                {
                    if (matched != null) break;
                    if (string.IsNullOrEmpty(location)) continue;

                    var normalizedLoc = Normalize(location);
                    if (string.IsNullOrEmpty(normalizedLoc)) continue;

                    // Match 1: MediaRoot é prefix de Location (ex: /media → /media/Animes)
                    if (normalizedLoc.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        matched = lib;
                        break;
                    }

                    // Match 2: Location é prefix de MediaRoot (ex: /media/Animes → /media/Animes/S01)
                    if (normalizedRoot.StartsWith(normalizedLoc, StringComparison.OrdinalIgnoreCase))
                    {
                        matched = lib;
                        break;
                    }
                }
            }

            // Segundo: tenta cross-namespace suffix (ex: /mnt/media/Animes ↔ /Media/Animes)
            if (matched == null)
            {
                var rootSuffix = RelativeSuffix(normalizedRoot);
                if (!string.IsNullOrEmpty(rootSuffix))
                {
                    foreach (var lib in libraries)
                    {
                        if (lib.Locations == null) continue;

                        foreach (var location in lib.Locations)
                        {
                            if (string.IsNullOrEmpty(location)) continue;
                            var normalizedLoc = Normalize(location);
                            if (string.IsNullOrEmpty(normalizedLoc)) continue;

                            var locSuffix = RelativeSuffix(normalizedLoc);
                            if (rootSuffix.Equals(locSuffix, StringComparison.OrdinalIgnoreCase))
                            {
                                matched = lib;
                                break;
                            }
                        }

                        if (matched != null) break;
                    }
                }
            }

            if (matched != null)
            {
                _rootToLibrary[normalizedRoot] = matched;
                var suffix = RelativeSuffix(normalizedRoot);
                if (!string.IsNullOrEmpty(suffix))
                {
                    _suffixMap[suffix] = matched;
                }
            }
        }

        // Indexar bibliotecas por todas as suas locations para lookup reverso
        foreach (var lib in libraries)
        {
            if (lib.Locations != null)
            {
                foreach (var loc in lib.Locations.Where(l => !string.IsNullOrEmpty(l)))
                {
                    _libraryLocations[NormPath(loc)!] = lib;
                }
            }
        }
    }

    /// <summary>
    /// Encontra a biblioteca Plex correspondente a um caminho de arquivo.
    /// </summary>
    public PlexLibraryDto? Resolve(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
            return null;

        var normalized = Normalize(filePath);
        if (string.IsNullOrEmpty(normalized))
            return null;

        // Busca direta na biblioteca (para MediaRoots já mapeados)
        if (_rootToLibrary.TryGetValue(normalized, out var directMatch))
            return directMatch;

        // Busca por prefix: verifica se filePath está sob algum MediaRoot mapeado
        PlexLibraryDto? bestMatch = null;
        int bestMatchLength = 0;

        foreach (var kvp in _rootToLibrary)
        {
            if (normalized.StartsWith(kvp.Key, StringComparison.OrdinalIgnoreCase) && kvp.Key.Length > bestMatchLength)
            {
                bestMatch = kvp.Value;
                bestMatchLength = kvp.Key.Length;
            }
        }

        if (bestMatch != null)
            return bestMatch;

        // Busca por suffix: verifica se o caminho do arquivo está sob o suffix mapeado
        // Ex: /mnt/media/Animes/Season 01/S01E01.mkv → suffix "Animes" → lookup
        var fileSuffix = RelativeSuffix(normalized);
        if (_suffixMap.TryGetValue(fileSuffix, out var suffixMatch))
        {
            return suffixMatch;
        }

        // Busca por prefix no suffix: verifica se fileSuffix começa com algum suffix mapeado
        foreach (var kvp in _suffixMap)
        {
            if (fileSuffix.StartsWith(kvp.Key, StringComparison.OrdinalIgnoreCase) && kvp.Key.Length > bestMatchLength)
            {
                bestMatch = kvp.Value;
                bestMatchLength = kvp.Key.Length;
            }
        }

        if (bestMatch != null)
            return bestMatch;

        // Busca reversa: filePath → location → biblioteca
        if (_libraryLocations.TryGetValue(normalized, out var reverseMatch))
            return reverseMatch;

        // Busca por prefix nas locations
        foreach (var kvp in _libraryLocations)
        {
            if (normalized.StartsWith(kvp.Key, StringComparison.OrdinalIgnoreCase) && kvp.Key.Length > bestMatchLength)
            {
                bestMatch = kvp.Value;
                bestMatchLength = kvp.Key.Length;
            }
        }

        return bestMatch;
    }

    /// <summary>
    /// Encontra todas as bibliotecas Plex correspondentes a um caminho.
    /// Útil quando um MediaRoot contém múltiplas bibliotecas.
    /// </summary>
    public IReadOnlyList<PlexLibraryDto> ResolveAll(string filePath)
    {
        var resolved = Resolve(filePath);
        return resolved != null ? new[] { resolved } : Array.Empty<PlexLibraryDto>();
    }

    /// <summary>
    /// Retorna o número de MediaRoots mapeados para bibliotecas Plex.
    /// </summary>
    public int MappedRootCount => _rootToLibrary.Count;

    /// <summary>
    /// Extrai o último componente do caminho (suffix).
    /// Ex: "/mnt/media/Animes" → "Animes"
    ///      "/mnt/media/Animes/Season 01" → "Season 01"
    /// </summary>
    private static string? RelativeSuffix(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        var parts = path.Split('/', '\\');
        var lastNonEmpty = parts.Reverse().FirstOrDefault(p => !string.IsNullOrWhiteSpace(p));
        return string.IsNullOrEmpty(lastNonEmpty) ? null : lastNonEmpty;
    }

    private static string? Normalize(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        var normalized = path.Trim().TrimEnd('/', '\\');
        normalized = normalized.Replace('\\', '/');

        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static string? NormPath(string path) => Normalize(path);
}
