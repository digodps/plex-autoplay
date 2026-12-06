namespace PlexAutoplay.Domain.Ports;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Interface para bulk insert — substitui upserts individuais.
/// Cada método envolve todas as operações em uma única transação SQLite.
/// Usa <see cref="Dapper"/> com IEnumerable para batch parameter expansion.
/// </summary>
public interface IBulkInsertService
{
    /// <summary>
    /// Insere/atualiza em lote todas as bibliotecas em uma única transação.
    /// </summary>
    Task BulkUpsertLibrariesAsync(IEnumerable<Library> libraries);

    /// <summary>
    /// Insere/atualiza em lote todas as séries em uma única transação.
    /// </summary>
    Task BulkUpsertSeriesAsync(IEnumerable<Series> series);

    /// <summary>
    /// Insere/atualiza em lote todos os filmes em uma única transação.
    /// </summary>
    Task BulkUpsertMoviesAsync(IEnumerable<Movie> movies);

    /// <summary>
    /// Insere em lote todos os marcadores em uma única transação.
    /// </summary>
    Task BulkInsertMarkersAsync(IEnumerable<Marker> markers);

    /// <summary>
    /// Remove séries, episódios e marcadores de bibliotecas órfãs em uma única transação.
    /// </summary>
    Task BulkDeleteByLibraryKeysAsync(IEnumerable<string> libraryKeys);

    /// <summary>
    /// Remove marcadores de episódios específicos em uma única transação.
    /// </summary>
    Task BulkDeleteMarkersByEpisodeKeysAsync(IEnumerable<string> episodeKeys);

    /// <summary>
    /// Insere/atualiza em lote episódios de série em uma única transação.
    /// </summary>
    Task BulkUpsertSeriesEpisodesAsync(IEnumerable<SeriesEpisode> episodes);
}
