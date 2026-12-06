namespace PlexAutoplay.Domain.Ports;

using PlexAutoplay.Domain.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IMarkerRepository
{
    Task<IEnumerable<Marker>> GetAllAsync();
    Task<IEnumerable<Marker>> GetByRatingKeyAsync(string ratingKey);
    Task AddAsync(Marker marker);
    Task UpdateAsync(Marker marker);
    Task DeleteAsync(string ratingKey, string kind);
    Task DeleteByEpisodeRatingKeyAsync(string episodeRatingKey);
    Task<bool> ExistsAsync(string ratingKey, string kind);
    Task<int> GetCountAsync();
    /// <summary>
    /// Busca todos os RatingKeys que possuem marcadores de intro E créditos (ambos necessários para considerar detecção completa).
    /// </summary>
    Task<ISet<string>> GetRatingKeysWithMarkersAsync();

    /// <summary>
    /// Busca todos os pares (RatingKey, Kind) de marcadores de intro/credits.
    /// Usado para bulk load antes da sincronização de episódios.
    /// </summary>
    Task<HashSet<(string RatingKey, string Kind)>> GetAllExistingMarkerPairsAsync();

    /// <summary>
    /// Inserts a marker with optional retry logic for concurrent writes.
    /// Default implementation calls AddAsync; override for retry behavior.
    /// </summary>
    public Task AddAsyncWithRetry(Marker marker) => AddAsync(marker);

    /// <summary>
    /// Busca todos os pares (RatingKey, Kind) de marcadores para as keys informadas.
    /// Usa bulk query com chunks para eficiência (evita N queries individuais).
    /// </summary>
    Task<HashSet<(string RatingKey, string Kind)>> GetAllByRatingKeysAsync(IEnumerable<string> ratingKeys);
}
