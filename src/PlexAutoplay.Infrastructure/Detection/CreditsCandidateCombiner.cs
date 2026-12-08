namespace PlexAutoplay.Infrastructure.Detection;

using PlexAutoplay.Domain.Entities;

/// <summary>
/// Combina candidatos de créditos de diferentes fontes (Chromaprint, Black Frame, Capítulos)
/// em segmentos de créditos unificados.
/// Baseado na estratégia do Intro Skipper CreditsCandidateCombiner.
/// </summary>
public static class CreditsCandidateCombiner
{
    /// <summary>
    /// Distância máxima para fundir dois candidatos de créditos (20 segundos).
    /// </summary>
    public const long MergeGapMs = 20_000;

    /// <summary>
    /// Distância mínima para descartar uma parte isolada de créditos (180 segundos).
    /// </summary>
    public const long OrphanPartGapMs = 180_000;

    /// <summary>
    /// Combina candidatos de Chromaprint, Black Frame e Capítulo em segmentos de créditos.
    /// Candidatos que se sobrepõem ou estão ≤20s se fundem.
    /// </summary>
    /// <param name="chromaprintMarker">Marcador de créditos detectado por Chromaprint (shared audio).</param>
    /// <param name="blackFrameSegments">Segmentos de créditos detectados por análise de black frame.</param>
    /// <param name="chapterMarker">Marcador de créditos detectado por capítulo embutido.</param>
    /// <param name>episodeDurationMs</param>
    /// <returns>Lista de segmentos de créditos combinados.</returns>
    public static IReadOnlyList<Marker> Combine(
        Marker? chromaprintMarker,
        IReadOnlyList<BlackFrameSegment> blackFrameSegments,
        Marker? chapterMarker,
        long episodeDurationMs)
    {
        var parts = new List<MarkerPart>();

        // Adicionar Chromaprint como uma parte
        if (chromaprintMarker != null)
        {
            parts.Add(CreateMarkerPart(chromaprintMarker.StartMs, chromaprintMarker.EndMs, null, "chromaprint"));
        }

        // Adicionar Black Frame como partes separadas
        foreach (var segment in blackFrameSegments)
        {
            parts.Add(CreateMarkerPart(segment.StartMs, segment.EndMs, null, "blackframe"));
        }

        // Adicionar Capítulo como uma parte
        if (chapterMarker != null)
        {
            parts.Add(CreateMarkerPart(chapterMarker.StartMs, chapterMarker.EndMs, chapterMarker, "chapter"));
        }

        if (parts.Count == 0)
            return [];

        // Ordenar por início
        parts.Sort((a, b) => a.StartMs.CompareTo(b.StartMs));

        // Extender para o fim se a última parte está dentro do minimum duration
        ExtendToWindowEnd(parts, episodeDurationMs);

        // Fundir partes que se sobrepõem ou estão dentro do merge gap
        var merged = MergeParts(parts);

        // Aplicar regra de orfandade: descartar partes isoladas >180s da próxima parte
        merged = ApplyOrphanRule(merged);

        // Converter para Marker
        return merged.Select((part, index) =>
        {
            var origin = part.ChapterMarker != null ? "detected-chapter" :
                        part.Sources.Contains("chromaprint") ? "detected-chromaprint" :
                        "detected-blackframe";

            var markerSource = part.ChapterMarker?.Source ??
                              (part.Sources.Contains("chromaprint") ? MarkerSource.Chromaprint : MarkerSource.BlackFrame);

            return new Marker
            {
                RatingKey = part.ChapterMarker?.RatingKey ?? chromaprintMarker?.RatingKey ?? "unknown",
                Kind = "credits",
                StartMs = part.StartMs,
                EndMs = part.EndMs,
                Origin = origin,
                Source = markerSource
            };
        }).ToList();
    }

    private static void ExtendToWindowEnd(List<MarkerPart> parts, long episodeDurationMs)
    {
        if (parts.Count == 0)
            return;

        var lastPart = parts[^1];

        // Se a última parte termina dentro de 5s (ou minCreditsDuration) do fim, estender até o fim
        var distanceToEnd = episodeDurationMs - lastPart.EndMs;
        const long extendThresholdMs = 5_000;

        if (distanceToEnd <= extendThresholdMs && distanceToEnd >= 0)
        {
            parts[^1] = lastPart with { EndMs = episodeDurationMs };
        }
    }

    private static List<MarkerPart> MergeParts(IReadOnlyList<MarkerPart> parts)
    {
        if (parts.Count <= 1)
            return parts.ToList();

        var merged = new List<MarkerPart> { parts[0] };

        for (int i = 1; i < parts.Count; i++)
        {
            var current = parts[i];
            var lastMerged = merged[^1];

            // Verificar se há sobreposição ou gap pequeno o suficiente para fundir
            var gap = current.StartMs - lastMerged.EndMs;

            if (gap <= MergeGapMs && gap >= -5000) // -5s para sobreposições
            {
                // Fundir
                var newSources = new HashSet<string>(lastMerged.Sources);
                newSources.UnionWith(current.Sources);
                merged[^1] = lastMerged with { EndMs = Math.Max(lastMerged.EndMs, current.EndMs), Sources = newSources };
            }
            else
            {
                merged.Add(current);
            }
        }

        return merged;
    }

    private static List<MarkerPart> ApplyOrphanRule(IReadOnlyList<MarkerPart> parts)
    {
        if (parts.Count <= 1)
            return parts.ToList();

        var result = new List<MarkerPart>();

        // Iterar de trás para frente (latest first)
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            var part = parts[i];

            // Verificar se a próxima parte está a mais de 180s
            long nextPartDistance = i < parts.Count - 1
                ? parts[i + 1].StartMs - part.EndMs
                : long.MaxValue;

            // Parte isolada de black frame sem chromaprint/chapter → descartar
            if (nextPartDistance > OrphanPartGapMs &&
                !part.Sources.Contains("chromaprint") &&
                !part.Sources.Contains("chapter") &&
                i < parts.Count - 1)
            {
                // Pular esta parte (orfã)
                continue;
            }

            result.Add(part);
        }

        // Reordenar por início
        result.Sort((a, b) => a.StartMs.CompareTo(b.StartMs));
        return result;
    }

    /// <summary>
    /// Verifica se dois ranges estão dentro do merge gap.
    /// </summary>
    public static bool WithinMergeGap(long endA, long startB)
    {
        var gap = startB - endA;
        return gap >= -5000 && gap <= MergeGapMs;
    }

    /// <summary>
    /// Verifica se o start de um novo range respeita o cap de um chapter boundary.
    /// </summary>
    public static bool SameCap(IReadOnlyList<double> boundaries, double startMs, double existingStartMs)
    {
        // Um chapter boundary age como cap intransponível para trás
        foreach (var boundary in boundaries)
        {
            if (boundary > startMs && boundary <= existingStartMs)
                return false;
        }
        return true;
    }

    private sealed record MarkerPart(
        long StartMs,
        long EndMs,
        Marker? ChapterMarker,
        string Source,
        ISet<string> Sources);

    private static MarkerPart CreateMarkerPart(long startMs, long endMs, Marker? chapterMarker, string source)
    {
        return new MarkerPart(startMs, endMs, chapterMarker, source, new HashSet<string> { source });
    }
}
