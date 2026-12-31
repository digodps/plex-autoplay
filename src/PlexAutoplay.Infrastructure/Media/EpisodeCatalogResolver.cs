using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;

namespace PlexAutoplay.Infrastructure.Media;

/// <summary>
/// Resolve episódios no catálogo do Plex a partir do caminho local do arquivo,
/// com espera limitada até o catálogo reconhecer arquivos novos (o scanner
/// incremental do Plex leva alguns segundos após a criação do arquivo).
/// </summary>
/// <remarks>
/// A comparação não usa igualdade literal entre caminhos: o Plex reporta caminhos
/// de dentro do container do PMS, que podem ter um ponto de montagem diferente das
/// MediaRoots configuradas no app. Em vez disso, cada caminho_reportado_plex é
/// re-enraizado nas MediaRoots (via <see cref="IPathResolver"/>, a mesma regra usada
/// pelo FileSystemAwareSyncUseCase) e o resultado é comparado com o caminho local.
/// Assim a correspondência é feita pelo arquivo real no disco, sem ambiguidade —
/// diferente do matching por número de temporada/episódio, que colide quando duas
/// séries da mesma biblioteca possuem o mesmo S/E (ex: duas séries com "S01E01").
/// </remarks>
public sealed class EpisodeCatalogResolver
{
    private readonly IPlexApiClient _plexClient;
    private readonly IPathResolver _pathResolver;
    private readonly ILogger<EpisodeCatalogResolver> _logger;

    /// <summary>Intervalo entre consultas ao catálogo enquanto aguarda.</summary>
    public static readonly TimeSpan DefaultPollInterval = TimeSpan.FromSeconds(2);

    /// <summary>Espera padrão até o catálogo reconhecer o arquivo.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    /// <summary>Episódio resolvido a partir do catálogo do Plex.</summary>
    public sealed record CatalogEpisode(
        string RatingKey,
        string SeriesRatingKey,
        int SeasonNumber,
        int EpisodeNumber,
        string Title,
        string FilePath);

    public EpisodeCatalogResolver(
        IPlexApiClient plexClient,
        IPathResolver pathResolver,
        ILogger<EpisodeCatalogResolver> logger)
    {
        _plexClient = plexClient;
        _pathResolver = pathResolver;
        _logger = logger;
    }

    /// <summary>
    /// Consulta o catálogo da biblioteca até um episódio cujo caminho (re-enraizado nas
    /// MediaRoots) corresponda ao arquivo local informado, ou até o timeout total.
    /// Retorna <c>null</c> se o episódio não aparecer no período (catálogo desatualizado,
    /// Plex fora do ar etc.).
    /// </summary>
    /// <param name="filePath">Caminho local do arquivo (visão do container do app).</param>
    /// <param name="mediaRoots">MediaRoots configuradas, usadas para re-enraizar os caminhos do Plex.</param>
    /// <param name="libraryKey">RatingKey da seção (biblioteca) onde o arquivo está.</param>
    /// <param name="timeout">Tempo total máximo de espera. Padrão: <see cref="DefaultTimeout"/>.</param>
    /// <param name="pollInterval">Intervalo entre consultas. Padrão: <see cref="DefaultPollInterval"/>.</param>
    /// <param name="ct">Token de cancelamento do host.</param>
    public async Task<CatalogEpisode?> WaitForEpisodeAsync(
        string filePath,
        IReadOnlyList<string> mediaRoots,
        string libraryKey,
        TimeSpan? timeout = null,
        TimeSpan? pollInterval = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(filePath))
            return null;

        var effectiveTimeout = timeout ?? DefaultTimeout;
        if (effectiveTimeout < TimeSpan.Zero)
            effectiveTimeout = TimeSpan.Zero;

        var effectiveInterval = pollInterval ?? DefaultPollInterval;
        if (effectiveInterval < TimeSpan.Zero)
            effectiveInterval = TimeSpan.Zero;

        var deadline = DateTime.UtcNow + effectiveTimeout;

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            var episode = await TryResolveOnceAsync(filePath, mediaRoots, libraryKey);
            if (episode != null)
            {
                _logger.LogInformation(
                    "[CATALOG] Episódio resolvido no catálogo: {RatingKey} (S{Season:D2}E{Episode:D2})",
                    episode.RatingKey, episode.SeasonNumber, episode.EpisodeNumber);
                return episode;
            }

            var remaining = deadline - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
                return null;

            // O sleep é limitado pelo tempo restante para que o timeout seja
            // honrado mesmo com intervalos longos entre consultas.
            var sleep = effectiveInterval < remaining ? effectiveInterval : remaining;
            await Task.Delay(sleep, ct);
        }
    }

    /// <summary>
    /// Uma única consulta ao catálogo (sem espera): retorna o episódio do caminho
    /// informado se já estiver indexado, ou <c>null</c>.
    /// </summary>
    public async Task<CatalogEpisode?> TryResolveAsync(
        string filePath,
        IReadOnlyList<string> mediaRoots,
        string libraryKey,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return await TryResolveOnceAsync(filePath, mediaRoots, libraryKey);
    }

    private async Task<CatalogEpisode?> TryResolveOnceAsync(
        string filePath,
        IReadOnlyList<string> mediaRoots,
        string libraryKey)
    {
        try
        {
            var result = await _plexClient.GetEpisodesAsync(libraryKey);
            if (result.Failed)
            {
                _logger.LogWarning("[CATALOG] Falha ao consultar catálogo da biblioteca {Library}: {Error}",
                    libraryKey, result.ErrorMessage);
                return null;
            }

            // Compara pelo caminho real no disco: re-enraiza o caminho reportado pelo Plex
            // nas MediaRoots (mesma regra do FileSystemAwareSyncUseCase) e verifica se chega
            // ao arquivo local. Evita a ambiguidade do matching por número S/E.
            var target = NormalizePath(filePath);
            var match = result.Episodes.FirstOrDefault(e =>
                NormalizePath(_pathResolver.Resolve(mediaRoots, e.FilePath)) == target);

            if (match == null)
                return null;

            return new CatalogEpisode(
                match.RatingKey,
                match.ParentRatingKey,
                match.ParentIndex,
                match.Index,
                match.Title,
                match.FilePath);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[CATALOG] Erro ao consultar catálogo do Plex (library {Library})", libraryKey);
            return null;
        }
    }

    private static string NormalizePath(string? path) =>
        string.IsNullOrWhiteSpace(path)
            ? string.Empty
            : path.Trim().Replace('\\', '/').TrimEnd('/');
}