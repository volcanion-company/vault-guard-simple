using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Repositories;
using VaultGuard.Infrastructure.UnitOfWork;

namespace VaultGuard.Services.Audit;

/// <summary>
/// Implementation of audit logging service.
/// </summary>
public class AuditService : IAuditService
{
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<AuditService> _logger;
    private readonly ICorrelationIdAccessor _correlationIdAccessor;
    private readonly ChannelWriter<AuditLog>? _auditWriter;

    public AuditService(
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        ILogger<AuditService> logger,
        ICorrelationIdAccessor correlationIdAccessor,
        ChannelWriter<AuditLog>? auditWriter = null)
    {
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
        _correlationIdAccessor = correlationIdAccessor;
        _auditWriter = auditWriter;
    }

    public async Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        try
        {
            var auditLog = new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = entry.UserId,
                EventType = entry.EventType,
                EntityType = entry.EntityType,
                EntityId = entry.EntityId,
                IpAddress = entry.IpAddress,
                UserAgent = entry.UserAgent,
                CorrelationId = entry.CorrelationId,
                Success = entry.Success,
                ErrorMessage = entry.ErrorMessage,
                DeviceFingerprint = entry.DeviceFingerprint,
                Details = entry.Details != null 
                    ? JsonSerializer.Serialize(entry.Details, new JsonSerializerOptions 
                    { 
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
                    }) 
                    : null
            };

            // Try background queue first, fallback to direct write for critical events
            if (_auditWriter != null && _auditWriter.TryWrite(auditLog))
            {
                _logger.LogDebug("Queued audit log for background processing: {EventType}", entry.EventType);
            }
            else
            {
                // Fallback: write synchronously if background queue is unavailable or full
                _logger.LogWarning("Background audit queue unavailable/full, writing synchronously");
                await _auditLogRepository.AddAsync(auditLog, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "Audit: {EventType} for {EntityType} ({EntityId}) by User {UserId} - Success: {Success}",
                entry.EventType, entry.EntityType, entry.EntityId, entry.UserId, entry.Success);
        }
        catch (Exception ex)
        {
            // Don't let audit failures break the main flow
            _logger.LogError(ex, 
                "Failed to write audit log for event {EventType}", 
                entry.EventType);
        }
    }

    public async Task LogWithCorrelationAsync(AuditEntry entry, CancellationToken cancellationToken = default)
    {
        var entryWithCorrelation = entry with 
        { 
            CorrelationId = entry.CorrelationId ?? _correlationIdAccessor.CorrelationId 
        };

        await LogAsync(entryWithCorrelation, cancellationToken);
    }
}

/// <summary>
/// Interface for accessing correlation ID from the current context.
/// </summary>
public interface ICorrelationIdAccessor
{
    string? CorrelationId { get; set; }
}

/// <summary>
/// Default implementation of correlation ID accessor.
/// </summary>
public class CorrelationIdAccessor : ICorrelationIdAccessor
{
    private static readonly AsyncLocal<string?> _correlationId = new();

    public string? CorrelationId
    {
        get => _correlationId.Value;
        set => _correlationId.Value = value;
    }
}
