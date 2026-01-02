using VaultGuard.Domain.Enums;

namespace VaultGuard.Services.Audit;

/// <summary>
/// Interface for audit logging service.
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Logs an audit entry.
    /// </summary>
    Task LogAsync(AuditEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Logs an audit entry with correlation ID from current context.
    /// </summary>
    Task LogWithCorrelationAsync(AuditEntry entry, CancellationToken cancellationToken = default);
}

/// <summary>
/// Audit entry for logging.
/// </summary>
public record AuditEntry
{
    public Guid? UserId { get; init; }
    public required AuditEventType EventType { get; init; }
    public required string EntityType { get; init; }
    public Guid? EntityId { get; init; }
    public string? IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? CorrelationId { get; init; }
    public required bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public object? Details { get; init; }
    public string? DeviceFingerprint { get; init; }
}
