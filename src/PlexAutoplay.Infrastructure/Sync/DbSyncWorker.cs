namespace PlexAutoplay.Infrastructure.Sync;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Ports;

/// <summary>
/// BackgroundService que faz polling do event queue via ISyncEventStore
/// e delega o processamento de cada evento ao ISyncEventProcessor.
///
/// SRP: Worker SOMENTE cuida do ciclo de vida do serviço e do polling.
/// Toda lógica de processamento é delegada a SyncEventProcessor.
/// </summary>
public class DbSyncWorker : BackgroundService
{
    private readonly ILogger<DbSyncWorker> _logger;
    private readonly ISyncEventStore _eventStore;
    private readonly ISyncEventProcessor _processor;

    public DbSyncWorker(
        ILogger<DbSyncWorker> logger,
        ISyncEventStore eventStore,
        ISyncEventProcessor processor)
    {
        _logger = logger;
        _eventStore = eventStore;
        _processor = processor;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DbSyncWorker iniciado");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var @event = await _eventStore.PopAsync(TimeSpan.FromSeconds(5), stoppingToken);
                if (@event == null) continue;

                await _processor.ProcessAsync(@event, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro no loop principal do DbSyncWorker");
                await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
            }
        }

        _logger.LogInformation("DbSyncWorker encerrado");
    }
}
