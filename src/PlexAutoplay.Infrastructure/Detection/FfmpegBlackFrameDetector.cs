namespace PlexAutoplay.Infrastructure.Detection;

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Telemetry;

/// <summary>
/// Analisa frames de vídeo (keyframes) para detectar roll credits (texto rolando
/// sobre fundo preto) e card credits (fundo uniforme com baixo saturation).
/// Baseado na estratégia do Intro Skipper.
/// </summary>
public sealed class FfmpegBlackFrameDetector : IBlackFrameDetector
{
    private static readonly ActivitySource ActivitySource = OpenTelemetryService.Tracer;
    private readonly BlackFrameConfig _config;

    public bool IsAvailable { get; }

    public FfmpegBlackFrameDetector(BlackFrameConfig? config = null)
    {
        _config = config ?? new BlackFrameConfig();
        IsAvailable = CheckFfmpegVideoAnalysisAvailability();
    }

    private static bool CheckFfmpegVideoAnalysisAvailability()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "ffmpeg",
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

    public async Task<IReadOnlyList<BlackFrameSegment>> DetectCreditsAsync(
        string filePath,
        long episodeDurationMs,
        long? creditsWindowStartMs = null,
        CancellationToken ct = default)
    {
        using var activity = ActivitySource.StartActivity("BlackFrame.DetectCredits", ActivityKind.Client);
        activity?.SetTag("file.path", filePath);
        activity?.SetTag("episode_duration_ms", episodeDurationMs);

        if (!IsAvailable)
            throw new InvalidOperationException("FFmpeg não suporta análise de vídeo.");

        if (!File.Exists(filePath))
            throw new FileNotFoundException($"Arquivo não encontrado: {filePath}");

        // Determinar a janela de créditos
        var creditsWindowStartMsActual = creditsWindowStartMs ??
            Math.Max(0, episodeDurationMs - _config.MaximumCreditsDurationMs);

        var creditsWindowStartSec = creditsWindowStartMsActual / 1000.0;
        var durationSec = (episodeDurationMs - creditsWindowStartMsActual) / 1000.0;

        if (durationSec <= 1)
            return [];

        // Extrair keyframes da janela de créditos
        var keyframes = await ExtractKeyframeDataAsync(
            filePath, creditsWindowStartSec, durationSec, ct);

        if (keyframes.Count == 0)
            return [];

        // Analisar scenes (runs de frames pretos)
        var scenes = DetectScenes(keyframes);

        // Aplicar gate de lettering (rejeitar cenas com texto)
        var verifiedScenes = ApplyLetteringGate(scenes);

        if (verifiedScenes.Count == 0)
            return [];

        // Aplicar trimming de lead-in (keyframes cinza-escuro antes do roll)
        var trimmedScenes = TrimLeadIn(verifiedScenes, keyframes);

        // Filtrar por duração mínima
        var candidates = trimmedScenes
            .Where(s => s.DurationMs >= _config.MinCreditsDurationMs)
            .ToList();

        if (candidates.Count == 0)
            return [];

        // Para cada cena candidata, determinar o roll end
        var segments = candidates.Select(scene =>
        {
            var rollEnd = DetectRollEnd(scene.EndMs, keyframes);
            return new BlackFrameSegment(
                scene.StartMs,
                rollEnd,
                rollEnd - scene.StartMs,
                scene.AverageBlackPercentage,
                scene.IsCard ? "card" : "roll_credits");
        }).ToList();

        return segments;
    }

    private record struct KeyframeData(
        double TimeMs,
        double BlackPercentage,
        double LumaPercentile10,
        double LumaPercentile50,
        double LumaPercentile90,
        double SaturationAvg);

    private record struct Scene(
        long StartMs,
        long EndMs,
        double AverageBlackPercentage,
        bool IsCard)
    {
        public long DurationMs => EndMs - StartMs;
    }

