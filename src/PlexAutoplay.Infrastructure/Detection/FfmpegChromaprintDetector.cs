namespace PlexAutoplay.Infrastructure.Detection;

using System.Diagnostics;
using System.Numerics;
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

    private const double SampleDuration = 1.0 / 24.0; // 1/24 segundos por ponto de fingerprint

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

        var output = await RunFpcalcAsync(filePath, ct);
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(ParseFingerprintLine)
            .Distinct()
            .ToArray();
    }

    public IReadOnlyList<SharedRegion> CompareFingerprints(
        Guid episodeA, uint[] fingerprintA,
        Guid episodeB, uint[] fingerprintB)
    {
        using var activity = ActivitySource.StartActivity("Chromaprint.Compare", ActivityKind.Client);

        if (fingerprintA.Length == 0 || fingerprintB.Length == 0)
            return [];

        var indexA = CreateInvertedIndex(fingerprintA);
        var indexB = CreateInvertedIndex(fingerprintB);

        var shifts = new HashSet<int>();
        foreach (var kvp in indexA)
        {
            foreach (var positionA in kvp.Value)
            {
                for (var i = -_config.InvertedIndexShift; i <= _config.InvertedIndexShift; i++)
                {
                    if (indexB.TryGetValue((uint)(kvp.Key + i), out var positionsB))
                    {
                        foreach (var positionB in positionsB)
                            shifts.Add(positionB - positionA);
                    }
                }
            }
        }

        if (shifts.Count == 0)
            return [];

        var regions = new List<SharedRegion>();
        foreach (var shift in shifts)
        {
            var (startA, endA, startB, endB) = FindContiguousRun(fingerprintA, fingerprintB, shift);
            if (endA > startA && endB > startB)
            {
                var durationMs = (long)((endA - startA) * SampleDuration * 1000);
                if (durationMs < _config.MinIntroDurationMs && durationMs < _config.MinCreditsDurationMs)
                    continue;

                var confidence = CalculateConfidence(fingerprintA, fingerprintB, shift, _config.MaxFingerprintPointDifferences);
                regions.Add(new SharedRegion(episodeA, (long)(startA * SampleDuration * 1000),
                    (long)(endA * SampleDuration * 1000), durationMs, confidence));
                regions.Add(new SharedRegion(episodeB, (long)(startB * SampleDuration * 1000),
                    (long)(endB * SampleDuration * 1000), durationMs, confidence));
            }
        }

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
        if (upperLimit <= 0) return (0, 0, 0, 0);

        var bestStartA = 0;
        var bestEndA = 0;
        var currentStartA = 0;
        var currentEndA = 0;

        for (int i = 0; i < upperLimit; i++)
        {
            var posA = i + leftOffset;
            var diffBits = BitOperations.PopCount(fingerprintA[posA] ^ fingerprintB[i + rightOffset]);

            if (diffBits <= _config.MaxFingerprintPointDifferences)
            {
                if (currentStartA == 0) currentStartA = posA;
                currentEndA = posA;
            }
            else
            {
                if (currentEndA - currentStartA + 1 > bestEndA - bestStartA + 1)
                {
                    bestStartA = currentStartA;
                    bestEndA = currentEndA;
                }
                currentStartA = 0;
                currentEndA = 0;
            }
        }

        if (currentEndA - currentStartA + 1 > bestEndA - bestStartA + 1)
        {
            bestStartA = currentStartA;
            bestEndA = currentEndA;
        }

        return (bestStartA, bestEndA, Math.Max(0, bestStartA - leftOffset), Math.Max(0, bestEndA - leftOffset));
    }

    private static double CalculateConfidence(uint[] fingerprintA, uint[] fingerprintB, int shift, int maxDiffs)
    {
        var leftOffset = shift < 0 ? -shift : 0;
        var rightOffset = shift > 0 ? shift : 0;
        var minLen = Math.Min(fingerprintA.Length - leftOffset, fingerprintB.Length - rightOffset);
        if (minLen <= 0) return 0;

        int matches = 0;
        for (int i = 0; i < minLen; i++)
        {
            if (BitOperations.PopCount(fingerprintA[i + leftOffset] ^ fingerprintB[i + rightOffset]) <= maxDiffs)
                matches++;
        }
        return (double)matches / minLen;
    }

    private IReadOnlyList<SharedRegion> MergeOverlappingRegions(IReadOnlyList<SharedRegion> regions)
    {
        if (regions.Count == 0) return regions;

        var merged = new List<SharedRegion>();
        foreach (var group in regions.GroupBy(r => r.EpisodeId))
        {
            var sorted = group.OrderBy(r => r.StartMs).ToList();
            var current = sorted[0];

            for (int i = 1; i < sorted.Count; i++)
            {
                var next = sorted[i];
                var gap = next.StartMs - current.EndMs;
                var maxGap = (long)(_config.MaxTimeSkipSeconds * 1000);
                var bridgeMinRun = (long)(_config.BridgeMinRunMs);

                if (gap <= maxGap)
                {
                    current = current with { EndMs = Math.Max(current.EndMs, next.EndMs) };
                }
                else if (gap > 0 && current.DurationMs >= bridgeMinRun && next.DurationMs >= bridgeMinRun)
                {
                    var shorterRun = Math.Min(current.DurationMs, next.DurationMs);
                    if (gap <= shorterRun * _config.BridgeMaxGapShare)
                        current = current with { EndMs = Math.Max(current.EndMs, next.EndMs) };
                    else
                    {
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

    private static uint[] ParseFingerprintLine(string line)
    {
        // fpcalc -json outputs one JSON object per line:
        //   {"duration":245.123,"fingerprint":"..."}
        var fpIndex = line.IndexOf("\"fingerprint\"");
        if (fpIndex < 0) return [];

        var colonIndex = line.IndexOf(':', fpIndex);
        var quoteStart = line.IndexOf('"', colonIndex + 1);
        if (quoteStart < 0) return [];

        var hexBuilder = new System.Text.StringBuilder();
        for (int i = quoteStart + 1; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"') break;
            if (char.IsAsciiHexDigit(c)) hexBuilder.Append(c);
        }

        var hex = hexBuilder.ToString();
        if (string.IsNullOrEmpty(hex) || hex.Length % 2 != 0) return [];

        var bytes = new byte[hex.Length / 2];
        for (int i = 0; i < bytes.Length; i++)
            bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);

        var result = new uint[bytes.Length / 4];
        for (int i = 0; i < result.Length; i++)
            result[i] = (uint)((bytes[i * 4] << 0) | (bytes[i * 4 + 1] << 8) |
                               (bytes[i * 4 + 2] << 16) | (bytes[i * 4 + 3] << 24));

        return result;
    }
}
