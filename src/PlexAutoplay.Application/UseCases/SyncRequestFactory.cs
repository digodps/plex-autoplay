namespace PlexAutoplay.Application.UseCases;

using PlexAutoplay.Domain.Events;

/// <summary>
/// Fábrica para criar SyncRequest a partir de SyncEvent (coesão por abstração — SOLID #4).
/// </summary>
public interface ISyncRequestFactory
{
    FileSystemAwareSyncUseCase.SyncRequest Create(SyncEvent @event);
}

public class SyncRequestFactory : ISyncRequestFactory
{
    public FileSystemAwareSyncUseCase.SyncRequest Create(SyncEvent @event)
    {
        return new FileSystemAwareSyncUseCase.SyncRequest(
            @event.Type.ToSyncMode(),
            @event.LibraryKey,
            @event.SeriesKey,
            @event.EpisodeKey);
    }
}

/// <summary>
/// Extension methods for SyncEventType.
/// </summary>
public static class SyncEventTypeExtensions
{
    /// <summary>
    /// Maps a SyncEventType to the corresponding FileSystemAwareSyncUseCase.SyncMode.
    /// </summary>
    public static FileSystemAwareSyncUseCase.SyncMode ToSyncMode(this SyncEventType type)
        => type switch
        {
            SyncEventType.FullSync => FileSystemAwareSyncUseCase.SyncMode.All,
            SyncEventType.LibrarySync => FileSystemAwareSyncUseCase.SyncMode.Library,
            SyncEventType.SeriesSync => FileSystemAwareSyncUseCase.SyncMode.Series,
            SyncEventType.EpisodeSync => FileSystemAwareSyncUseCase.SyncMode.DeltaEpisode,
            _ => throw new System.ArgumentOutOfRangeException(nameof(type), $"Unknown SyncEventType: {type}")
        };

    /// <summary>
    /// Maps a Domain.ScanForceMode to the Application.ScanForceMode.
    /// </summary>
    public static PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode? ToScanForceMode(
        this PlexAutoplay.Domain.Events.ScanForceMode? mode)
        => mode switch
        {
            PlexAutoplay.Domain.Events.ScanForceMode.Default => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.Default,
            PlexAutoplay.Domain.Events.ScanForceMode.ForceAll => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.ForceAll,
            PlexAutoplay.Domain.Events.ScanForceMode.DeltaOnly => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.DeltaOnly,
            PlexAutoplay.Domain.Events.ScanForceMode.PartialOnly => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.PartialOnly,
            null => null,
            _ => null
        };
}
