namespace PlexAutoplay.Infrastructure.Detection;

using System.Diagnostics;
using System.Numerics;
using System.Text;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// Extrai fingerprints Chromaprint usando o CLI fpcalc (chromaprint-tools)
/// e compara fingerprints entre episódios usando índice invertido + shift alignment.
/// Baseado na estratégia do Intro Skipper.
/// </summary>
public sealed class FfmpegChromaprintDetector : IChromaprintDetector
{
    private static readonly ActivitySource ActivitySource = OpenTelemetryService.Tracer;
    private readonly ChromaprintConfig _config;

    // Constantes do algoritmo Chromaprint
    private const double SampleDuration = 0.041666667; // 1/24 segundos por ponto de fingerprint

    // Limiar mínimo de confiança para uma região ser válida
    private const double MinConfidence = 0.3;

    public bool IsAvailable { get; }

    public FfmpegChromaprintDetector(ChromaprintConfig? config = null)
    {
        _config = config ?? new ChromaprintConfig();
        IsAvailable = CheckFpcalcAvailability();
    }

    private static bool CheckFpcalcAvailability()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "fpcalc",
                Arguments = "-version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null) return false;

            process.WaitForExit(5000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<uint[]> FingerprintAsync(string filePath, CancellationToken ct = default)
    {
        using var activity = ActivitySource.StartActivity("Chromaprint.Fingerprint", ActivityKind.Client);
        activity?.SetTag("file.path", filePath);

        if (!IsAvailable)
            throw new InvalidOperationException("fpcalc (chromaprint-tools) não está disponível no ambiente.");

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Arquivo não encontrado: {filePath}");

        // Executar fpcalc para extrair fingerprint
        // Formato de saída: FINGERPRINT=<hex_string>
        var output = await RunFpcalcAsync(filePath, ct);
        if (string.IsNullOrEmpty(output))
            return [];

        // Converter hex string para uint[]
        return ParseFingerprint(output);
    }

    public IReadOnlyList<SharedRegion> CompareFingerprints(
        Guid episodeA, uint[] fingerprintA,
        Guid episodeB, uint[] fingerprintB)
    {
        using var activity = ActivitySource.StartActivity("Chromaprint.Compare", ActivityKind.Client);

        if (fingerprintA.Length == 0 || fingerprintB.Length == 0)
            return [];

        // Criar índices invertidos para ambos os fingerprints
        var indexA = CreateInvertedIndex(fingerprintA);
        var indexB = CreateInvertedIndex(fingerprintB);

        // Descobrir todos os shifts possíveis
        var shifts = new HashSet<int>();
        foreach (var kvp in indexA)
        {
            var originalPoint = kvp.Key;
            foreach (var positionA in kvp.Value)
            {
                for (var i = -_config.InvertedIndexShift; i <= _config.InvertedIndexShift; i++)
                {
                    var key = (uint)(originalPoint + i);
                    if (indexB.TryGetValue(key, out var positionsB))
                    {
                        foreach (var positionB in positionsB)
                        {
                            shifts.Add(positionB - positionA);
                        }
                    }
                }
            }
        }

        if (shifts.Count == 0)
            return [];

        // Para cada shift, encontrar runs contíguos
        var regions = new List<SharedRegion>();

        foreach (var shift in shifts)
        {
            var (startA, endA, startB, endB) = FindContiguousRun(fingerprintA, fingerprintB, shift);

            if (endA > startA && endB > startB)
            {
                var durationMs = (long)((endA - startA) * SampleDuration * 1000);
                var confidence = CalculateConfidence(fingerprintA, fingerprintB, shift);

                // Aplicar limites de duração
                if (durationMs < _config.MinIntroDurationMs && durationMs < _config.MinCreditsDurationMs)
                    continue;

                // Adicionar regiões para ambos os episódios
                regions.Add(new SharedRegion(episodeA, (long)(startA * SampleDuration * 1000),
                    (long)(endA * SampleDuration * 1000), durationMs, confidence));
                regions.Add(new SharedRegion(episodeB, (long)(startB * SampleDuration * 1000),
                    (long)(endB * SampleDuration * 1000), durationMs, confidence));
            }
        }

        // Unir regiões sobrepostas (bridge/join)
        return MergeOverlappingRegions(regions.DistinctBy(r => (r.EpisodeId, r.StartMs, r.EndMs)).ToList());
    }

    private static Dictionary<uint, List<int>> CreateInvertedIndex(uint[] fingerprint)
    {
        var index = new Dictionary<uint, List<int>>();
        for (int i = 0; i < fingerprint.Length; i++)
        {
            if (!index.TryGetValue(fingerprint[i], out var list))
            {
                list = [];
                index[fingerprint[i]] = list;
            }
            list.Add(i);
        }
        return index;
    }

    private (int startA, int endA, int startB, int endB) FindContiguousRun(
        uint[] fingerprintA, uint[] fingerprintB, int shift)
    {
        var leftOffset = shift < 0 ? -shift : 0;
        var rightOffset = shift > 0 ? shift : 0;
        var upperLimit = Math.Min(fingerprintA.Length - leftOffset, fingerprintB.Length - rightOffset);

        if (upperLimit <= 0)
            return (0, 0, 0, 0);

        // Encontrar o run contíguo mais longo
        var bestStartA = 0;
        var bestEndA = 0;
        var currentStartA = 0;
        var currentEndA = 0;

        for (int i = 0; i < upperLimit; i++)
        {
            var posA = i + leftOffset;
            var xor = fingerprintA[posA] ^ fingerprintB[i + rightOffset];
            var diffBits = BitOperations.PopCount(xor);

            if (diffBits <= _config.MaxFingerprintPointDifferences)
            {
                // Ponto similar
                if (currentStartA == 0)
                    currentStartA = posA;
                currentEndA = posA;
            }
            else
            {
                // Verificar se pode bridge/join com runs anteriores
                var runDuration = currentEndA - currentStartA + 1;
                if (runDuration > bestEndA - bestStartA + 1)
                {
                    bestStartA = currentStartA;
                    bestEndA = currentEndA;
                }
                currentStartA = 0;
                currentEndA = 0;
            }
        }

        // Verificar o último run
        var finalRunDuration = currentEndA - currentStartA + 1;
        if (finalRunDuration > bestEndA - bestStartA + 1)
        {
            bestStartA = currentStartA;
            bestEndA = currentEndA;
        }

        // Calcular positions correspondentes em B
        var startB = bestStartA - leftOffset;
        var endB = bestEndA - leftOffset;

        return (bestStartA, bestEndA, Math.Max(0, startB), Math.Max(0, endB));
    }

    private static double CalculateConfidence(uint[] fingerprintA, uint[] fingerprintB, int shift)
    {
        var leftOffset = shift < 0 ? -shift : 0;
        var rightOffset = shift > 0 ? shift : 0;
        var minLen = Math.Min(fingerprintA.Length - leftOffset, fingerprintB.Length - rightOffset);

        if (minLen <= 0) return 0;

        int matches = 0;
        for (int i = 0; i < minLen; i++)
        {
            var xor = fingerprintA[i + leftOffset] ^ fingerprintB[i + rightOffset];
            if (BitOperations.PopCount(xor) <= 4)
                matches++;
        }

        return (double)matches / minLen;
    }

    private IReadOnlyList<SharedRegion> MergeOverlappingRegions(IReadOnlyList<SharedRegion> regions)
    {
        if (regions.Count == 0)
            return regions;

        // Agrupar por EpisodeId e ordenar por StartMs
        var merged = new List<SharedRegion>();

        foreach (var group in regions.GroupBy(r => r.EpisodeId))
        {
            var sorted = group.OrderBy(r => r.StartMs).ToList();
            var current = sorted[0];

            for (int i = 1; i < sorted.Count; i++)
            {
                var next = sorted[i];

                // Verificar se há sobreposição ou gap pequeno o suficiente para unir
                var gap = next.StartMs - current.EndMs;
                var maxGap = (long)(_config.MaxTimeSkipSeconds * 1000);
                var bridgeMinRun = (long)(_config.BridgeMinRunMs);

                if (gap <= maxGap)
                {
                    // Unir regiões
                    current = current with { EndMs = Math.Max(current.EndMs, next.EndMs) };
                }
                else if (gap > 0 && current.DurationMs >= bridgeMinRun && next.DurationMs >= bridgeMinRun)
                {
                    // Bridge: verificar se o gap é pequeno o suficiente
                    var shorterRun = Math.Min(current.DurationMs, next.DurationMs);
                    if (gap <= shorterRun * _config.BridgeMaxGapShare)
                    {
                        // Unir com bridge
                        current = current with { EndMs = Math.Max(current.EndMs, next.EndMs) };
                    }
                    else
                    {
                        // Salvar atual e começar nova
                        merged.Add(current);
                        current = next;
                    }
                }
                else
                {
                    merged.Add(current);
                    current = next;
                }
            }

            merged.Add(current);
        }

        // Filtrar por duração máxima
        return merged.Where(r =>
            r.DurationMs >= _config.MinIntroDurationMs ||
            r.DurationMs >= _config.MinCreditsDurationMs).ToList();
    }

    private static async Task<string> RunFpcalcAsync(string filePath, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "fpcalc",
            Arguments = $"-json -raw -length 0 \"{filePath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(psi);
            if (process == null) return string.Empty;

            var output = await process.StandardOutput.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            return output.Trim();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static uint[] ParseFingerprint(string output)
    {
        // Formato JSON do fpcalc: {"fingerprint": "hex_string", ...}
        // Ou formato raw: FINGERPRINT=hex_string

        var hexString = string.Empty;

        // Tentar parse JSON primeiro
        var jsonStart = output.IndexOf("{\"");
        if (jsonStart >= 0)
        {
            var jsonEnd = output.IndexOf("}", jsonStart);
            if (jsonEnd >= 0)
            {
                var json = output.Substring(jsonStart, jsonEnd - jsonStart + 1);
                var fpIndex = json.IndexOf("\"fingerprint\"");
                if (fpIndex >= 0)
                {
                    var colonIndex = json.IndexOf(':', fpIndex);
                    var quoteStart = json.IndexOf('"', colonIndex);
                    var quoteEnd = json.IndexOf('"', quoteStart + 1);
                    if (quoteStart >= 0 && quoteEnd > quoteStart)
                        hexString = json.Substring(quoteStart + 1, quoteEnd - quoteStart - 1);
                }
            }
        }

        // Fallback: formato raw
        if (string.IsNullOrEmpty(hexString))
        {
            var fpIndex = output.IndexOf("FINGERPRINT=");
            if (fpIndex >= 0)
                hexString = output[(fpIndex + 12)..].Trim();
        }

        if (string.IsNullOrEmpty(hexString))
            return [];

        // Converter hex para uint[]
        var bytes = new byte[(hexString.Length + 1) / 2];
        for (int i = 0; i < hexString.Length; i += 2)
        {
            if (i + 1 < hexString.Length)
                bytes[i / 2] = Convert.ToByte(hexString.Substring(i, 2), 16);
        }

        // Converter bytes para uint[] (4 bytes por uint)
        var result = new uint[bytes.Length / 4];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = (uint)((bytes[i * 4] << 0) | (bytes[i * 4 + 1] << 8) |
                               (bytes[i * 4 + 2] << 16) | (bytes[i * 4 + 3] << 24));
        }

        return result;
    }
}
