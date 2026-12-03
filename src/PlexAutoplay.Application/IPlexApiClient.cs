namespace PlexAutoplay.Application;

using System.Collections.Generic;
using System.Threading.Tasks;

public interface IPlexApiClient
{
    Task<PlexLibrariesResult> GetLibrariesAsync();
    Task<PlexEpisodesResult> GetEpisodesAsync(string sectionKey);
    Task<PlexSeriesPage> GetSeriesAsync(string sectionKey, int containerStart, int containerSize, string? titleQuery = null);
    Task<PlexEpisodesResult> GetSeriesEpisodesAsync(string seriesKey);
    Task<PlexMoviesPage> GetMoviesAsync(string sectionKey, int containerStart, int containerSize);
    Task<PlexIdentityResult> GetIdentityAsync(string plexUrl, string plexToken);
}

/// <summary>
/// Resultado da consulta de bibliotecas do Plex, incluindo indicação de falha
/// e mensagem de erro para que o cliente possa sugerir uma ação ao usuário.
/// </summary>
public record PlexLibrariesResult(
    IReadOnlyList<PlexLibraryDto> Libraries,
    bool Failed = false,
    string? ErrorMessage = null)
{
    public static PlexLibrariesResult Empty => new(Array.Empty<PlexLibraryDto>());
    public static PlexLibrariesResult FailedResult(string errorMessage) => new(Array.Empty<PlexLibraryDto>(), true, errorMessage);
}

/// <summary>
/// Resultado da consulta de episódios do Plex, incluindo indicação de falha
/// e mensagem de erro para que o cliente possa sugerir uma ação ao usuário.
/// </summary>
public record PlexEpisodesResult(
    IReadOnlyList<PlexEpisodeDto> Episodes,
    bool Failed = false,
    string? ErrorMessage = null)
{
    public static PlexEpisodesResult Empty => new(Array.Empty<PlexEpisodeDto>());
    public static PlexEpisodesResult FailedResult(string errorMessage) => new(Array.Empty<PlexEpisodeDto>(), true, errorMessage);
}

/// <summary>
/// Resultado da consulta de identidade do Plex (validação de token/URL).
/// </summary>
public record PlexIdentityResult(
    string MachineIdentifier,
    string FriendlyName,
    string Version,
    bool Failed = false,
    string? ErrorMessage = null)
{
    public static PlexIdentityResult FailedResult(string errorMessage) => new("", "", "", true, errorMessage);
}

public record PlexLibraryDto(string Key, string Title, string Type, string Agent, long? UpdatedAt = null, IReadOnlyList<string>? Locations = null);
public record PlexEpisodeDto(string RatingKey, string Title, int ParentIndex, int Index, string FilePath, string Thumb = "", string ParentRatingKey = "");

/// <summary>
/// Página do catálogo de séries com o total sincronizado do Plex para paginação.
/// </summary>
public record PlexSeriesPage(
    IReadOnlyList<PlexSeriesDto> Items,
    int TotalSize,
    bool Failed = false,
    string? ErrorMessage = null)
{
    public static readonly PlexSeriesPage Empty = new([], 0);
    public static PlexSeriesPage FailedResult(string errorMessage) => new([], 0, true, errorMessage);
}

/// <summary>
/// Série do catálogo (thumbnail cru; o endpoint reescreve para o proxy de imagens).
/// </summary>
public record PlexSeriesDto(string RatingKey, string Title, string Summary, string Thumb, string Genre);

/// <summary>
/// Filme do catálogo Plex.
/// </summary>
public record PlexMovieDto(string RatingKey, string Title, int DurationSeconds, string Thumb = "", string Summary = "", string Genre = "");

/// <summary>
/// Página do catálogo de filmes.
/// </summary>
public record PlexMoviesPage(
    IReadOnlyList<PlexMovieDto> Items,
    int TotalSize,
    int ContainerStart,
    int ContainerSize);
