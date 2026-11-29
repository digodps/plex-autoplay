using PlexAutoplay.Domain.Entities;

namespace PlexAutoplay.Domain.Ports;

/// <summary>Acesso ao catálogo de filmes.</summary>
public interface IMovieRepository
{
    Task<Movie?> GetByRatingKeyAsync(string ratingKey);
    Task<(IEnumerable<Movie> Items, int Total)> GetByLibraryAsync(string libraryRatingKey, int offset, int limit, string? query);
    Task UpsertAsync(Movie movie);
    Task DeleteAsync(string ratingKey);
    Task DeleteByLibraryAsync(string libraryRatingKey);
    Task<int> GetTotalCountAsync();
}