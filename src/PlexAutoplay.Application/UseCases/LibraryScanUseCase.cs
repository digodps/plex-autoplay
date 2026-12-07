using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Domain;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;

namespace PlexAutoplay.Application.UseCases;

public record EpisodeSeed(string RatingKey, string SeriesRatingKey, int SeasonNumber, int EpisodeNumber, string Title, string FilePath);

public record ScanSummary(int Processed, int Skipped, int Errors);

/// <summary>
/// Fronteira de escaneamento de bibliotecas: skip-se-já-tem-intro-e-credits,
/// resolve o caminho local, detecta marcadores (ffprobe) e grava no repositório.
/// Processa episódios em paralelo com limite de concorrência.
/// </summary>
public class LibraryScanUseCase
{
    private readonly IMarkerDetector _markerDetector;
    private readonly IMarkerRepository _markerRepository;
    private readonly IBulkInsertService _bulkInsert;
    private readonly IPathResolver _pathResolver;
    private readonly IMarkerFileCache _fileCache;
    private readonly ILogger<LibraryScanUseCase> _logger;
    private readonly int _maxParallelism;

    public LibraryScanUseCase(
        IMarkerDetector markerDetector,
        IMarkerRepository markerRepository,
        IBulkInsertService bulkInsert,
        IPathResolver pathResolver,
        IMarkerFileCache fileCache,
        ILogger<LibraryScanUseCase> logger)
    {
        _markerDetector = markerDetector;
        _markerRepository = markerRepository;
        _bulkInsert = bulkInsert;
        _pathResolver = pathResolver;
        _fileCache = fileCache;
        _logger = logger;
        _maxParallelism = GetMaxParallelism();
    }

    private static int GetMaxParallelism()
    {
        var env = Environment.GetEnvironmentVariable("MARKER_SCAN_MAX_PARALLELISM");
        if (int.TryParse(env, out var value) && value > 0)
            return value;
        // Default: half of logical processors, min 2, max 8
        var cores = Environment.ProcessorCount;
        return Math.Clamp(cores / 2, 2, 8);
    }

