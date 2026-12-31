using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using PlexAutoplay.Application;
using PlexAutoplay.Domain.Ports;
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
    private readonly EpisodeCatalogResolver _catalogResolver;
    private readonly IServiceProvider _serviceProvider;
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly ConcurrentDictionary<string, DebounceTimer> _debounceTimers = new();

    private readonly TimeSpan _debounceWindow;
    private readonly TimeSpan _catalogTimeout;
    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "mkv", "mp4", "avi", "webm", "mov", "ts", "m2ts"
    };

    // Regex para identificar pasta de temporada pelo nome completo
    // (ex: "Temporada 01", "Season 2", "S01", "01")
    private static readonly Regex SeasonFolderPattern = new(
        @"^(?:(?:s|season|seasons?|saison|temporada|temp)[_\-. ]*)?\d{1,3}$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public MediaFileWatcherService(
        ILogger<MediaFileWatcherService> logger,
        IAppSettingsStore settingsStore,
        IScanJobRepository scanJobs,
        LibraryLocationResolver libraryResolver,
        EpisodeCatalogResolver catalogResolver,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _settingsStore = settingsStore;
        _scanJobs = scanJobs;
        _libraryResolver = libraryResolver;
        _catalogResolver = catalogResolver;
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

        // Tempo máximo de espera até o catálogo do Plex reconhecer um arquivo novo.
        // O scanner incremental do Plex leva alguns segundos após a criação do arquivo;
        // passar disso indica problema no Plex (fora do ar, biblioteca travada etc.).
        var envCatalogTimeout = Environment.GetEnvironmentVariable("WATCHER_CATALOG_TIMEOUT_SECONDS");
        if (int.TryParse(envCatalogTimeout, out var catalogSeconds) && catalogSeconds > 0)
        {
            _catalogTimeout = TimeSpan.FromSeconds(catalogSeconds);
        }
        else
        {
            _catalogTimeout = EpisodeCatalogResolver.DefaultTimeout;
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

        // Atualiza o mapa MediaRoot → Biblioteca Plex com dados ao vivo
        await RefreshLibraryMapAsync(LogLevel.Information);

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

            var mediaRoots = await GetCurrentMediaRootsAsync();

            // Atualiza o mapa MediaRoot→Biblioteca com dados ao vivo do Plex
            // (self-heal: se o Plex estava fora no startup, o mapa ficaria vazio
            // para sempre e nenhum episódio seria resolvido)
            await RefreshLibraryMapAsync();

            // Resolver biblioteca Plex
            var library = _libraryResolver.Resolve(filePath);

            string? episodeRatingKey = null;
            string? seriesRatingKey = null;
            int? seasonNumber = null;
            int? episodeNumber = null;

            if (library != null && eventType == EventType.Created)
            {
                // Aguarda o catálogo do Plex reconhecer o arquivo — o scanner incremental
                // leva alguns segundos após a criação. O timeout é limitado para não
                // segurar a fila indefinidamente; se expirar, o job segue sem chave de
                // episódio e roda em modo biblioteca (varredura completa da biblioteca).
                var episode = await _catalogResolver.WaitForEpisodeAsync(filePath, mediaRoots, library.Key, _catalogTimeout);

                if (episode != null)
                {
                    episodeRatingKey = episode.RatingKey;
                    seriesRatingKey = episode.SeriesRatingKey;
                    seasonNumber = episode.SeasonNumber;
                    episodeNumber = episode.EpisodeNumber;
                }
                else
                {
                    _logger.LogWarning("[WATCHER] Catálogo do Plex ainda não reconheceu {Path} após {Seconds}s — job seguido sem chave de episódio",
                        filePath, _catalogTimeout.TotalSeconds);
                }
            }
            // Para eventos de exclusão não há o que resolver no catálogo:
            // o job segue em modo biblioteca e o arquivo ausente é pulado.

            // Criar e enfileirar job.
            // Não removemos jobs watcher pendentes de outras pastas: a deleção global
            // mataria o job de um evento concorrente (fome entre pastas). O dedup por
            // série já é feito pelo background service antes de executar (RemovePendingJobsBySeries).
            using var scope = _serviceProvider.CreateScope();
            var scanJobs = scope.ServiceProvider.GetRequiredService<IScanJobRepository>();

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

            var seriesTitle = InferSeriesTitleFromPath(filePath, mediaRoots);
            if (seriesTitle != null)
            {
                job.CurrentSeriesKey = seriesRatingKey ?? seriesTitle;
                job.CurrentSeriesTitle = seriesTitle;
            }

            if (seasonNumber.HasValue)
            {
                job.CurrentSeasonNumber = seasonNumber.Value;
            }

            if (episodeNumber.HasValue)
            {
                job.CurrentEpisodeNumber = episodeNumber.Value;
            }

            job.CurrentEpisodeTitle = Path.GetFileName(filePath);
            job.CurrentStep = eventType == EventType.Deleted ? "episode:removed" : "episode:new-file";
            job.CurrentMarkerStatus = eventType == EventType.Deleted ? "removed" : "pending";

            await scanJobs.AddAsync(job);
            _logger.LogInformation("[WATCHER] Job {JobId} enfileirado (trigger=watcher, episodeKey={EpisodeKey}): {Title}",
                jobId, episodeRatingKey ?? "null", job.CurrentEpisodeTitle ?? seriesTitle ?? "desconhecido");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[WATCHER] Erro ao processar arquivo após debounce: {Path}", filePath);
        }
    }

    /// <summary>
    /// Atualiza o mapa MediaRoot→Biblioteca com dados ao vivo do Plex.
    /// Se a consulta falhar, mantém o mapa anterior (não sobrescreve com vazio).
    /// </summary>
    private async Task RefreshLibraryMapAsync(LogLevel level = LogLevel.Debug)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var plexClient = scope.ServiceProvider.GetRequiredService<IPlexApiClient>();
            var result = await plexClient.GetLibrariesAsync();
            if (result.Failed)
            {
                _logger.LogWarning("[WATCHER] Falha ao atualizar mapa de bibliotecas do Plex: {Error}",
                    result.ErrorMessage);
                return;
            }

            var mediaRoots = await GetCurrentMediaRootsAsync();
            _libraryResolver.Build(mediaRoots, result.Libraries);
            _logger.Log(level, "[WATCHER] Mapa MediaRoot→Plex: {Mapped} de {Total} MediaRoots mapeados",
                _libraryResolver.MappedRootCount, mediaRoots.Count);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[WATCHER] Erro ao atualizar mapa de bibliotecas do Plex");
        }
    }

    /// <summary>
    /// Infere o nome da série a partir do caminho do arquivo, subindo na árvore de
    /// diretórios e ignorando pastas de temporada ("Temporada 01", "Season 2", "01").
    /// Arquivos diretamente na raiz da biblioteca não têm pasta de série — nesse caso
    /// usa o nome do arquivo como último recurso (mesmo comportamento do sync manual).
    /// </summary>
    private static string? InferSeriesTitleFromPath(string filePath, IReadOnlyList<string> mediaRoots)
    {
        var dir = Path.GetDirectoryName(filePath);
        while (!string.IsNullOrEmpty(dir))
        {
            // Diretório é um MediaRoot: o arquivo está na raiz da biblioteca (sem pasta de série)
            if (mediaRoots.Any(r => SamePath(r, dir)))
                break;

            var name = Path.GetFileName(dir);
            if (string.IsNullOrEmpty(name))
            {
                dir = Path.GetDirectoryName(dir);
                continue;
            }

            if (SeasonFolderPattern.IsMatch(name))
            {
                // Pasta de temporada — o nome da série está um nível acima
                dir = Path.GetDirectoryName(dir);
                continue;
            }

            return name;
        }

        // Último recurso: usa o nome do arquivo sem extensão
        return Path.GetFileNameWithoutExtension(filePath);
    }

    private static bool SamePath(string? a, string? b) =>
        string.Equals(
            a?.Trim().TrimEnd('/', '\\'),
            b?.Trim().TrimEnd('/', '\\'),
            StringComparison.OrdinalIgnoreCase);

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
