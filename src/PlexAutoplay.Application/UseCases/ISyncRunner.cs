namespace PlexAutoplay.Application.UseCases;

/// <summary>
/// Abstraction over FileSystemAwareSyncUseCase.RunAsync para permitir unit testing.
/// FileSystemAwareSyncUseCase é sealed, então não podemos mocká-lo diretamente.
/// </summary>
public interface ISyncRunner
{
    Task<FileSystemAwareSyncUseCase.ScanSummary> RunAsync(
        FileSystemAwareSyncUseCase.SyncRequest request,
        IReadOnlyList<string> mediaRoots,
        CancellationToken ct = default,
        string? eventId = null,
        FileSystemAwareSyncUseCase.ScanForceMode forceMode = FileSystemAwareSyncUseCase.ScanForceMode.Default);
}
