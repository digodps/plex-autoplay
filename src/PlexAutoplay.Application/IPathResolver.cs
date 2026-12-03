namespace PlexAutoplay.Application;

/// <summary>
/// Porta para resolver o caminho local de um arquivo reportado pelo Plex,
/// considerando as raízes de mídia configuradas pelo usuário.
/// </summary>
public interface IPathResolver
{
    string Resolve(IReadOnlyList<string> mediaRoots, string plexFilePath);
}