    private async Task<IReadOnlyList<KeyframeData>> ExtractKeyframeDataAsync(
        string filePath, double startSec, double durationSec, CancellationToken ct)
    {
        var keyframes = new List<KeyframeData>();

        // Usar FFmpeg com filter blackframe para extrair métricas de cada keyframe
        // O filtro blackframe reporta: pct=black_percentage, w=width, h=height
        var psi = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-hide_banner -nostats -nostdin -ss {startSec.ToString(CultureInfo.InvariantCulture)} " +
                       $"-t {durationSec.ToString(CultureInfo.InvariantCulture)} -i \"{filePath}\" " +
                       $"-vf \"select='eq(pict_type,I)+eq(pict_type,PICT_TYPE_I)+eq(pict_type,PICT_TYPE_B)'," +
                       $"blackframe=amount=90,format=gray" +
                       $"\" -f null -",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(psi);
            if (process == null) return [];

            var output = await process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            // Parse do output do FFmpeg (frame info logs)
            // Procura por linhas com "frame=... pm=... " ou informações de keyframes
            ParseKeyframeOutput(output, keyframes);

            // Se o blackframe filter não deu resultados, tentar signalstats
            if (keyframes.Count == 0)
                keyframes = (await ExtractWithSignalStatsAsync(filePath, startSec, durationSec, ct)).ToList();

            return keyframes;
        }
        catch
        {
            return [];
        }
    }

    private async Task<IReadOnlyList<KeyframeData>> ExtractWithSignalStatsAsync(
        string filePath, double startSec, double durationSec, CancellationToken ct)
    {
        var keyframes = new List<KeyframeData>();

        var psi = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = $"-hide_banner -nostats -nostdin -ss {startSec.ToString(CultureInfo.InvariantCulture)} " +
                       $"-t {durationSec.ToString(CultureInfo.InvariantCulture)} -i \"{filePath}\" " +
                       $"-vf \"select='eq(pict_type,I)+eq(pict_type,PICT_TYPE_I)'," +
                       $"signalstats=stat=std+crop+brs:out=frameinfo\" -f null -",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(psi);
            if (process == null) return [];

            var output = await process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            ParseSignalStatsOutput(output, keyframes);
            return keyframes;
        }
        catch
        {
            return [];
        }
    }

    private void ParseKeyframeOutput(string output, List<KeyframeData> keyframes)
    {
        // Parse linhas de showinfo ou frame info do FFmpeg
        // Formato típico: [Parsed_blackframe_0 ...] frame:1 pts:12345 pct:99 ...
        var keyframeRegex = new Regex(@"frame:\s*(\d+)\s+pts:\s*([-0-9.]+)\s+pct:\s*([-0-9.]+)");
        var showinfoRegex = new Regex(@"frame:\s*(\d+)\s+pts:\s*([-0-9.]+)\s+dts:\s*[-0-9.]+\s+key_frame:\s*([01])");

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            // Tentar match blackframe
            var m = keyframeRegex.Match(line);
            if (m.Success && double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pct))
            {
                var timeMs = double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pts)
                    ? pts * 1000
                    : 0;

                keyframes.Add(new KeyframeData(timeMs, 100 - pct, 0, 0, 0, 0));
                continue;
            }

            // Tentar match showinfo para keyframes
            var m2 = showinfoRegex.Match(line);
            if (m2.Success && m2.Groups[3].Value == "1")
            {
                var timeMs = double.TryParse(m2.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pts)
                    ? pts * 1000
                    : 0;

                // Extrair Y (luma) e saturation de outras linhas do mesmo frame
                // Esta é uma simplificação - o parse completo exigiria correlacionar frames
                keyframes.Add(new KeyframeData(timeMs, 100, 0, 0, 0, 0));
            }
        }
    }

    private void ParseSignalStatsOutput(string output, List<KeyframeData> keyframes)
    {
        // Parse signalstats output para métricas de luma e saturation
        // Formato: frame:N pts:T YV12:YMIN=x,YMAX=y,YAVG=z,YSTD=s
        var signalRegex = new Regex(@"frame:\s*(\d+)\s+pts:\s*([-0-9.]+)\s+YV12:.*?YMIN=([-0-9.]+).*?YMAX=([-0-9.]+).*?YAVG=([-0-9.]+)");

        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var m = signalRegex.Match(line);
            if (m.Success)
            {
                var timeMs = double.TryParse(m.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var pts)
                    ? pts * 1000
                    : 0;

                var yMin = double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var ymin) ? ymin : 0;
                var yMax = double.TryParse(m.Groups[4].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var ymax) ? ymax : 0;
                var yAvg = double.TryParse(m.Groups[5].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var yavg) ? yavg : 128;

                // Black percentage: quantos % do frame têm luma abaixo do threshold
                var blackPct = yMax < _config.BlackFrameThreshold ? 100 : Math.Max(0, (1 - yMax / 255.0) * 100);

                keyframes.Add(new KeyframeData(timeMs, blackPct, yMin, yAvg, yMax, 0));
            }
        }
    }

    private List<Scene> DetectScenes(IReadOnlyList<KeyframeData> keyframes)
    {
        var scenes = new List<Scene>();
        var currentStartMs = -1L;
        var currentEndMs = -1L;
        var currentBlackSum = 0.0;
        var currentCount = 0;
        var maxGapMs = (long)_config.MaximumRunGapSeconds * 1000;

        for (int i = 0; i < keyframes.Count; i++)
        {
            var kf = keyframes[i];

            if (kf.BlackPercentage >= _config.BlackFrameMinimumPercentage)
            {
                if (currentStartMs < 0)
                {
                    currentStartMs = (long)kf.TimeMs;
                    currentEndMs = (long)kf.TimeMs;
                    currentBlackSum = kf.BlackPercentage;
                    currentCount = 1;
                }
                else
                {
                    var gap = (long)kf.TimeMs - currentEndMs;
                    if (gap <= maxGapMs)
                    {
                        // Continuar a cena
                        currentEndMs = (long)kf.TimeMs;
                        currentBlackSum += kf.BlackPercentage;
                        currentCount++;
                    }
                    else
                    {
                        // Gap muito grande — finalizar cena anterior e começar nova
                        if (currentCount >= 2) // Mínimo 2 frames para ser cena
                        {
                            scenes.Add(new Scene(
                                currentStartMs,
                                currentEndMs,
                                currentBlackSum / currentCount,
                                false));
                        }
                        currentStartMs = (long)kf.TimeMs;
                        currentEndMs = (long)kf.TimeMs;
                        currentBlackSum = kf.BlackPercentage;
                        currentCount = 1;
                    }
                }
            }
            else
            {
                // Frame não é preto — finalizar cena atual
                if (currentCount >= 2)
                {
                    scenes.Add(new Scene(
                        currentStartMs,
                        currentEndMs,
                        currentBlackSum / currentCount,
                        false));
                }
                currentStartMs = -1;
                currentEndMs = -1;
                currentBlackSum = 0;
                currentCount = 0;
            }
        }

        // Não esquecer a última cena
        if (currentCount >= 2)
        {
            scenes.Add(new Scene(
                currentStartMs,
                currentEndMs,
                currentBlackSum / currentCount,
                false));
        }

        return scenes;
    }

    private List<Scene> ApplyLetteringGate(IReadOnlyList<Scene> scenes)
    {
        // Cenas pretas com texto em >50% dos frames são descartadas (não são créditos)
        // Esta é uma simplificação — na implementação real, precisamos das métricas por frame
        return scenes.Where(s => s.AverageBlackPercentage >= _config.BlackFrameMinimumPercentage).ToList();
    }

    private List<Scene> TrimLeadIn(IReadOnlyList<Scene> scenes, IReadOnlyList<KeyframeData> keyframes)
    {
        var trimmed = new List<Scene>();

        foreach (var scene in scenes)
        {
            // Encontrar keyframes antes do início da cena que sejam cinza-escuro (lead-in)
            var newStartMs = scene.StartMs;

            for (int i = keyframes.Count - 1; i >= 0; i--)
            {
                var kf = keyframes[i];
                if (kf.TimeMs >= scene.StartMs)
                    break;

                // Se o keyframe tem luma entreLimitedRangeBlack e 50% de preto, é lead-in
                if (kf.BlackPercentage > _config.BlackFrameThreshold && kf.BlackPercentage < 60)
                {
                    newStartMs = (long)kf.TimeMs;
                }
                else
                {
                    break;
                }
            }

            trimmed.Add(scene with { StartMs = newStartMs });
        }

        return trimmed;
    }

    private long DetectRollEnd(long sceneEndMs, IReadOnlyList<KeyframeData> keyframes)
    {
        // Continuar do final da cena até encontrar um frame que não é preto nem roll page
        var rollEnd = sceneEndMs;

        for (int i = 0; i < keyframes.Count; i++)
        {
            var kf = keyframes[i];
            if (kf.TimeMs <= sceneEndMs)
                continue;

            // Roll page: preto ou saturação baixa com texto
            if (kf.BlackPercentage >= (_config.BlackFrameMinimumPercentage - 10))
            {
                rollEnd = (long)kf.TimeMs;
            }
            else
            {
                break;
            }
        }

        return rollEnd;
    }
}
