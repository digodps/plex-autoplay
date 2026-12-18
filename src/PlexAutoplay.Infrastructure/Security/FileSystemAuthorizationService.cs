namespace PlexAutoplay.Infrastructure.Security;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.DTOs;
using System.Threading;

/// <summary>
/// Authorizes filesystem access against configured media roots.
/// The browse scope is the deepest common ancestor of all media roots:
/// the settings file picker can navigate that subtree (so new sibling
/// roots can be discovered and added) without exposing the rest of the
/// filesystem. When the roots share no ancestor, access is restricted
/// to the existing roots only.
/// </summary>
public class FileSystemAuthorizationService : IFileSystemAuthorizationService
{
    private readonly IAppSettingsStore _settingsStore;
    private readonly ILogger<FileSystemAuthorizationService> _logger;

    // Singleton: o aviso do caso degenerado dispara uma vez por processo
    // (não por request — o endpoint é caminho quente do seletor de mídia)
    private int _degenerateScopeWarned;

    public FileSystemAuthorizationService(IAppSettingsStore settingsStore, ILogger<FileSystemAuthorizationService> logger)
    {
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public async Task<FileSystemAuthorizationResult> AuthorizePathAsync(string requestedPath)
    {
        if (string.IsNullOrWhiteSpace(requestedPath))
        {
            return FileSystemAuthorizationResult.Denied("Path cannot be empty");
        }

        // Normalize the requested path (also neutralizes ".." traversal)
        string normalizedPath;
        try
        {
            normalizedPath = Path.GetFullPath(requestedPath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to normalize path: {Path}", requestedPath);
            return FileSystemAuthorizationResult.Denied("Invalid path format");
        }

        var settings = await _settingsStore.GetAsync();
        var mediaRoots = settings.MediaRoots;

        if (mediaRoots == null || mediaRoots.Count == 0)
        {
            _logger.LogWarning("Filesystem access attempted but no media roots configured");
            return FileSystemAuthorizationResult.NotConfigured();
        }

        var normalizedRoots = NormalizeRoots(mediaRoots);

        if (normalizedRoots.Count == 0)
        {
            _logger.LogWarning("Filesystem access attempted but no valid media roots configured");
            return FileSystemAuthorizationResult.NotConfigured();
        }

        // Browse scope: the deepest common ancestor of all media roots.
        var browseBase = ComputeCommonAncestor(normalizedRoots);

        if (browseBase != Path.DirectorySeparatorChar.ToString())
        {
            if (IsWithin(normalizedPath, browseBase))
            {
                _logger.LogDebug("Filesystem access allowed: {Path} within browse base {Base}", normalizedPath, browseBase);
                return FileSystemAuthorizationResult.Allowed(normalizedPath);
            }

            _logger.LogWarning("Filesystem access denied: {Path} outside browse base {Base}", normalizedPath, browseBase);
            return FileSystemAuthorizationResult.Denied($"Path '{requestedPath}' is outside the configured media area");
        }

        // Degenerate case: roots share no ancestor — restrict to the existing roots.
        return TryAuthorizeWithinExistingRoots(requestedPath, normalizedPath, normalizedRoots);
    }

    private FileSystemAuthorizationResult TryAuthorizeWithinExistingRoots(
        string requestedPath, string normalizedPath, List<string> normalizedRoots)
    {
        // The roots share no ancestor (e.g. /mnt/a + /opt/b). Do not allow
        // unrestricted listing; restrict access to the existing roots only.
        WarnDegenerateScopeOnce();

        foreach (var mediaRoot in normalizedRoots)
        {
            if (IsWithin(normalizedPath, mediaRoot))
            {
                _logger.LogDebug("Filesystem access allowed: {Path} within media root {MediaRoot}", normalizedPath, mediaRoot);
                return FileSystemAuthorizationResult.Allowed(normalizedPath);
            }
        }

        _logger.LogWarning("Filesystem access denied: {Path} not within any configured media root", requestedPath);
        return FileSystemAuthorizationResult.Denied($"Path '{requestedPath}' is not within any configured media root");
    }

    private List<string> NormalizeRoots(IEnumerable<string> mediaRoots)
    {
        var normalizedRoots = new List<string>();
        foreach (var mediaRoot in mediaRoots)
        {
            if (string.IsNullOrWhiteSpace(mediaRoot))
            {
                continue;
            }

            try
            {
                normalizedRoots.Add(Path.GetFullPath(mediaRoot.Trim()));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to normalize media root: {MediaRoot}", mediaRoot);
            }
        }

        return normalizedRoots;
    }

    private void WarnDegenerateScopeOnce()
    {
        if (Interlocked.CompareExchange(ref _degenerateScopeWarned, 1, 0) == 0)
        {
            _logger.LogWarning(
                "Media roots have no shared parent; filesystem browsing is restricted to the configured roots only");
        }
    }

    private static bool IsWithin(string path, string baseDir)
    {
        // Exact match (case-insensitive) or prefix match WITH separator
        // (avoids the "/mediaX" trap)
        if (path.Equals(baseDir, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var prefix = baseDir.EndsWith(Path.DirectorySeparatorChar)
            ? baseDir
            : baseDir + Path.DirectorySeparatorChar;
        return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Deepest common ancestor of the given normalized absolute paths
    /// (segment-based, case-insensitive). Returns "/" when there is no
    /// shared ancestor segment.
    /// </summary>
    private static string ComputeCommonAncestor(List<string> normalizedRoots)
    {
        var common = normalizedRoots[0].Split(
            Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);

        for (var i = 1; i < normalizedRoots.Count && common.Length > 0; i++)
        {
            var other = normalizedRoots[i].Split(
                Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
            var limit = Math.Min(common.Length, other.Length);
            var match = 0;
            for (var j = 0; j < limit; j++)
            {
                if (common[j].Equals(other[j], StringComparison.OrdinalIgnoreCase))
                {
                    match = j + 1;
                }
                else
                {
                    break;
                }
            }

            common = common.Take(match).ToArray();
        }

        return common.Length == 0
            ? Path.DirectorySeparatorChar.ToString()
            : Path.DirectorySeparatorChar + string.Join("/", common);
    }
}
