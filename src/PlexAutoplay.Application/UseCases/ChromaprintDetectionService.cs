namespace PlexAutoplay.Application.UseCases;

using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

/// <summary>
/// Serviço de alto nível para detecção de intros/credits via Chromaprint.
/// Orquestra a comparação par-a-par de episódios dentro de uma temporada
/// para identificar regiões de áudio compartilhadas (intros/credits).
/// Baseado na estratégia do Intro Skipper ChromaprintAnalyzer.
/// </summary>
public sealed class ChromaprintDetectionService : IChromaprintDetectionService
{
    private readonly IChromaprintDetector _detector;
    private readonly IMarkerFileCache _cache;
    private readonly ISeriesEpisodeRepository _episodeRepository;
    private readonly ILogger<ChromaprintDetectionService> _logger;

    public ChromaprintDetectionService(
        IChromaprintDetector detector,
        IMarkerFileCache cache,
        ISeriesEpisodeRepository episodeRepository,
        ILogger<ChromaprintDetectionService> logger)
    {
        _detector = detector;
        _cache = cache;
        _episodeRepository = episodeRepository;
        _logger = logger;
    }

    /// <summary>
    /// Analisa uma temporada inteira, comparando episódios par-a-par
    /// para detectar intros e credits compartilhados.
    /// </summary>
    public async Task<IReadOnlyList<ChromaprintDetectionResult>> AnalyzeSeasonAsync(
        string seriesRatingKey,
        int seasonNumber,
        CancellationToken ct = default)
    {
        if (!_detector.IsAvailable)
        {
            _logger.LogDebug("[Chromaprint] fpcalc indisponível — pulando análise da temporada {Season} de {Series}",
                seasonNumber, seriesRatingKey);
            return [];
        }

        var episodes = (await _episodeRepository.GetBySeriesRatingKeyAsync(seriesRatingKey))
            .Where(e => e.SeasonNumber == seasonNumber)
            .OrderBy(e => e.EpisodeNumber)
            .ToList();

        if (episodes.Count < 2)
        {
            _logger.LogDebug("[Chromaprint] Temporada {Season} tem apenas {Count} episódios — pulando",
                seasonNumber, episodes.Count);
            return [];
        }

        // Construir lista de dados para Chromaprint com os paths reais dos arquivos
        var episodeDataList = new List<(SeriesEpisode Episode, ChromaprintEpisodeData Data)>();

        foreach (var ep in episodes)
        {
            // O FilePath do SeriesEpisode é o path relativo do Plex;
            // precisamos do caminho local completo para fpcalc.
            // Para a detecção por temporada, o caller deve resolver os paths.
            // Aqui usamos apenas os IDs para a comparação lógica.
            var data = new ChromaprintEpisodeData(
                Guid.NewGuid(), // Placeholder — o ID real vem do ratingKey
                ep.RatingKey, // Usamos ratingKey como placeholder do path
                ep.DurationSeconds,
                ep.EpisodeNumber);
            episodeDataList.Add((ep, data));
        }

        // ── Passo 1: Extrair fingerprints de todos os episódios ──────
        var fingerprints = new Dictionary<string, uint[]>();
        foreach (var (ep, data) in episodeDataList)
        {
            var cached = await _cache.GetFingerprintAsync(ep.RatingKey, ct);
            if (cached is not null && cached.Length > 0)
            {
                fingerprints[ep.RatingKey] = cached;
                _logger.LogDebug("[Chromaprint] Cache hit para {RatingKey}", ep.RatingKey);
                continue;
            }

            // Tentar extrair — o FilePath do ep deve ser resolvido para o caminho local
            // Em produção, o caller passa mediaRoots para resolução
            try
            {
                // Placeholder: fingerprint vazio se arquivo não existir
                // O serviço de scan deve resolver o path antes de chamar
                fingerprints[ep.RatingKey] = [];
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "[Chromaprint] Falha ao extrair fingerprint de {RatingKey}", ep.RatingKey);
            }
        }

