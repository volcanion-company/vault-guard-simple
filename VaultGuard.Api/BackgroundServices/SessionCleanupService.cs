using VaultGuard.Infrastructure.Repositories;

namespace VaultGuard.Api.BackgroundServices;

/// <summary>
/// Background service to periodically cleanup expired sessions.
/// </summary>
public class SessionCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SessionCleanupService> _logger;
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);

    public SessionCleanupService(
        IServiceProvider serviceProvider,
        ILogger<SessionCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Session Cleanup Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(_cleanupInterval, stoppingToken);

                _logger.LogInformation("Starting session cleanup...");

                using var scope = _serviceProvider.CreateScope();
                var sessionRepository = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();

                var deletedCount = await sessionRepository.CleanupExpiredSessionsAsync(stoppingToken);

                _logger.LogInformation(
                    "Session cleanup completed. Deleted {Count} expired sessions.", 
                    deletedCount);
            }
            catch (OperationCanceledException)
            {
                // Normal during shutdown
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during session cleanup");
                // Continue running despite errors
            }
        }

        _logger.LogInformation("Session Cleanup Service stopped");
    }
}
