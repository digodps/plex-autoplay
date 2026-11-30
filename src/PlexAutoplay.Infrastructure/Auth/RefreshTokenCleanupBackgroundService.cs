namespace PlexAutoplay.Infrastructure.Auth;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PlexAutoplay.Application;

/// <summary>
/// Background service to periodically clean up expired refresh tokens.
/// </summary>
public class RefreshTokenCleanupBackgroundService : BackgroundService
{
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly ILogger<RefreshTokenCleanupBackgroundService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromHours(6);

    public RefreshTokenCleanupBackgroundService(IRefreshTokenService refreshTokenService, ILogger<RefreshTokenCleanupBackgroundService> logger)
    {
        _refreshTokenService = refreshTokenService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Refresh token cleanup service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_interval, stoppingToken);
                if (stoppingToken.IsCancellationRequested) break;

                await _refreshTokenService.CleanupExpiredAsync();
                _logger.LogDebug("Refresh token cleanup completed");
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during refresh token cleanup");
            }
        }

        _logger.LogInformation("Refresh token cleanup service stopped");
    }
}