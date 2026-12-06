using System.Collections.Generic;
using System.Threading.Tasks;

namespace PlexAutoplay.Domain.Ports;

/// <summary>Porta para persistência e recuperação de jobs de varredura.</summary>
public interface IScanJobRepository
{
    /// <summary>Adiciona novo job.</summary>
    Task AddAsync(ScanJob job);
    /// <summary>Obtém job pelo ID.</summary>
    Task<ScanJob?> GetAsync(string jobId);
    /// <summary>Obtém job mais recente.</summary>
    Task<ScanJob?> GetLatestAsync();
    /// <summary>Lista todos os jobs (ordenado por CreatedAt Desc).</summary>
    Task<IEnumerable<ScanJob>> GetAllAsync();
    /// <summary>Lista histórico paginado de jobs.</summary>
    Task<List<ScanJob>> GetHistoryAsync(int page = 1, int pageSize = 100);
    /// <summary>Atualiza status e contadores do job.</summary>
    Task UpdateAsync(ScanJob job);
    /// <summary>Remove todos os jobs e seus logs.</summary>
    Task<int> ClearJobsAsync();
    /// <summary>Marca jobs travados do serviço anterior (running/queued) como interrupted.</summary>
    Task<int> MarkInterruptedJobsAsync();

    /// <summary>Obtém próximo job na fila (status=queued), priorizando manuais.</summary>
    Task<ScanJob?> GetQueuedAsync();

    /// <summary>Remove jobs manuais pendentes (queued/running) para evitar duplicatas.</summary>
    Task<int> RemovePendingManualJobsAsync();

    /// <summary>Remove jobs watcher pendentes (queued) para evitar duplicatas.</summary>
    Task<int> RemovePendingWatcherJobsAsync();

    /// <summary>Obtém job por ID.</summary>
    Task<ScanJob?> GetByIdAsync(string jobId);

    /// <summary>Obtém job ativo (running/queued) ou o mais recente não finalizado.</summary>
    Task<ScanJob?> GetActiveOrLatestAsync();

    /// <summary>Atualiza campos de trace do job (fire-and-forget otimizado).</summary>
    Task UpdateTraceAsync(string jobId, string step, string? libraryKey = null, string? libraryTitle = null,
        string? seriesKey = null, string? seriesTitle = null,
        string? episodeKey = null, string? episodeTitle = null,
        int? seasonNumber = null, int? episodeNumber = null,
        string? markerStatus = null, string? markerDetails = null, string? markerError = null,
        int? processedDelta = null, int? skippedDelta = null, int? errorsDelta = null);

    /// <summary>
    /// Remove jobs pendentes de uma origem específica (websocket, watcher, manual).
    /// Usado para coordenação entre fontes de jobs (ex: full sync agendada remove jobs delta pendentes).
    /// </summary>
    Task<int> RemovePendingJobsBySourceAsync(string triggerType);

    /// <summary>
    /// Verifica se existe job pendente (queued/running) do mesmo tipo com o mesmo identifier.
    /// Usa CurrentEpisodeKey ou CurrentLibraryKey para identificação.
    /// </summary>
    Task<bool> HasPendingJobAsync(string triggerType, string identifier);

    /// <summary>
    /// Remove jobs pendentes (queued) da mesma série (CurrentSeriesKey).
    /// Usado para dedup de jobs DeltaEpisode da mesma série.
    /// </summary>
    /// <param name="seriesKey">RatingKey da série</param>
    /// <param name="excludeJobId">Job ID para excluir da remoção (o job atual)</param>
    /// <returns>Número de jobs removidos</returns>
    Task<int> RemovePendingJobsBySeriesAsync(string seriesKey, string? excludeJobId = null);

    /// <summary>
    /// Cancela um job ativo (running ou queued), atualizando o status para "cancelled".
    /// </summary>
    /// <param name="jobId">Job ID a cancelar</param>
    /// <returns>True se o job foi encontrado e cancelado, false caso contrário</returns>
    Task<bool> CancelAsync(string jobId);
}

/// <summary>Porta para persistência e recuperação de linhas de log de varredura.</summary>
public interface IScanJobLogStore
{
    /// <summary>Adiciona linha ao log do job.</summary>
    Task AddLogAsync(string jobId, string level, string message, string? suggestion = null);
    /// <summary>Obtém logs filtrados e paginados.</summary>
    Task<List<ScanLogEntry>> GetLogsAsync(string? jobId, DateTime? from, DateTime? to, string? level, string? textFilter, int page = 1, int pageSize = 100);
    /// <summary>Remove todas as linhas de log.</summary>
    Task<int> ClearLogsAsync();
    /// <summary>Remove logs com timestamp anterior a N dias e jobs órfãos.</summary>
    Task<int> CleanupOldLogsAsync(int retentionDays = 30);
}