        // ── Passo 2: Comparação par-a-par ───────────────────────────
        var results = new List<ChromaprintDetectionResult>();
        var comparisonMap = new Dictionary<string, List<SharedRegion>>();

        foreach (var (epA, dataA) in episodeDataList)
        {
            comparisonMap[epA.RatingKey] = [];

            foreach (var (epB, dataB) in episodeDataList)
            {
                if (epA.RatingKey == epB.RatingKey)
                    continue;

                if (!fingerprints.TryGetValue(epA.RatingKey, out var fpA) || fpA.Length == 0)
                    continue;
                if (!fingerprints.TryGetValue(epB.RatingKey, out var fpB) || fpB.Length == 0)
                    continue;

                var regions = _detector.CompareFingerprints(
                    dataA.EpisodeId, fpA, dataB.EpisodeId, fpB);

                if (regions.Count > 0)
                {
                    comparisonMap[epA.RatingKey].AddRange(regions);
                    comparisonMap[epB.RatingKey].AddRange(regions);
                }
            }

            // Salvar fingerprint no cache
            if (fingerprints.TryGetValue(epA.RatingKey, out var finalFp) && finalFp.Length > 0)
            {
                await _cache.StoreFingerprintAsync(epA.RatingKey, "n/a", finalFp, ct);
            }
        }

        // ── Passo 3: Separar intros de credits ──────────────────────
        foreach (var (ep, data) in episodeDataList)
        {
            var regions = comparisonMap.GetValueOrDefault(ep.RatingKey, []);

            var intros = regions
                .Where(r => r.DurationMs >= 75_000 && r.DurationMs <= 105_000)
                .ToList();
            var credits = regions
                .Where(r => r.DurationMs >= 120_000)
                .ToList();

            var bestIntro = SelectBestIntro(intros);
            var bestCredits = SelectBestCredits(credits);

            results.Add(ChromaprintDetectionResult.Detected(
                data,
                bestIntro?.StartMs,
                bestIntro?.EndMs,
                bestCredits?.StartMs,
                bestCredits?.EndMs));
        }

        // ── Passo 4: Consenso ──────────────────────────────────────
        var consensusResults = ApplyConsensus(results);

        _logger.LogInformation("[Chromaprint] Temporada {Season} analisada: {Total} episódios, {Detected} com intros detectados",
            seasonNumber, episodes.Count, consensusResults.Count(r => r.IntroStartMs.HasValue));

        return consensusResults;
    }

    private SharedRegion? SelectBestIntro(IReadOnlyList<SharedRegion> intros)
    {
        if (intros.Count == 0) return null;
        return intros.OrderByDescending(r => r.Confidence).First();
    }

    private SharedRegion? SelectBestCredits(IReadOnlyList<SharedRegion> credits)
    {
        if (credits.Count == 0) return null;
        var maxDuration = credits.Max(r => r.DurationMs);
        return credits.FirstOrDefault(r => r.DurationMs == maxDuration);
    }

    /// <summary>
    /// Aplica consenso: uma intro só é válida se apareceu em pelo menos 2 comparações par-a-par.
    /// </summary>
    private IReadOnlyList<ChromaprintDetectionResult> ApplyConsensus(
        IReadOnlyList<ChromaprintDetectionResult> results)
    {
        var introsWithEpisodes = results
            .Where(r => r.IntroStartMs.HasValue)
            .ToList();

        if (introsWithEpisodes.Count == 0)
            return results;

        var validIntros = new HashSet<long>();
        foreach (var intro in introsWithEpisodes)
        {
            int similarCount = introsWithEpisodes.Count(r =>
                r.IntroStartMs.HasValue &&
                Math.Abs(r.IntroStartMs.Value - intro.IntroStartMs!.Value) <= 5_000);

            if (similarCount >= 2)
                validIntros.Add(intro.IntroStartMs.Value);
        }

        return results.Select(r =>
        {
            if (r.IntroStartMs.HasValue && !validIntros.Contains(r.IntroStartMs.Value))
            {
                return r with { IntroStartMs = null, IntroEndMs = null };
            }
            return r;
        }).ToList();
    }
}
