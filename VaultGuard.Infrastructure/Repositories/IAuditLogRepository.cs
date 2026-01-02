using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// AuditLog-specific repository interface.
/// </summary>
public interface IAuditLogRepository : IRepository<AuditLog>
{
    /// <summary>
    /// Gets audit logs for a specific user with pagination.
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByUserIdAsync(
        Guid userId, 
        int page = 1, 
        int pageSize = 50, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets audit logs by event type.
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByEventTypeAsync(
        AuditEventType eventType, 
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1, 
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets audit logs by correlation ID.
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByCorrelationIdAsync(
        string correlationId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets recent security events (failed logins, suspicious activity).
    /// </summary>
    Task<IEnumerable<AuditLog>> GetRecentSecurityEventsAsync(
        Guid userId,
        int count = 10, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets audit logs for a specific entity.
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByEntityAsync(
        string entityType, 
        Guid entityId,
        int page = 1, 
        int pageSize = 50,
        CancellationToken cancellationToken = default);
}
