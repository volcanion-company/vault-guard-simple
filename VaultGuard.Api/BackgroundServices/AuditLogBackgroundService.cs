using System.Threading.Channels;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Repositories;
using VaultGuard.Infrastructure.UnitOfWork;

namespace VaultGuard.Api.BackgroundServices;

/// <summary>
/// Background service for processing audit log writes asynchronously.
/// Uses a Channel-based queue to prevent audit writes from blocking main operations.
/// </summary>
public class AuditLogBackgroundService : BackgroundService
{
    private readonly Channel<AuditLog> _auditChannel;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AuditLogBackgroundService> _logger;

    public AuditLogBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<AuditLogBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        
        // Create bounded channel with capacity of 1000 audit events
        // If full, oldest events will be dropped (BoundedChannelFullMode.DropOldest)
        _auditChannel = Channel.CreateBounded<AuditLog>(new BoundedChannelOptions(1000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });
    }

    /// <summary>
    /// Gets the channel writer for enqueueing audit events.
    /// </summary>
    public ChannelWriter<AuditLog> Writer => _auditChannel.Writer;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Audit Log Background Service started");

        await foreach (var auditLog in _auditChannel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var auditRepository = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

                await auditRepository.AddAsync(auditLog, stoppingToken);
                await unitOfWork.SaveChangesAsync(stoppingToken);

                _logger.LogDebug(
                    "Audit log written: EventType={EventType}, UserId={UserId}, Success={Success}",
                    auditLog.EventType,
                    auditLog.UserId,
                    auditLog.Success);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error writing audit log: EventType={EventType}, UserId={UserId}",
                    auditLog.EventType,
                    auditLog.UserId);
                // Continue processing other events even if one fails
            }
        }

        _logger.LogInformation("Audit Log Background Service stopped");
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Audit Log Background Service is stopping, completing remaining writes...");
        
        // Signal no more writes
        _auditChannel.Writer.Complete();
        
        await base.StopAsync(cancellationToken);
        
        _logger.LogInformation("Audit Log Background Service stopped gracefully");
    }
}
