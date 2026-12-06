namespace PlexAutoplay.Infrastructure.Sync;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Persistence.Repositories;

// ISyncRequestFactory está em PlexAutoplay.Application.UseCases (using já incluso)

/// <summary>
/// Responsabilidade única: orquestrar retry, processamento e falha permanente de eventos.
/// </summary>
public interface ISyncEventProcessor
{
    Task ProcessAsync(SyncEvent @event, CancellationToken ct = default);
}

/// <summary>
/// Processador de eventos de sincronização com retry logic.
///
/// FIX (Clean Code #1): Inject specific dependencies instead of IServiceProvider.
/// Enables unit testing without a DI container and follows DIP.
/// </summary>
public class SyncEventProcessor : ISyncEventProcessor
{
    private readonly ILogger<SyncEventProcessor> _logger;
    private readonly ISyncEventStore _eventStore;
    private readonly IAppSettingsStore _settings;
    private readonly FileSystemAwareSyncUseCase _syncUseCase;
    private readonly ISyncRequestFactory _requestFactory;
    private readonly IScanJobRepository _scanJobs;
    private readonly int _maxRetries;

    public SyncEventProcessor(
        ILogger<SyncEventProcessor> logger,
        ISyncEventStore eventStore,
        IAppSettingsStore settings,
        FileSystemAwareSyncUseCase syncUseCase,
        ISyncRequestFactory requestFactory,
        IScanJobRepository scanJobs,
        IConfiguration config)
    {
        _logger = logger;
        _eventStore = eventStore;
        _settings = settings;
        _syncUseCase = syncUseCase;
        _requestFactory = requestFactory;
        _scanJobs = scanJobs;
        _maxRetries = config.GetValue<int>("SyncEventMaxRetries", 3);
    }

    public async Task ProcessAsync(SyncEvent @event, CancellationToken ct = default)
    {
        var retryCount = @event.RetryCount ?? 0;

        try
        {
            await ProcessEventAsync(@event, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao processar evento {EventId} (tentativa {RetryCount}/{MaxRetries})",
                @event.EventId, retryCount, _maxRetries);

            if (retryCount >= _maxRetries)
            {
                await HandlePermanentFailureAsync(@event, ex.Message, ct);
                return;
            }

            var retryEvent = @event with { RetryCount = retryCount + 1 };
            await _eventStore.PushAsync(retryEvent, ct);
            _logger.LogWarning("Evento {EventId} re-enfileirado (tentativa {RetryCount})",
                @event.EventId, retryCount + 1);

            var backoff = TimeSpan.FromMilliseconds(Math.Pow(2, retryCount) * 100);
            await Task.Delay(backoff, ct);
        }
    }

    private async Task ProcessEventAsync(SyncEvent @event, CancellationToken ct)
    {
        var appSettings = await _settings.GetAsync();
        var mediaRoots = appSettings.MediaRoots;

        var request = _requestFactory.Create(@event);

        // Serialize DB writes through the guard — ensures only one SQLite
        // connection is active at a time within the worker
        await SQLiteConnectionGuard.ExecuteWithGuard(async () =>
        {
            var forceMode = (@event.ScanForce switch
            {
                PlexAutoplay.Domain.Events.ScanForceMode.ForceAll => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.ForceAll,
                PlexAutoplay.Domain.Events.ScanForceMode.DeltaOnly => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.DeltaOnly,
                PlexAutoplay.Domain.Events.ScanForceMode.PartialOnly => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.PartialOnly,
                null => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.Default,
                _ => PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.Default
            }) ?? PlexAutoplay.Application.UseCases.FileSystemAwareSyncUseCase.ScanForceMode.Default;
            await _syncUseCase.RunAsync(request, mediaRoots, ct, @event.EventId, forceMode);
        });
    }

    private async Task HandlePermanentFailureAsync(SyncEvent @event, string errorMessage, CancellationToken ct)
    {
        _logger.LogError("Evento {EventId} falhou após {MaxRetries} tentativas — descartando",
            @event.EventId, _maxRetries);

        // FIX (Clean Code #2): Use @event.JobId for job lookup, not EventId.
        // EventId is a trace ID (GUID hex); JobId is the ScanJob PK.
        if (!string.IsNullOrEmpty(@event.JobId))
        {
            var job = await _scanJobs.GetAsync(@event.JobId);
            if (job != null)
            {
                job.Status = "failed";
                job.ErrorMessage = $"Processing failed after {_maxRetries} retries: {errorMessage}";
                job.UpdatedAt = DateTime.UtcNow;
                await _scanJobs.UpdateAsync(job);
            }
        }
    }
}
