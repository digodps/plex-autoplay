using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using PlexAutoplay.Application;

namespace PlexAutoplay.Infrastructure.PlexProxy;

/// <summary>
/// Parser puro (sem I/O) das respostas JSON da API do Plex, baseado em
/// desserialização tipada via System.Text.Json com case-insensitive matching.
/// </summary>
public static class PlexResponseParser
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>Extrai o ID numérico da seção de uma chave do Plex.</summary>
    private static string ExtractSectionId(string? rawKey)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
            return rawKey ?? "";

        var trimmed = rawKey.TrimEnd('/');
        var lastSlash = trimmed.LastIndexOf('/');
        return lastSlash >= 0 ? trimmed[(lastSlash + 1)..] : trimmed;
    }

    public static IReadOnlyList<PlexLibraryDto> ParseLibraries(string response)
    {
        var trimmed = response?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return Array.Empty<PlexLibraryDto>();

        // Detectar XML vs JSON
        if (trimmed.StartsWith("<?xml") || trimmed.StartsWith("<MediaContainer"))
            return ParseLibrariesXml(trimmed);

        return ParseLibrariesJson(trimmed);
    }

    private static IReadOnlyList<PlexLibraryDto> ParseLibrariesJson(string json)
    {
        var root = JsonSerializer.Deserialize<PlexRoot>(json, Options);
        // Envelope padrão do Plex aninha LibrarySection em MediaContainer;
        // alguns proxies/mock devolvem Directory na raiz ou em MediaContainer.
        var directory = root?.Directory
            ?? root?.MediaContainer?.LibrarySection
            ?? root?.MediaContainer?.Directory;
        if (directory is null)
            return Array.Empty<PlexLibraryDto>();

        var libraries = new List<PlexLibraryDto>();
        foreach (var item in directory)
        {
            var locations = item.Locations?.Select(loc => loc.Path ?? "").Where(p => !string.IsNullOrEmpty(p)).ToList() ?? [];
            libraries.Add(new PlexLibraryDto(
                ExtractSectionId(item.Key),
                item.Title ?? "",
                item.Type ?? "",
                item.Agent ?? "",
                item.UpdatedAt,
                locations));
        }

        return libraries;
    }

    private static IReadOnlyList<PlexLibraryDto> ParseLibrariesXml(string xml)
    {
        try
        {
            var doc = XDocument.Parse(xml);
            var mediaContainer = doc.Root;
            if (mediaContainer == null)
                return Array.Empty<PlexLibraryDto>();

            var libraries = new List<PlexLibraryDto>();
            foreach (var dir in mediaContainer.Elements("Directory"))
            {
                var key = dir.Attribute("key")?.Value ?? "";
                var title = dir.Attribute("title")?.Value ?? "";
                var type = dir.Attribute("type")?.Value ?? "";
                var agent = dir.Attribute("agent")?.Value ?? "";

                var updatedAtAttr = dir.Attribute("updatedAt");
                long? updatedAt = null;
                if (updatedAtAttr != null && long.TryParse(updatedAtAttr.Value, out var ts))
                {
                    updatedAt = ts;
                }

                // Extrair locations (XML: <Location path="/Media/Animes" />)
                var locations = dir.Elements("Location")
                    .Select(el => el.Attribute("path")?.Value ?? "")
                    .Where(p => !string.IsNullOrEmpty(p))
                    .ToList();

                libraries.Add(new PlexLibraryDto(
                    ExtractSectionId(key),
                    title,
                    type,
                    agent,
                    updatedAt,
                    locations));
            }

            return libraries;
        }
        catch
        {
            return Array.Empty<PlexLibraryDto>();
        }
    }

    public static IReadOnlyList<PlexEpisodeDto> ParseEpisodes(string response)
    {
        var trimmed = response?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return Array.Empty<PlexEpisodeDto>();

        if (trimmed.StartsWith("<?xml") || trimmed.StartsWith("<MediaContainer"))
            return ParseEpisodesXml(trimmed);

        return ParseEpisodesJson(trimmed);
    }

    public static IReadOnlyList<PlexEpisodeDto> ParseSeriesEpisodes(string response)
    {
        var trimmed = response?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return Array.Empty<PlexEpisodeDto>();

        if (trimmed.StartsWith("<?xml") || trimmed.StartsWith("<MediaContainer"))
            return ParseEpisodesXml(trimmed);

        return ParseEpisodesJson(trimmed);
    }

    private static IReadOnlyList<PlexEpisodeDto> ParseEpisodesJson(string json)
    {
        var root = JsonSerializer.Deserialize<PlexRoot>(json, Options);
        var container = root?.MediaContainer;
        if (container is null)
            return Array.Empty<PlexEpisodeDto>();

        var episodes = new List<PlexEpisodeDto>();
        if (container.Metadata is not null)
        {
            foreach (var item in container.Metadata)
            {
                // Filtro defensivo: apenas episódios (Plex JSON usa "episode"; XML usa "4")
                if (item.Type is not null && item.Type != "4" && item.Type != "episode")
                    continue;

                // O caminho do arquivo está em Media[0].Part[0].File
                string filePath = "";
                if (item.Media is not null && item.Media.Count > 0 && item.Media[0].Part is not null && item.Media[0].Part.Count > 0)
                {
                    filePath = item.Media[0].Part[0].File ?? "";
                }

                episodes.Add(new PlexEpisodeDto(
                    item.RatingKey ?? "",
                    item.Title ?? "",
                    item.ParentIndex,
                    item.Index,
                    filePath,
                    item.Thumb ?? "",
                    item.ParentRatingKey ?? ""));
            }
        }

        return episodes;
    }

    private static IReadOnlyList<PlexEpisodeDto> ParseEpisodesXml(string xml)
    {
        try
        {
            var doc = XDocument.Parse(xml);
            var mediaContainer = doc.Root;
            if (mediaContainer == null)
                return Array.Empty<PlexEpisodeDto>();

            var episodes = new List<PlexEpisodeDto>();
            foreach (var video in mediaContainer.Elements("Video"))
            {
                // Filtro: apenas episódios (XML Plex usa type="4" ou type="episode")
                var typeAttr = video.Attribute("type")?.Value ?? "";
                if (typeAttr == "movie")
                    continue;

                var ratingKey = video.Attribute("ratingKey")?.Value ?? "";
                var title = video.Attribute("title")?.Value ?? "";
                var thumb = video.Attribute("thumb")?.Value ?? "";
                var parentRatingKey = video.Attribute("parentRatingKey")?.Value ?? "";

                // Índices: index=episódio, parentIndex=temporada
                int index = 0, parentIndex = 0;
                var indexAttr = video.Attribute("index");
                var parentIndexAttr = video.Attribute("parentIndex");
                if (indexAttr != null && int.TryParse(indexAttr.Value, out var ep)) index = ep;
                if (parentIndexAttr != null && int.TryParse(parentIndexAttr.Value, out var sp)) parentIndex = sp;

                // Extrair caminho do arquivo: /library/parts/{id}/{timestamp}/file.ext
                var filePath = "";
                var partElement = video.Elements("Media").FirstOrDefault()?
                    .Elements("Part")
                    .FirstOrDefault();
                if (partElement != null)
                {
                    filePath = partElement.Attribute("file")?.Value ?? "";
                }

                episodes.Add(new PlexEpisodeDto(
                    ratingKey,
                    title,
                    parentIndex,
                    index,
                    filePath,
                    thumb,
                    parentRatingKey));
            }

            return episodes;
        }
        catch
        {
            return Array.Empty<PlexEpisodeDto>();
        }
    }

    public static (IReadOnlyList<PlexSeriesDto> Items, int TotalSize) ParseSeries(string json)
    {
        var root = JsonSerializer.Deserialize<PlexRoot>(json, Options);
        var container = root?.MediaContainer;
        if (container is null)
            return (Array.Empty<PlexSeriesDto>(), 0);

        var series = new List<PlexSeriesDto>();
        if (container.Metadata is not null)
        {
            foreach (var item in container.Metadata)
            {
                // Filtro defensivo: apenas séries (por segurança contra versões que ignoram type=show)
                if (item.Type is not null && item.Type != "show")
                    continue;

                var genre = item.Genre is { Count: > 0 } ? item.Genre[0].Tag ?? "" : "";

                series.Add(new PlexSeriesDto(
                    item.RatingKey ?? "",
                    item.Title ?? "",
                    item.Summary ?? "",
                    item.Thumb ?? "",
                    genre));
            }
        }

        return (series, container.TotalSize);
    }

    public static (IReadOnlyList<PlexMovieDto> Items, int TotalSize) ParseMovies(string json)
    {
        var root = JsonSerializer.Deserialize<PlexRoot>(json, Options);
        var container = root?.MediaContainer;
        if (container is null)
            return (Array.Empty<PlexMovieDto>(), 0);

        var movies = new List<PlexMovieDto>();
        if (container.Metadata is not null)
        {
            foreach (var item in container.Metadata)
            {
                // Filtro: apenas filmes
                if (item.Type is not null && item.Type != "movie")
                    continue;

                var genre = item.Genre is { Count: > 0 } ? item.Genre[0].Tag ?? "" : "";

                movies.Add(new PlexMovieDto(
                    item.RatingKey ?? "",
                    item.Title ?? "",
                    item.Duration,
                    item.Thumb ?? "",
                    item.Summary ?? "",
                    genre));
            }
        }

        return (movies, container.TotalSize);
    }

    public static PlexIdentityResult ParseIdentity(string xml)
    {
        try
        {
            var doc = XDocument.Parse(xml);
            var mediaContainer = doc.Root;
            if (mediaContainer == null)
                return PlexIdentityResult.FailedResult("Resposta XML inválida: raiz não encontrada");

            var machineIdentifier = mediaContainer.Attribute("machineIdentifier")?.Value ?? "";
            var friendlyName = mediaContainer.Attribute("friendlyName")?.Value ?? "";
            var version = mediaContainer.Attribute("version")?.Value ?? "";

            if (string.IsNullOrEmpty(machineIdentifier))
                return PlexIdentityResult.FailedResult("Identificação do servidor Plex não encontrada na resposta");

            return new PlexIdentityResult(machineIdentifier, friendlyName, version);
        }
        catch (Exception ex)
        {
            return PlexIdentityResult.FailedResult("Erro ao parsear resposta XML do Plex: " + ex.Message);
        }
    }

    // DTOs internos para deserialização JSON do Plex
    private sealed class PlexRoot
    {
        public List<PlexDirectoryItem>? Directory { get; set; }
        public PlexMediaContainer? MediaContainer { get; set; }
    }

    private sealed class PlexMediaContainer
    {
        [System.Text.Json.Serialization.JsonPropertyName("LibrarySection")]
        public List<PlexDirectoryItem>? LibrarySection { get; set; }
        public List<PlexDirectoryItem>? Directory { get; set; }
        public List<PlexMetadataItem>? Metadata { get; set; }
        public int TotalSize { get; set; }
    }

    private sealed class PlexDirectoryItem
    {
        public string? Key { get; set; }
        public string? Title { get; set; }
        public string? Type { get; set; }
        public string? Agent { get; set; }
        public long? UpdatedAt { get; set; }
        [System.Text.Json.Serialization.JsonPropertyName("Location")]
        public List<PlexLibraryLocationItem>? Locations { get; set; }
    }

    private sealed class PlexMetadataItem
    {
        public string? RatingKey { get; set; }
        public string? Title { get; set; }
        public string? Summary { get; set; }
        public string? Thumb { get; set; }
        public string? Type { get; set; }
        public int ParentIndex { get; set; }
        public int Index { get; set; }
        public string? ParentRatingKey { get; set; }
        public int Duration { get; set; }
        public List<PlexMediaItem>? Media { get; set; }
        public List<PlexGenreItem>? Genre { get; set; }
    }

    private sealed class PlexGenreItem
    {
        public string? Tag { get; set; }
    }

    private sealed class PlexLibraryLocationItem
    {
        public int? Id { get; set; }
        public string? Path { get; set; }
    }

    private sealed class PlexMediaItem
    {
        public List<PlexPartItem>? Part { get; set; }
    }

    private sealed class PlexPartItem
    {
        public string? File { get; set; }
    }
}