    public async Task<ScanSummary> ScanLibraryAsync(
        IEnumerable<EpisodeSeed> seeds,
        IReadOnlyList<string> mediaRoots,
        string? origin = null,
        string? jobId = null,
        IScanJobLogStore? scanJobLogs = null)
    {
        var processed = 0;
        var skipped = 0;
        var errors = 0;

        var episodeList = seeds.ToList();
        Log("info", $"[ESCANEAMENTO] {episodeList.Count} episódios para processar (paralelismo: {_maxParallelism})", jobId, scanJobLogs);

        // Pre-filter: bulk load existing markers (single query with IN clause)
        var episodeRatingKeys = episodeList.Select(e => e.RatingKey).ToList();
        var existingMarkers = episodeRatingKeys.Count > 0
            ? await _markerRepository.GetAllByRatingKeysAsync(episodeRatingKeys)
            : new HashSet<(string RatingKey, string Kind)>();

        existingMarkers ??= new HashSet<(string RatingKey, string Kind)>();

        // Build mutable lookup: RatingKey -> HashSet<Kind>
        var knownMarkers = new ConcurrentDictionary<string, HashSet<string>>();
        foreach (var (ratingKey, kind) in existingMarkers)
        {
            knownMarkers.AddOrUpdate(ratingKey, _ => new HashSet<string> { kind }, (_, existing) => { existing.Add(kind); return existing; });
        }

        // Separate episodes that already have markers from those needing detection
        var toProcess = new List<EpisodeSeed>();
        foreach (var seed in episodeList)
        {
            var hasIntro = knownMarkers.TryGetValue(seed.RatingKey, out var kinds) && kinds.Contains("intro");
            var hasCredits = knownMarkers.TryGetValue(seed.RatingKey, out var kinds2) && kinds2.Contains("credits");
            if (hasIntro || hasCredits)
            {
                skipped++;
                Log("info", $"[EP {seed.RatingKey}] ⏭ PULADO (já tem marcador): S{seed.SeasonNumber:D2}E{seed.EpisodeNumber:D2} \"{seed.Title}\"", jobId, scanJobLogs);
            }
            else
            {
                toProcess.Add(seed);
            }
        }

        if (toProcess.Count == 0)
        {
            Log("info", $"[ESCANEAMENTO] Concluído: 0 processados, {skipped} pulados, 0 erros", jobId, scanJobLogs);
            return new ScanSummary(0, skipped, 0);
        }

        Log("info", $"[ESCANEAMENTO] {toProcess.Count} episódios precisam de detecção, {skipped} já têm marcador", jobId, scanJobLogs);

        // Process in parallel with limited concurrency
        var options = new ParallelOptions { MaxDegreeOfParallelism = _maxParallelism };
        var processedCount = 0;
        var skippedCount = 0;
        var errorsCount = 0;
        var episodesToUpsert = new ConcurrentBag<SeriesEpisode>();

        await Parallel.ForEachAsync(toProcess, options, async (seed, ct) =>
        {
            var episodeStopwatch = Stopwatch.StartNew();
            var ratingKey = seed.RatingKey;
            var episodeId = $"S{seed.SeasonNumber:D2}E{seed.EpisodeNumber:D2} \"{seed.Title}\"";

            try
            {
                // Collect episode metadata for bulk upsert (single transaction after loop)
                episodesToUpsert.Add(new SeriesEpisode
                {
                    RatingKey = ratingKey,
                    SeriesRatingKey = seed.SeriesRatingKey,
                    SeasonNumber = seed.SeasonNumber,
                    EpisodeNumber = seed.EpisodeNumber,
                    Title = seed.Title,
                    UpdatedAt = DateTime.UtcNow
                });

                var localPath = _pathResolver.Resolve(mediaRoots, seed.FilePath);
                if (string.IsNullOrEmpty(localPath) || !File.Exists(localPath))
                {
                    Interlocked.Increment(ref skippedCount);
                    Log("warning", $"[EP {ratingKey}] ⏭ PULADO (arquivo não encontrado): {episodeId} | Caminho resolvido: '{localPath ?? "null"}' - {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                    return;
                }

                // Get file stats for cache validation
                var fileInfo = new FileInfo(localPath);
                var fileMtimeTicks = fileInfo.LastWriteTimeUtc.Ticks;
                var fileSize = fileInfo.Length;

                // Check cache: size + mtime + hash must all match to skip ffprobe
                // Compute hash only when size+mtime match to avoid unnecessary I/O
                string? precomputedHash = null;
                var cacheHit = false;
                if (_fileCache is not null)
                {
                    var cacheEntry = await _fileCache.TryGetAsync(localPath);
                    if (cacheEntry is not null &&
                        cacheEntry.LastSize == fileSize &&
                        cacheEntry.LastMtimeTicks == fileMtimeTicks &&
                        !string.IsNullOrEmpty(cacheEntry.LastHash))
                    {
                        // Recompute hash of first 4KB to verify integrity
                        precomputedHash = await FileHasher.ComputeFileHashAsync(localPath);
                        if (precomputedHash != null && precomputedHash.Equals(cacheEntry.LastHash, StringComparison.Ordinal))
                        {
                            cacheHit = true;
                            Log("info", $"[EP {ratingKey}] 🗂 CACHE HIT (skip ffprobe): {episodeId} — {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                        }
                    }
                }

                List<Marker> markers;
                if (cacheHit)
                {
                    // File hasn't changed (hash + size + mtime match) — no new markers expected
                    markers = [];
                    Interlocked.Increment(ref skippedCount);
                }
                else
                {
                    var detectStopwatch = Stopwatch.StartNew();
                    Log("debug", $"[EP {ratingKey}] 🔍 Detectando marcadores: {episodeId} | Arquivo: {localPath}", jobId, scanJobLogs);

                    markers = _markerDetector.Detect(localPath).ToList();
                    detectStopwatch.Stop();

                    // Update cache after detection (reuse precomputed hash if available)
                    if (markers.Count > 0 && _fileCache is not null)
                    {
                        var hash = precomputedHash ?? await FileHasher.ComputeFileHashAsync(localPath);
                        if (!string.IsNullOrEmpty(hash))
                        {
                            await _fileCache.SetAsync(localPath, fileSize, hash, fileMtimeTicks, DateTime.UtcNow);
                        }
                    }
                }

                if (markers.Count == 0)
                {
                    Log("info", $"[EP {ratingKey}] ⚠ NENHUM MARCADOR DETECTADO: {episodeId} - Total: {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                    return;
                }

                var addedMarkers = 0;
                foreach (var marker in markers)
                {
                    var markerStopwatch = Stopwatch.StartNew();
                    var alreadyExists = knownMarkers.TryGetValue(ratingKey, out var kinds) && kinds.Contains(marker.Kind);
                    if (!alreadyExists)
                    {
                        await _markerRepository.AddAsync(marker with { RatingKey = ratingKey, Origin = origin ?? marker.Origin });
                        Interlocked.Increment(ref processedCount);
                        addedMarkers++;
                        // Update in-memory tracking
                        knownMarkers.AddOrUpdate(ratingKey, _ => new HashSet<string> { marker.Kind }, (_, existing) => { existing.Add(marker.Kind); return existing; });
                        Log("info", $"[EP {ratingKey}] ✓ MARCADOR {marker.Kind.ToUpper()} ADICIONADO: {episodeId} | Início: {marker.StartMs / 1000.0:F2}s, Fim: {marker.EndMs / 1000.0:F2}s - {FormatDuration(markerStopwatch.Elapsed)}", jobId, scanJobLogs);
                    }
                    else
                    {
                        Log("info", $"[EP {ratingKey}] = MARCADOR {marker.Kind.ToUpper()} JÁ EXISTE: {episodeId} - {FormatDuration(markerStopwatch.Elapsed)}", jobId, scanJobLogs);
                    }
                }

                if (addedMarkers > 0)
                {
                    Log("info", $"[EP {ratingKey}] ✅ PROCESSADO COM SUCESSO: {episodeId} | Marcadores novos: {addedMarkers}/{markers.Count} - Total: {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                }
                else
                {
                    Log("info", $"[EP {ratingKey}] = INALTERADO (marcadores já existentes): {episodeId} - Total: {FormatDuration(episodeStopwatch.Elapsed)}", jobId, scanJobLogs);
                    Interlocked.Increment(ref skippedCount);
                }
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref errorsCount);
                var errorDetail = $"{ex.GetType().Name}: {ex.Message}";
                if (ex.InnerException != null)
                    errorDetail += $" | Inner: {ex.InnerException.GetType().Name}: {ex.InnerException.Message}";
                Log("error", $"[EP {ratingKey}] ✗ ERRO: {episodeId} - {FormatDuration(episodeStopwatch.Elapsed)} - {errorDetail}", jobId, scanJobLogs);
            }
        });

        // Bulk upsert all collected episode metadata in a single transaction
        if (episodesToUpsert.Count > 0)
        {
            await _bulkInsert.BulkUpsertSeriesEpisodesAsync(episodesToUpsert.ToList());
        }

        processed = processedCount;
        skipped += skippedCount;
        errors = errorsCount;

        Log("info", $"[ESCANEAMENTO] Concluído: {processed} processados, {skipped} pulados, {errors} erros", jobId, scanJobLogs);
        return new ScanSummary(processed, skipped, errors);
    }

    private void Log(string level, string message, string? jobId, IScanJobLogStore? scanJobLogs)
    {
        if (!string.IsNullOrEmpty(jobId) && scanJobLogs != null)
        {
            _ = Task.Run(async () => await scanJobLogs.AddLogAsync(jobId, level, message));
        }
        switch (level.ToLower())
        {
            case "debug":
                _logger.LogDebug(message);
                break;
            case "info":
                _logger.LogInformation(message);
                break;
            case "warning":
                _logger.LogWarning(message);
                break;
            case "error":
                _logger.LogError(message);
                break;
            default:
                _logger.LogInformation(message);
                break;
        }
    }

    private static string FormatDuration(TimeSpan ts)
    {
        if (ts.TotalSeconds < 1)
            return $"{ts.TotalMilliseconds:F0}ms";
        if (ts.TotalMinutes < 1)
            return $"{ts.TotalSeconds:F1}s";
        if (ts.TotalHours < 1)
            return $"{ts.TotalMinutes:F1}min";
        return $"{ts.TotalHours:F1}h";
    }
}
