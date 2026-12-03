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
}
