namespace PlexAutoplay.Infrastructure.Sync;

/// <summary>
/// Guarda o CancellationTokenSource do job de sincronização em execução,
/// permitindo cancelamento sob demanda (POST /api/sync/cancel).
/// Apenas um job é processado por vez, então há no máximo uma fonte ativa.
/// </summary>
public sealed class SyncCancellationManager
{
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;
    private string? _jobId;

    /// <summary>
    /// Registra o job que vai iniciar e retorna a fonte de cancelamento vinculada a ele.
    /// Retorna null se outro job já estiver registrado.
    /// </summary>
    public CancellationTokenSource? BeginJob(string jobId)
    {
        lock (_gate)
        {
            if (_cts != null) return null;
            _cts = new CancellationTokenSource();
            _jobId = jobId;
            return _cts;
        }
    }

    /// <summary>
    /// Solicita o cancelamento do job em execução (ou de um job específico).
    /// Retorna false se não houver job em execução.
    /// </summary>
    public bool TryCancel(string? jobId = null)
    {
        lock (_gate)
        {
            if (_cts == null) return false;
            if (jobId != null && !string.Equals(_jobId, jobId, StringComparison.OrdinalIgnoreCase))
                return false;
            _cts.Cancel();
            return true;
        }
    }

    /// <summary>Desregistra o job ao final (concluído, falhou ou cancelado).</summary>
    public void EndJob(string jobId)
    {
        lock (_gate)
        {
            if (_cts != null && string.Equals(_jobId, jobId, StringComparison.OrdinalIgnoreCase))
            {
                _cts.Dispose();
                _cts = null;
                _jobId = null;
            }
        }
    }

    /// <summary>Id do job atualmente em execução, ou null.</summary>
    public string? CurrentJobId
    {
        get { lock (_gate) return _jobId; }
    }
}
