using PlexAutoplay.Domain.Entities;

namespace PlexAutoplay.Domain.Ports;

/// <summary>Acesso ao progresso de visualização de episódios de série.</summary>
public interface ISeriesEpisodeRepository
{
    Task<SeriesEpisode?> GetByRatingKeyAsync(string ratingKey);
    Task<IEnumerable<SeriesEpisode>> GetBySeriesRatingKeyAsync(string seriesRatingKey);
    Task UpsertAsync(SeriesEpisode episode);

    /// <summary>
    /// Upserts o episódio e insere marcadores em uma única transação atômica.
    /// Isso evita FOREIGN KEY constraint failures causados por WAL snapshot visibility gaps
    /// quando UpsertAsync e AddAsync são chamados em conexões diferentes.
    /// </summary>
    Task<int> UpsertEpisodeWithMarkersAsync(SeriesEpisode episode, IEnumerable<Marker> markers);

    Task UpdateWatchProgressAsync(string ratingKey, bool watched, int watchProgress);
    Task DeleteBySeriesRatingKeyAsync(string seriesRatingKey);
    Task DeleteByRatingKeyAsync(string ratingKey);
    Task<int> GetTotalCountAsync();
}