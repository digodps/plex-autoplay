namespace PlexAutoplay.Tests;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using PlexAutoplay.Application;
using PlexAutoplay.Application.UseCases;
using PlexAutoplay.Domain.Events;
using PlexAutoplay.Domain.Ports;
using PlexAutoplay.Infrastructure.Sync;

public class SyncEventProcessorTests
{
    private SyncEvent CreateTestEvent(int? retryCount = null, string? jobId = null)
        => new SyncEvent(
            EventId: "evt-test-1",
            Type: SyncEventType.LibrarySync,
            LibraryKey: "library-1",
            SeriesKey: null,
            EpisodeKey: null,
            ScanForce: null,
            Trigger: "test",
            EnqueuedAt: DateTime.UtcNow,
            RetryCount: retryCount,
            JobId: jobId);

    private SyncEventProcessor CreateSut(
        Mock<ISyncEventStore>? eventStore = null,
        Mock<IAppSettingsStore>? settings = null,
        Mock<ISyncRunner>? syncRunner = null,
        Mock<ISyncRequestFactory>? requestFactory = null,
        Mock<IScanJobRepository>? scanJobs = null,
        int? maxRetries = null,
        Mock<ILogger<SyncEventProcessor>>? logger = null)
    {
        eventStore ??= new Mock<ISyncEventStore>();
        settings ??= new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);
        syncRunner ??= new Mock<ISyncRunner>();
        requestFactory ??= new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));
        scanJobs ??= new Mock<IScanJobRepository>();
        maxRetries ??= 3;
        var loggerMock = logger ?? new Mock<ILogger<SyncEventProcessor>>();

        // Setup configuration: GetValue uses GetSection(key).Value internally
        var sectionMock = new Mock<IConfigurationSection>();
        sectionMock.Setup(s => s.Value).Returns(maxRetries.Value.ToString());
        var configMock = new Mock<IConfigurationRoot>();
        configMock.Setup(c => c.GetSection("SyncEventMaxRetries")).Returns(sectionMock.Object);

        return new SyncEventProcessor(
            loggerMock.Object,
            eventStore.Object,
            settings.Object,
            syncRunner.Object,
            requestFactory.Object,
            scanJobs.Object,
            configMock.Object);
    }

    [Fact]
    public async Task ProcessAsync_ValidEvent_CallsSyncRunnerRunAsync()
    {
        var eventStore = new Mock<ISyncEventStore>();
        var eventToProcess = CreateTestEvent(retryCount: 0);
        var syncRunner = new Mock<ISyncRunner>();
        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory);

        await sut.ProcessAsync(eventToProcess);

        syncRunner.Verify(
            x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()),
            Times.Once());

        eventStore.Verify(x => x.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task ProcessAsync_ValidEventWithNullRetryCount_CallsSyncRunnerRunAsync()
    {
        var eventStore = new Mock<ISyncEventStore>();
        var eventToProcess = CreateTestEvent(retryCount: null);
        var syncRunner = new Mock<ISyncRunner>();
        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory);

        await sut.ProcessAsync(eventToProcess);

        syncRunner.Verify(
            x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()),
            Times.Once());
    }

    [Fact]
    public async Task ProcessAsync_RetryCountLessThanMax_PushesBackWithIncrementedRetryCount()
    {
        var eventStore = new Mock<ISyncEventStore>();
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);
        var syncRunner = new Mock<ISyncRunner>();
        syncRunner.Setup(x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()))
            .ThrowsAsync(new InvalidOperationException("Simulated processing failure"));

        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory,
            maxRetries: 3);

        var originalEvent = CreateTestEvent(retryCount: 1, jobId: "job-1");
        await sut.ProcessAsync(originalEvent);

        eventStore.Verify(
            x => x.PushAsync(
                It.Is<SyncEvent>(e => e.EventId == originalEvent.EventId && e.RetryCount == 2),
                It.IsAny<CancellationToken>()),
            Times.Once());
    }

    [Fact]
    public async Task ProcessAsync_RetryCountGteMax_CallsHandlePermanentFailureAsync()
    {
        var eventStore = new Mock<ISyncEventStore>();
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);
        var syncRunner = new Mock<ISyncRunner>();
        syncRunner.Setup(x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()))
            .ThrowsAsync(new InvalidOperationException("Simulated processing failure"));

        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));

        var scanJobs = new Mock<IScanJobRepository>();
        var testJob = new ScanJob { JobId = "job-1", Status = "running" };
        scanJobs.Setup(j => j.GetAsync("job-1")).ReturnsAsync(testJob);

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory,
            scanJobs: scanJobs,
            maxRetries: 3);

        var originalEvent = CreateTestEvent(retryCount: 3, jobId: "job-1");
        await sut.ProcessAsync(originalEvent);

        scanJobs.Verify(x => x.GetAsync("job-1"), Times.Once());
        scanJobs.Verify(
            x => x.UpdateAsync(
                It.Is<ScanJob>(j => j.Status == "failed" && j.ErrorMessage != null &&
                    j.ErrorMessage.Contains("Processing failed after 3 retries"))),
            Times.Once());

        eventStore.Verify(x => x.PushAsync(It.IsAny<SyncEvent>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task ProcessAsync_Exception_WithRetryCountIncremented_PushesBack()
    {
        var eventStore = new Mock<ISyncEventStore>();
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);
        var syncRunner = new Mock<ISyncRunner>();
        syncRunner.Setup(x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()))
            .ThrowsAsync(new TimeoutException("Simulated timeout"));

        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));

        var logger = new Mock<ILogger<SyncEventProcessor>>();

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory,
            logger: logger,
            maxRetries: 5);

        var originalEvent = CreateTestEvent(retryCount: 0, jobId: "job-2");
        await sut.ProcessAsync(originalEvent);

        eventStore.Verify(
            x => x.PushAsync(
                It.Is<SyncEvent>(e => e.EventId == originalEvent.EventId && e.RetryCount == 1),
                It.IsAny<CancellationToken>()),
            Times.Once());

        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains("Erro ao processar evento")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once());
    }

    [Fact]
    public async Task ProcessAsync_PermanentFailure_LogsError()
    {
        var logger = new Mock<ILogger<SyncEventProcessor>>();
        var eventStore = new Mock<ISyncEventStore>();
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);
        var syncRunner = new Mock<ISyncRunner>();
        syncRunner.Setup(x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()))
            .ThrowsAsync(new InvalidOperationException("Simulated permanent failure"));

        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory,
            logger: logger,
            maxRetries: 3);

        var originalEvent = CreateTestEvent(retryCount: 3, jobId: "job-3");
        await sut.ProcessAsync(originalEvent);

        logger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((o, t) => o.ToString()!.Contains("falhou após 3 tentativas")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once());
    }

    [Fact]
    public async Task ProcessAsync_PermanentFailure_SkipsScanJob_WhenJobIdEmpty()
    {
        var eventStore = new Mock<ISyncEventStore>();
        var settings = new Mock<IAppSettingsStore>();
        settings.Setup(s => s.GetAsync()).ReturnsAsync(AppSettingsSnapshot.Defaults);
        var syncRunner = new Mock<ISyncRunner>();
        syncRunner.Setup(x => x.RunAsync(
                It.IsAny<FileSystemAwareSyncUseCase.SyncRequest>(),
                It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<string?>(),
                It.IsAny<FileSystemAwareSyncUseCase.ScanForceMode>()))
            .ThrowsAsync(new InvalidOperationException("Simulated failure"));

        var requestFactory = new Mock<ISyncRequestFactory>();
        requestFactory.Setup(f => f.Create(It.IsAny<SyncEvent>()))
            .Returns((SyncEvent e) => new FileSystemAwareSyncUseCase.SyncRequest(
                e.Type.ToSyncMode(), e.LibraryKey, e.SeriesKey, e.EpisodeKey));

        var scanJobs = new Mock<IScanJobRepository>();

        var sut = CreateSut(
            eventStore: eventStore,
            settings: settings,
            syncRunner: syncRunner,
            requestFactory: requestFactory,
            scanJobs: scanJobs,
            maxRetries: 3);

        var originalEvent = CreateTestEvent(retryCount: 3, jobId: null);
        await sut.ProcessAsync(originalEvent);

        scanJobs.Verify(x => x.GetAsync(It.IsAny<string>()), Times.Never());
        scanJobs.Verify(x => x.UpdateAsync(It.IsAny<ScanJob>()), Times.Never());
    }
}
