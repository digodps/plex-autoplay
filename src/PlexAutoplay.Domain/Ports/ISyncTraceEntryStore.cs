using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Domain.Ports;

/// <summary>Porta para entradas de trace de sincronização (timeline da UI).</summary>
public interface ISyncTraceEntryStore
{
    /// <summary>Adiciona uma entrada de trace para um job.</summary>
    Task AddAsync(string jobId, SyncTraceEntry entry);

    /// <summary>Obtém últimas N entradas do job (mais recentes primeiro).</summary>
    Task<List<SyncTraceEntry>> GetRecentAsync(string jobId, int limit = 20);

    /// <summary>Remove entradas antigas (limpeza periódica).</summary>
    Task<int> CleanupOldAsync(int keepLast = 100);
}
