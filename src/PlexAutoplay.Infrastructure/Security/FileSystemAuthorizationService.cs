namespace PlexAutoplay.Infrastructure.Security;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;
using PlexAutoplay.Application.DTOs;

/// <summary>
/// Authorizes filesystem access against configured media roots.
/// </summary>
public class FileSystemAuthorizationService : IFileSystemAuthorizationService
{
    private readonly IAppSettingsStore _settingsStore;
    private readonly ILogger<FileSystemAuthorizationService> _logger;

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

        var settings = await _settingsStore.GetAsync();
        var mediaRoots = settings.MediaRoots;

        if (mediaRoots == null || mediaRoots.Count == 0)
        {
            _logger.LogWarning("Filesystem access attempted but no media roots configured");
            return FileSystemAuthorizationResult.NotConfigured();
        }

        // Normalize the requested path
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

        // Check if the normalized path is within any media root
        foreach (var mediaRoot in mediaRoots)
        {
            if (string.IsNullOrWhiteSpace(mediaRoot))
            {
                continue;
            }

            string normalizedMediaRoot;
            try
            {
                normalizedMediaRoot = Path.GetFullPath(mediaRoot);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to normalize media root: {MediaRoot}", mediaRoot);
                continue;
            }

            // Ensure media root ends with separator for proper prefix matching
            if (!normalizedMediaRoot.EndsWith(Path.DirectorySeparatorChar))
            {
                normalizedMediaRoot += Path.DirectorySeparatorChar;
            }

            // Check if requested path starts with media root
            if (normalizedPath.StartsWith(normalizedMediaRoot, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Filesystem access allowed: {Path} within media root {MediaRoot}", normalizedPath, normalizedMediaRoot);
                return FileSystemAuthorizationResult.Allowed(normalizedPath);
            }
        }

        _logger.LogWarning("Filesystem access denied: {Path} not within any configured media root", normalizedPath);
        return FileSystemAuthorizationResult.Denied($"Path '{requestedPath}' is not within any configured media root");
    }
}