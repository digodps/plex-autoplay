using Microsoft.Extensions.Options;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Application.UseCases.Series;
using PlexAutoplay.Application.UseCases.UserPreferences;
using PlexAutoplay.Application.Events;
using PlexAutoplay.Domain;
using PlexAutoplay.Domain.Entities;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Auth;
using PlexAutoplay.Infrastructure.AutoSkip;
using PlexAutoplay.Infrastructure.Cache;
using PlexAutoplay.Infrastructure.Telemetry;
using PlexAutoplay.Infrastructure;
using PlexAutoplay.Infrastructure.Persistence;
using PlexAutoplay.Infrastructure.Persistence.Repositories;
using PlexAutoplay.Infrastructure.Detection;
using PlexAutoplay.Infrastructure.PlexProxy;
using PlexAutoplay.Infrastructure.Sync;
using PlexAutoplay.Infrastructure.Security;
using PlexAutoplay.Infrastructure.Logging;
using PlexAutoplay.Infrastructure.Media;
using PlexAutoplay.Infrastructure.Notifications;
using StackExchange.Redis;

namespace PlexAutoplay.Api.Configuration;

/// <summary>
/// Registra todos os serviços da aplicação no contêiner de injeção de dependência.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static void AddApplicationServices(this WebApplicationBuilder builder)
    {
        var services = builder.Services;

        services.AddCors();
        services.AddOpenApi();
        services.AddOpenTelemetryTelemetry(builder.Configuration);

        // In-memory cache and the generic cache port (pluggable backend)
        services.AddMemoryCache();
        services.AddSingleton<ICacheService, ImageCacheService>();
        var sqliteConnectionString = Environment.GetEnvironmentVariable("SQLITE_CONNECTION_STRING") ?? "Data Source=/data/app.db";
        services.AddSingleton<IMarkerRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteMarkerRepository(sqliteConnectionString));
        services.AddSingleton<ISkipHistoryRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteSkipHistoryRepository(sqliteConnectionString));
        services.AddSingleton<IUserThemeRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteUserThemeRepository(sqliteConnectionString));
        services.AddSingleton<ILibraryRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteLibraryRepository(sqliteConnectionString));
        services.AddSingleton<ISeriesRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteSeriesRepository(sqliteConnectionString));
        services.AddSingleton<ISeriesEpisodeRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteSeriesEpisodeRepository(sqliteConnectionString));
        services.AddSingleton<IMovieRepository>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteMovieRepository(sqliteConnectionString));
        services.AddSingleton<IAppSettingsStore>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteAppSettingsStore(sqliteConnectionString));
        services.AddSingleton<UpdateAppSettingsUseCase>();

        // Credencial administrativa, setup inicial e troca de senha
        services.AddSingleton<IAuthCredentialStore>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteAuthCredentialStore(sqliteConnectionString));
        services.AddSingleton<IPasswordHasher>(new Pbkdf2PasswordHasher());
        services.AddSingleton<LoginUseCase>();
        services.AddTransient<CompleteSetupUseCase>();
        services.AddTransient<SetInitialPasswordUseCase>();
        services.AddSingleton<ChangePasswordUseCase>();
        services.AddSingleton<IPasswordResetSignal>(sp =>
        {
            var signal = new PasswordResetSignal();
            if (signal.Pending)
            {
                sp.GetRequiredService<ILogger<PasswordResetSignal>>()
                    .LogWarning(
                        "{EnvVar} está definida: redefinição de senha de uso único habilitada. " +
                        "O app entrou em modo de setup; após definir a nova senha a variável será consumida e removida do ambiente do processo.",
                        PasswordResetSignal.EnvVarName);
            }
            return signal;
        });

        // JWT token service - lê segredo do banco (gerado no primeiro start via AppSettingsSeeder)
        services.AddSingleton<JwtTokenService>(sp =>
        {
            var settingsStore = sp.GetRequiredService<IAppSettingsStore>();
            var logger = sp.GetRequiredService<ILogger<JwtTokenService>>();
            var options = sp.GetRequiredService<IOptions<RefreshTokenOptions>>();
            var settings = settingsStore.GetAsync().GetAwaiter().GetResult();
            var jwtSecret = settings.JwtSecret;
            JwtTokenService.ValidateSecret(jwtSecret); // Fail fast if secret is weak/missing
            return new JwtTokenService(jwtSecret, logger, options);
        });
        services.AddSingleton<ITokenService>(sp => sp.GetRequiredService<JwtTokenService>());

        // Plex configuration is resolved per request from the database
        services.AddTransient<PlexRequestHandler>();
        services.AddHttpClient<PlexApiClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(60); // 60s for large Plex libraries
            client.DefaultRequestHeaders.ConnectionClose = false; // Keep-alive for connection pooling
            client.MaxResponseContentBufferSize = 67_108_864; // 64 MB limit for large section episode lists
        })
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
            {
                AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
            })
            .AddHttpMessageHandler<PlexRequestHandler>();
        services.AddTransient<IPlexApiClient>(sp => sp.GetRequiredService<PlexApiClient>());

        // HttpClient for image proxy
        services.AddSingleton<IImageProxyService>(sp =>
            new ImageProxyService(
                sp.GetRequiredService<IHttpClientFactory>().CreateClient(),
                sp.GetRequiredService<IAppSettingsStore>(),
                sp.GetRequiredService<ICacheService>()));

        // PlexAutoSkip reads markers from SQLite.
        services.AddSingleton<IPlexAutoSkipService>(sp =>
            new PlexAutoSkipService(sp.GetRequiredService<IMarkerRepository>()));

        // Monitor de sessões ativas e histórico de skips (singleton, in-memory)
        services.AddSingleton<ISkipMonitor, SkipMonitor>();

        // Modern client seek strategy
        services.AddSingleton<IClientSeekStrategyProvider, PlexModernClientDetector>();

        // Use cases (application boundary)
        services.AddSingleton<LibraryScanUseCase>();
        services.AddSingleton<SaveMarkerUseCase>();
        services.AddSingleton<GetMarkersQuery>();
        services.AddSingleton<GetSeriesQuery>();
        services.AddSingleton<GetSeriesEpisodesQuery>();
        services.AddSingleton<UpdateWatchProgressCommand>();
        // Bulk insert service for atomic batch persistence
        services.AddSingleton<IBulkInsertService>(
            new SqliteBulkInsertService(sqliteConnectionString));
        services.AddTransient<CatalogSyncUseCase>(); // Kept for backward compatibility
        services.AddTransient<EpisodeMarkerSyncUseCase>(); // Kept for backward compatibility
        services.AddTransient<SynchronizationUseCase>(); // Kept for backward compatibility
        services.AddTransient<UnifiedSyncUseCase>();
        services.AddSingleton<GetThemeQuery>();
        services.AddSingleton<SaveThemeCommand>();
        services.AddSingleton<GetAutoPlayPreferenceQuery>();
        services.AddSingleton<SetAutoPlayPreferenceCommand>();

        services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
        {
            options.SerializerOptions.PropertyNameCaseInsensitive = true;
        });

        // Marker detector
        var markerConfig = builder.Configuration.GetSection("MarkerDetection");
        services.AddSingleton<IMarkerDetector>(sp =>
            new PlexAutoplay.Infrastructure.Detection.FfmpegMarkerDetector(
                introLoudnessThresholdDb: markerConfig.GetValue<double>("IntroLoudnessThresholdDb", -20.0),
                introLowConfidenceThresholdDb: markerConfig.GetValue<double>("IntroLowConfidenceThresholdDb", -30.0)));

        // Chromaprint detector — audio fingerprinting para detecção de intros por temporada
        var chromaprintConfig = builder.Configuration.GetSection(ChromaprintConfig.SectionName);
        services.AddSingleton<IChromaprintDetector>(sp =>
            new FfmpegChromaprintDetector(new ChromaprintConfig
            {
                Enabled = chromaprintConfig.GetValue<bool>("Enabled", true),
                MinIntroDurationMs = chromaprintConfig.GetValue<int>("MinIntroDurationMs", 75_000),
                MaxIntroDurationMs = chromaprintConfig.GetValue<int>("MaxIntroDurationMs", 105_000),
                MinCreditsDurationMs = chromaprintConfig.GetValue<int>("MinCreditsDurationMs", 120_000),
                MaxTimeSkipSeconds = chromaprintConfig.GetValue<int>("MaxTimeSkipSeconds", 5),
                BridgeMinRunMs = chromaprintConfig.GetValue<int>("BridgeMinRunMs", 8_000),
                BridgeMaxGapShare = chromaprintConfig.GetValue<double>("BridgeMaxGapShare", 0.5),
                MaxFingerprintPointDifferences = chromaprintConfig.GetValue<int>("MaxFingerprintPointDifferences", 4),
                InvertedIndexShift = chromaprintConfig.GetValue<int>("InvertedIndexShift", 100),
                MaxCreditsJoinDurationSeconds = chromaprintConfig.GetValue<int>("MaxCreditsJoinDurationSeconds", 300),
            }));

        // Black frame detector — keyframe analysis para detecção de credits (roll credits)
        var blackFrameConfig = builder.Configuration.GetSection(BlackFrameConfig.SectionName);
        services.AddSingleton<IBlackFrameDetector>(sp =>
            new FfmpegBlackFrameDetector(new BlackFrameConfig
            {
                Enabled = blackFrameConfig.GetValue<bool>("Enabled", true),
                BlackFrameThreshold = blackFrameConfig.GetValue<int>("BlackFrameThreshold", 28),
                BlackFrameMinimumPercentage = blackFrameConfig.GetValue<int>("BlackFrameMinimumPercentage", 98),
                MinCreditsDurationMs = blackFrameConfig.GetValue<int>("MinCreditsDurationMs", 120_000),
                MaximumRunGapSeconds = blackFrameConfig.GetValue<int>("MaximumRunGapSeconds", 20),
                MaximumCreditsDurationMs = blackFrameConfig.GetValue<int>("MaximumCreditsDurationMs", 600_000),
                TextContrastMinimum = blackFrameConfig.GetValue<int>("TextContrastMinimum", 200),
                BackgroundSpreadMaximum = blackFrameConfig.GetValue<int>("BackgroundSpreadMaximum", 30),
                RollSaturationMaximum = blackFrameConfig.GetValue<int>("RollSaturationMaximum", 15),
                BlackLevelTolerance = blackFrameConfig.GetValue<int>("BlackLevelTolerance", 5),
                CutStartPageDifferenceMinimum = blackFrameConfig.GetValue<int>("CutStartPageDifferenceMinimum", 500),
                CutStartCutShare = blackFrameConfig.GetValue<double>("CutStartCutShare", 0.5),
                LimitedRangeBlack = blackFrameConfig.GetValue<int>("LimitedRangeBlack", 16),
            }));

        // Marker file cache — avoids unnecessary ffprobe for unchanged files
        services.AddSingleton<IMarkerFileCache>(
            new PlexAutoplay.Infrastructure.Persistence.Repositories.SqliteMarkerFileCache(sqliteConnectionString));

        // Chromaprint detection service — pairwise comparison for season-wide intro detection
        services.AddSingleton<IChromaprintDetectionService, ChromaprintDetectionService>();

        // Black frame detection service — credits analysis
        services.AddSingleton<IBlackFrameDetectionService, BlackFrameDetectionService>();

        // Marker detection service — updated to use new detectors
        services.AddTransient<IMarkerDetectionService, MarkerDetectionService>();

        // Scan persistence (SQLite)
        services.AddSingleton<IScanJobRepository>(sp =>
            new SqliteScanJobRepository(sqliteConnectionString));
        services.AddSingleton<IScanJobLogStore>(sp =>
            new SqliteScanJobLogStore(sqliteConnectionString));
        services.AddSingleton<ISyncTraceEntryStore>(sp =>
            new SqliteSyncTraceEntryRepository(sqliteConnectionString));

        // Limpeza automática de logs antigos (executa no startup e a cada 24h)
        services.AddHostedService<LogCleanupBackgroundService>();

        // Cancelamento sob demanda do sync em execução (POST /api/sync/cancel)
        services.AddSingleton<SyncCancellationManager>();

        // Sincronização periódica unificada (catálogo → marcadores) em um único intervalo
        services.AddHostedService<SynchronizationBackgroundService>();

        // Filesystem-aware sync use case (filesystem-first synchronization)
        services.AddTransient<FileSystemAwareSyncUseCase>();
        services.AddTransient<ISyncRunner, FileSystemAwareSyncUseCase>();

        // Library location resolver (MediaRoot → Plex library mapping)
        services.AddSingleton<LibraryLocationResolver>();

        // Episode catalog resolver (caminho local → episódio no catálogo do Plex,
        // com espera limitada até o scanner incremental reconhecer arquivos novos)
        services.AddTransient<EpisodeCatalogResolver>();

        // FileSystemWatcher service (real-time file change detection)
        services.AddHostedService<MediaFileWatcherService>();

        // Plex WebSocket notification listener (real-time sync via WebSocket/SSE)
        services.AddHostedService<PlexWebSocketListener>();

        // Auto-skip de intro/créditos (poll a cada 2s, monitora sessões + registra skips)
        services.AddHostedService<PlexAutoSkipBackgroundService>();

        // Process information service
        services.AddSingleton<IProcessInfoService, PlexAutoplay.Infrastructure.Platform.ProcessInfoService>();

        // Local media path resolver (probes the filesystem)
        services.AddSingleton<IPathResolver, PlexAutoplay.Infrastructure.Platform.PathResolver>();

        // Security services
        services.AddSingleton<IRefreshTokenRepository>(sp =>
            new SqliteRefreshTokenRepository(sqliteConnectionString));
        services.AddSingleton<IRefreshTokenService, RefreshTokenService>();
        services.AddSingleton<IRateLimitPolicyProvider, RateLimitPolicyProvider>();
        services.AddSingleton<IPlexUrlValidator, PlexUrlValidator>();
        services.AddSingleton<ISecurityEventLogger, SerilogSecurityEventLogger>();
        services.AddSingleton<IFileSystemAuthorizationService, FileSystemAuthorizationService>();
        services.AddSingleton<IFailedLoginTracker, InMemoryFailedLoginTracker>();
        services.AddHttpClient<IHaveIBeenPwnedClient, HaveIBeenPwnedClient>();
        services.AddMemoryCache();
        services.AddSingleton<IPasswordHistoryRepository>(sp =>
            new SqlitePasswordHistoryRepository(sqliteConnectionString));

        // Rate limiting configuration
        services.Configure<RateLimitOptions>(builder.Configuration.GetSection(RateLimitOptions.SectionName));
        services.Configure<PlexUrlValidatorOptions>(builder.Configuration.GetSection(PlexUrlValidatorOptions.SectionName));
        // PLEX_ALLOWED_HOSTS é comma-separated (ex.: "plex.lan,*.plex.direct").
        // Parse explícito: o binder de configuração não divide string simples
        // em List<string>, então a var da seção sozinha não chegaria aqui.
        var allowedHostsEnv = Environment.GetEnvironmentVariable(PlexUrlValidatorOptions.AllowedHostsEnvVar);
        if (!string.IsNullOrWhiteSpace(allowedHostsEnv))
        {
            var allowedHosts = allowedHostsEnv
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .ToList();
            services.PostConfigure<PlexUrlValidatorOptions>(o => o.AllowedHosts = allowedHosts);
        }

        // Security configuration
        services.Configure<RefreshTokenOptions>(builder.Configuration.GetSection(RefreshTokenOptions.SectionName));
        services.Configure<PasswordPolicyOptions>(builder.Configuration.GetSection(PasswordPolicyOptions.SectionName));
        services.Configure<CspOptions>(builder.Configuration.GetSection(CspOptions.SectionName));

        // Sync event store configuration (Redis or InMemory fallback)
        services.Configure<RedisOptions>(builder.Configuration.GetSection("Redis"));
        services.Configure<SyncOptions>(builder.Configuration.GetSection("Sync"));

        // Sync infrastructure services
        services.AddSingleton<ISyncEventStore>(sp =>
        {
            var redisOptions = sp.GetRequiredService<IOptionsMonitor<RedisOptions>>().CurrentValue;
            if (!string.IsNullOrEmpty(redisOptions.ConnectionString))
            {
                var redis = sp.GetRequiredService<IConnectionMultiplexer>();
                return new RedisSyncEventStore(redis, sp.GetRequiredService<IConfiguration>());
            }
            return new InMemorySyncEventStore();
        });
        services.AddSingleton<IEventStoreHealthCheck>(sp =>
        {
            var redisOptions = sp.GetRequiredService<IOptionsMonitor<RedisOptions>>().CurrentValue;
            if (!string.IsNullOrEmpty(redisOptions.ConnectionString))
            {
                var redis = sp.GetRequiredService<IConnectionMultiplexer>();
                return new RedisSyncEventStore(redis, sp.GetRequiredService<IConfiguration>());
            }
            return new InMemorySyncEventStore();
        });
        services.AddSingleton<ISyncEventProcessor, SyncEventProcessor>();
        services.AddSingleton(sp =>
            new DynamicFallbackEventStore(
                sp.GetRequiredService<ISyncEventStore>(),
                new InMemorySyncEventStore(),
                sp.GetRequiredService<IEventStoreHealthCheck>()));
        services.AddSingleton<ISyncRequestFactory, SyncRequestFactory>();
        services.AddSingleton<SyncTriggerGateway>();

        // Background service for sync event processing
        services.AddHostedService<DbSyncWorker>();

        // Background service for refresh token cleanup
        services.AddHostedService<RefreshTokenCleanupBackgroundService>();

        // Notification/Alert store (in-memory, volatile)
        services.AddSingleton<INotificationStore, InMemoryNotificationStore>();
    }
}
