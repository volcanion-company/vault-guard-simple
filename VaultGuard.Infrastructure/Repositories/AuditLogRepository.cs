using Microsoft.EntityFrameworkCore;
using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;
using VaultGuard.Infrastructure.Data;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// AuditLog repository implementation.
/// </summary>
public class AuditLogRepository : Repository<AuditLog>, IAuditLogRepository
{
    public AuditLogRepository(VaultGuardDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<AuditLog>> GetByUserIdAsync(
        Guid userId, 
        int page = 1, 
        int pageSize = 50, 
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<AuditLog>> GetByEventTypeAsync(
        AuditEventType eventType, 
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int page = 1, 
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.Where(a => a.EventType == eventType);

        if (fromDate.HasValue)
            query = query.Where(a => a.CreatedAt >= fromDate.Value);

        if (toDate.HasValue)
            query = query.Where(a => a.CreatedAt <= toDate.Value);

        return await query
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<AuditLog>> GetByCorrelationIdAsync(
        string correlationId, 
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(a => a.CorrelationId == correlationId)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<AuditLog>> GetRecentSecurityEventsAsync(
        Guid userId,
        int count = 10, 
        CancellationToken cancellationToken = default)
    {
        var securityEventTypes = new[]
        {
            AuditEventType.UserLoginFailed,
            AuditEventType.UserLockedOut,
            AuditEventType.SuspiciousActivity,
            AuditEventType.UnauthorizedAccess,
            AuditEventType.TwoFactorFailed,
            AuditEventType.InvalidToken,
            AuditEventType.RateLimitExceeded
        };

        return await DbSet
            .Where(a => a.UserId == userId && securityEventTypes.Contains(a.EventType))
            .OrderByDescending(a => a.CreatedAt)
            .Take(count)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<AuditLog>> GetByEntityAsync(
        string entityType, 
        Guid entityId,
        int page = 1, 
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}
