using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Application;
using System.Text.RegularExpressions;

namespace PlexAutoplay.Infrastructure.Media;

/// <summary>
/// Background service que monitora arquivos de mídia no disco via FileSystemWatcher.
/// Detecta mudanças (criação, modificação, exclusão, renomeação) e dispara
/// sincronização seletiva para o episódio afetado.
/// </summary>
public class MediaFileWatcherService : BackgroundService
{
    private readonly ILogger<MediaFileWatcherService> _logger;
    private readonly IAppSettingsStore _settingsStore;
    private readonly IScanJobRepository _scanJobs;
    private readonly LibraryLocationResolver _libraryResolver;
    private readonly IServiceProvider _serviceProvider;
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly ConcurrentDictionary<string, DebounceTimer> _debounceTimers = new();

    private readonly TimeSpan _debounceWindow;
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "mkv", "mp4", "avi", "webm", "mov", "ts", "m2ts"
    };

    // Regex para extrair S01E03 de nomes de arquivo
    private static readonly Regex EpisodePattern = new(
        @"(?:s|season)[_-]?\s*(\d{1,3})\s*[_.\-]?[e_\-]?\s*(\d{1,3})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Padrão numérico: 01, 01-03, 01.mkv, etc.
    private static readonly Regex NumericPattern = new(
        @"^(\d{1,3})(?:[_.\- ]+(\d{1,3}))?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // Regex para identificar temporada a partir do nome da pasta
    private static readonly Regex SeasonFolderPattern = new(
        @"(?:saison|season|temporada|temp|seasons?)\s*(\d{1,3})",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public MediaFileWatcherService(
        ILogger<MediaFileWatcherService> logger,
        IAppSettingsStore settingsStore,
        IScanJobRepository scanJobs,
        LibraryLocationResolver libraryResolver,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _settingsStore = settingsStore;
        _scanJobs = scanJobs;
        _libraryResolver = libraryResolver;
        _serviceProvider = serviceProvider;

        var envSeconds = Environment.GetEnvironmentVariable("WATCHER_DEBOUNCE_SECONDS");
        if (int.TryParse(envSeconds, out var seconds) && seconds > 0)
        {
            _debounceWindow = TimeSpan.FromSeconds(seconds);
        }
        else
        {
            _debounceWindow = TimeSpan.FromSeconds(5);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MediaFileWatcherService iniciado");
        await StartWatchingAsync(stoppingToken);

        // Monitorar mudanças nas configurações (MediaRoots)
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

                // Verificar se os MediaRoots mudaram
                var currentRoots = await GetCurrentMediaRootsAsync();
                var watchers = _watchers.ToList();

                if (watchers.Count == 0 || !AreRootsEqual(watchers, currentRoots))
                {
                    _logger.LogInformation("MediaRoots alterados, recarregando watchers");
                    await StopWatchingAsync();
                    await StartWatchingAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro ao verificar mudanças nos MediaRoots");
            }
        }
    }

    /// <summary>
    /// Inicia watchers para todos os MediaRoots configurados.
    /// </summary>
    private async Task StartWatchingAsync(CancellationToken ct = default)
    {
        var mediaRoots = await GetCurrentMediaRootsAsync();
        if (mediaRoots.Count == 0)
        {
            _logger.LogInformation("Nenhum MediaRoot configurado, watcher em modo idle");
            return;
        }

        // Buscar bibliotecas do Plex para construir o mapa
        PlexLibraryDto[] libraries = [];
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var plexClient = scope.ServiceProvider.GetRequiredService<IPlexApiClient>();
            var result = await plexClient.GetLibrariesAsync();
            if (!result.Failed)
            {
                libraries = result.Libraries.ToArray();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Falha ao buscar bibliotecas do Plex para mapeamento de localização");
        }

        // Construir o mapa MediaRoot → Biblioteca Plex
        _libraryResolver.Build(mediaRoots, libraries);
        _logger.LogInformation("Mapeamento MediaRoot→Plex: {Mapped} de {Total} MediaRoots mapeados",
            _libraryResolver.MappedRootCount, mediaRoots.Count);

        // Iniciar watchers
        foreach (var root in mediaRoots)
        {
            try
            {
                var watcher = new FileSystemWatcher
                {
                    Path = root,
                    IncludeSubdirectories = true,
                    EnableRaisingEvents = true,
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite
                };

                watcher.Created += OnFileChanged;
                watcher.Changed += OnFileChanged;
                watcher.Deleted += OnFileDeleted;
                watcher.Renamed += OnRenamed;

                _watchers.Add(watcher);
                _logger.LogInformation("Watcher iniciado para: {Root}", root);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao iniciar watcher para: {Root}", root);
            }
        }
    }

    private async Task StopWatchingAsync()
    {
        foreach (var watcher in _watchers)
        {
            try
            {
                watcher.EnableRaisingEvents = false;
                watcher.Created -= OnFileChanged;
                watcher.Changed -= OnFileChanged;
                watcher.Deleted -= OnFileDeleted;
                watcher.Renamed -= OnRenamed;
                watcher.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Erro ao parar watcher");
            }
        }
        _watchers.Clear();
        _logger.LogInformation("Todos os watchers parados");
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        if (!VideoExtensions.Contains(Path.GetExtension(e.FullPath).TrimStart('.')))
        {
            _logger.LogDebug("[WATCHER] Arquivo não-vídeo ignorado: {Path}", e.FullPath);
            return;
        }

        var folder = Path.GetDirectoryName(e.FullPath) ?? "";
        _logger.LogDebug("[WATCHER] Arquivo detectado: {Path} (pasta: {Folder})", e.FullPath, folder);
        ScheduleDebounce(folder, e.FullPath, EventType.Created);
    }

    private void OnFileDeleted(object sender, FileSystemEventArgs e)
    {
        if (!VideoExtensions.Contains(Path.GetExtension(e.FullPath).TrimStart('.')))
        {
            return;
        }

        var folder = Path.GetDirectoryName(e.FullPath) ?? "";
        _logger.LogInformation("[WATCHER] Arquivo deletado: {Path} (pasta: {Folder})", e.FullPath, folder);
        ScheduleDebounce(folder, e.FullPath, EventType.Deleted);
    }

    private void OnRenamed(object sender, RenamedEventArgs e)
    {
        if (!VideoExtensions.Contains(Path.GetExtension(e.FullPath).TrimStart('.')))
        {
            return;
        }

        var folder = Path.GetDirectoryName(e.FullPath) ?? "";
        _logger.LogInformation("[WATCHER] Arquivo renomeado: {OldName} → {NewPath}", e.OldFullPath, e.FullPath);
        // Considerar como criação do novo + exclusão do antigo
        ScheduleDebounce(folder, e.FullPath, EventType.Created);
    }

    private enum EventType { Created, Deleted }

    private void ScheduleDebounce(string folder, string filePath, EventType eventType)
    {
        var debounce = _debounceTimers.AddOrUpdate(
            folder,
            // Factory: cria novo timer
            _ =>
            {
                var cts = new CancellationTokenSource();
                var timer = new System.Threading.Timer(
                    _ => OnDebounceTimeout(folder, filePath, eventType),
                    null,
                    _debounceWindow,
                    Timeout.InfiniteTimeSpan);
                return new DebounceTimer(timer, cts);
            },
            // Update: reseta timer existente
            (_, existing) =>
            {
                existing.Timer.Change(_debounceWindow, Timeout.InfiniteTimeSpan);
                return existing;
            });

        // Armazena o último arquivo da pasta para o timeout
        // (sobrescreve o filePath do callback — ok, pois é o último evento da pasta)
        lock (debounce)
        {
            debounce.LastFilePath = filePath;
            debounce.EventType = eventType;
        }
    }

    private void OnDebounceTimeout(string folder, string filePath, EventType eventType)
    {
        lock (this)
        {
            _debounceTimers.TryRemove(folder, out var debounce);
            debounce?.Timer.Dispose();
            debounce?.Cts?.Cancel();
            debounce?.Cts?.Dispose();
        }

        // Criar job de synchronização
        _ = ProcessFileAsync(filePath, eventType);
    }

    private async Task ProcessFileAsync(string filePath, EventType eventType)
    {
        try
        {
            _logger.LogInformation("[WATCHER] Processando arquivo após debounce: {Path} ({Type})",
                filePath, eventType);

            // Resolver biblioteca Plex
            var library = _libraryResolver.Resolve(filePath);

            // Inferir série/episódio do caminho
            var inference = InferEpisodeInfo(filePath, library?.Title);

            // Resolver episode rating key via Plex (necessário para modo DeltaEpisode)
            string? episodeRatingKey = null;
            string? seriesRatingKey = null;

            if (library != null && inference.SeasonNumber.HasValue && inference.EpisodeNumber.HasValue)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var plexClient = scope.ServiceProvider.GetRequiredService<IPlexApiClient>();
                    var episodesResult = await plexClient.GetEpisodesAsync(library.Key);

                    if (!episodesResult.Failed && episodesResult.Episodes.Count > 0)
                    {
                        // Encontrar episódio por número de temporada/episódio (mais confiável que comparação de caminhos,
                        // pois o Plex reporta caminhos de dentro do container enquanto o watcher vê os caminhos locais montados)
                        var matchedEpisode = episodesResult.Episodes.FirstOrDefault(e =>
                            e.ParentIndex == inference.SeasonNumber.Value &&
                            e.Index == inference.EpisodeNumber.Value);

                        if (matchedEpisode != null)
                        {
                            episodeRatingKey = matchedEpisode.RatingKey;
                            seriesRatingKey = matchedEpisode.ParentRatingKey;
                            _logger.LogDebug("[WATCHER] Episódio resolvido: {RatingKey} (série: {SeriesKey})",
                                episodeRatingKey, seriesRatingKey);
                        }
                        else
                        {
                            _logger.LogWarning("[WATCHER] Nenhum episódio S{Season:D2}E{Episode:D2} encontrado no catálogo Plex",
                                inference.SeasonNumber.Value, inference.EpisodeNumber.Value);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[WATCHER] Falha ao resolver episódio no Plex: {Path}", filePath);
                }
            }

            // Criar e enfileirar job
            using var scope2 = _serviceProvider.CreateScope();
            var scanJobs = scope2.ServiceProvider.GetRequiredService<IScanJobRepository>();

            // Remover jobs watcher pendentes da mesma pasta para evitar duplicação
            await scanJobs.RemovePendingWatcherJobsAsync();

            var jobId = Guid.NewGuid().ToString("N");
            var job = new ScanJob
            {
                JobId = jobId,
                Status = "queued",
                Trigger = "watcher",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                CurrentEpisodeKey = episodeRatingKey
            };

            // Preencher trace
            if (library != null)
            {
                job.CurrentLibraryKey = library.Key;
                job.CurrentLibraryTitle = library.Title;
            }

            if (inference.SeriesName != null)
            {
                job.CurrentSeriesKey = seriesRatingKey ?? inference.SeriesName;
                job.CurrentSeriesTitle = inference.SeriesName;
            }

            if (inference.SeasonNumber.HasValue)
            {
                job.CurrentSeasonNumber = inference.SeasonNumber.Value;
            }

            if (inference.EpisodeNumber.HasValue)
            {
                job.CurrentEpisodeNumber = inference.EpisodeNumber.Value;
                job.CurrentEpisodeTitle = Path.GetFileName(filePath);
            }

            job.CurrentStep = eventType == EventType.Deleted ? "episode:removed" : "episode:new-file";
            job.CurrentMarkerStatus = eventType == EventType.Deleted ? "removed" : "pending";

            await scanJobs.AddAsync(job);
            _logger.LogInformation("[WATCHER] Job {JobId} enfileirado (trigger=watcher): {Title}",
                jobId, job.CurrentEpisodeTitle ?? inference.SeriesName ?? "desconhecido");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WATCHER] Erro ao processar arquivo após debounce: {Path}", filePath);
        }
    }

    private EpisodeInference InferEpisodeInfo(string filePath, string? libraryTitle)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var directoryName = Path.GetDirectoryName(filePath);
        var folderName = directoryName != null ? Path.GetFileName(directoryName) : null;

        int? season = null;
        int? episode = null;
        string? seriesName = null;

        // 1. Tentar padrão S01E03
        var match = EpisodePattern.Match(fileName);
        if (match.Success)
        {
            season = int.TryParse(match.Groups[1].Value, out var s) ? s : null;
            episode = int.TryParse(match.Groups[2].Value, out var e) ? e : null;
        }

        // 2. Tentar padrão numérico (01, 01-03)
        if (!season.HasValue)
        {
            var numMatch = NumericPattern.Match(fileName);
            if (numMatch.Success)
            {
                if (int.TryParse(numMatch.Groups[1].Value, out var numSeason))
                {
                    season = numSeason;
                    if (numMatch.Groups.Count > 2 && numMatch.Groups[2].Success &&
                        int.TryParse(numMatch.Groups[2].Value, out var numEpisode))
                    {
                        episode = numEpisode;
                    }
                }
            }
        }

        // 3. Tentar identificar temporada pelo nome da pasta
        if (!season.HasValue && folderName != null)
        {
            var seasonFolderMatch = SeasonFolderPattern.Match(folderName);
            if (seasonFolderMatch.Success && int.TryParse(seasonFolderMatch.Groups[1].Value, out var folderSeason))
            {
                season = folderSeason;
            }
            // Se pasta é apenas um número (ex: "1", "2"), considerar como temporada
            else if (int.TryParse(folderName, out var plainSeason))
            {
                season = plainSeason;
            }
        }

        // 4. Inferir nome da série a partir do nome da pasta pai
        if (seriesName == null && directoryName != null)
        {
            var parentDir = Path.GetDirectoryName(directoryName);
            if (parentDir != null)
            {
                seriesName = Path.GetFileName(parentDir);
            }
        }

        // Fallback: usar título da biblioteca como nome da série
        if (seriesName == null && libraryTitle != null)
        {
            seriesName = libraryTitle;
        }

        return new EpisodeInference(seriesName, season, episode);
    }

    /// <summary>
    /// Recarrega os watchers com os MediaRoots atuais das configurações.
    /// </summary>
    public async Task ReloadAsync()
    {
        _logger.LogInformation("[WATCHER] Recarregando watchers");
        await StopWatchingAsync();
        await StartWatchingAsync();
        _logger.LogInformation("[WATCHER] Watchers recarregados com sucesso");
    }

    private async Task<IReadOnlyList<string>> GetCurrentMediaRootsAsync()
    {
        var settings = await _settingsStore.GetAsync();
        return settings.MediaRoots;
    }

    private static bool AreRootsEqual(List<FileSystemWatcher> watchers, IReadOnlyList<string> newRoots)
    {
        if (watchers.Count != newRoots.Count)
            return false;

        var watcherPaths = watchers.Select(w => w.Path).OrderBy(p => p).ToList();
        var newPaths = newRoots.OrderBy(r => r).ToList();

        return watcherPaths.SequenceEqual(newPaths, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Timer com CancellationTokenSource para debounce.
    /// </summary>
    private sealed class DebounceTimer
    {
        public System.Threading.Timer Timer { get; }
        public CancellationTokenSource Cts { get; }
        public string? LastFilePath { get; set; }
        public EventType EventType { get; set; }

        public DebounceTimer(System.Threading.Timer timer, CancellationTokenSource cts)
        {
            Timer = timer;
            Cts = cts;
        }
    }

    private record EpisodeInference(string? SeriesName, int? SeasonNumber, int? EpisodeNumber);

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MediaFileWatcherService parando");
        await StopWatchingAsync();
        foreach (var debounce in _debounceTimers.Values)
        {
            debounce.Cts?.Cancel();
            debounce.Cts?.Dispose();
            debounce.Timer?.Dispose();
        }
        _debounceTimers.Clear();
        await base.StopAsync(stoppingToken);
    }
}
