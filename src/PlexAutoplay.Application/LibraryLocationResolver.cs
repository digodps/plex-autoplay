

namespace PlexAutoplay.Application;

/// <summary>
/// Resolve o mapeamento de MediaRoots para bibliotecas Plex usando Location[].path.
/// Suporta prefix matching (MediaRoot é prefix de Location e vice-versa).
/// </summary>
public class LibraryLocationResolver
{
    private readonly Dictionary<string, PlexLibraryDto> _rootToLibrary = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PlexLibraryDto> _libraryLocations = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Constrói o mapa de MediaRoots para bibliotecas Plex.
    /// Para cada MediaRoot, verifica se há uma biblioteca cuja Location é prefix ou contém o MediaRoot.
    /// </summary>
    public void Build(IReadOnlyList<string> mediaRoots, IReadOnlyList<PlexLibraryDto> libraries)
    {
        _rootToLibrary.Clear();
        _libraryLocations.Clear();

        foreach (var mediaRoot in mediaRoots)
        {
            var normalizedRoot = Normalize(mediaRoot);
            if (string.IsNullOrEmpty(normalizedRoot))
                continue;

            PlexLibraryDto? matched = null;

            foreach (var lib in libraries)
            {
                if (lib.Locations == null || lib.Locations.Count == 0)
                    continue;

                foreach (var location in lib.Locations)
                {
                    if (string.IsNullOrEmpty(location))
                        continue;

                    var normalizedLoc = Normalize(location);
                    if (string.IsNullOrEmpty(normalizedLoc))
                        continue;

                    // Match 1: MediaRoot é prefix de Location (ex: /media → /media/Animes)
                    if (normalizedLoc.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                    {
                        if (matched == null)
                        {
                            matched = lib;
                        }
                    }

                    // Match 2: Location é prefix de MediaRoot (ex: /media/Animes → /media/Animes/S01)
                    if (normalizedRoot.StartsWith(normalizedLoc, StringComparison.OrdinalIgnoreCase))
                    {
                        if (matched == null)
                        {
                            matched = lib;
                        }
                    }
                }
            }

            if (matched != null)
            {
                _rootToLibrary[normalizedRoot] = matched;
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
