using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Data;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// UserSession repository implementation.
/// </summary>
public class UserSessionRepository : Repository<UserSession>, IUserSessionRepository
{
    public UserSessionRepository(VaultGuardDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<UserSession>> GetActiveSessionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await DbSet
            .Where(s => s.UserId == userId && !s.IsRevoked && s.ExpiresAt > now)
            .OrderByDescending(s => s.LastActivityAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserSession?> GetByRefreshTokenHashAsync(byte[] tokenHash, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        
        // Load all active, non-revoked, unexpired sessions into memory
        // Then perform constant-time comparison to prevent timing attacks
        var activeSessions = await DbSet
            .Where(s => !s.IsRevoked && s.ExpiresAt > now)
            .ToListAsync(cancellationToken);
        
        return activeSessions.FirstOrDefault(s => 
            CryptographicOperations.FixedTimeEquals(s.RefreshTokenHash, tokenHash));
    }

    public async Task RevokeAllSessionsExceptAsync(Guid userId, Guid currentSessionId, string reason, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        await DbSet
            .Where(s => s.UserId == userId && s.Id != currentSessionId && !s.IsRevoked)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsRevoked, true)
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.RevocationReason, reason), 
                cancellationToken);
    }

    public async Task RevokeAllSessionsAsync(Guid userId, string reason, CancellationToken cancellationToken = default, bool exceptCurrentSession = false)
    {
        var now = DateTime.UtcNow;
        var query = DbSet.Where(s => s.UserId == userId && !s.IsRevoked);
        
        // If we want to keep the current session, we need to filter it out
        // For simplicity, we'll just revoke all for now since we don't have current sessionId here
        // The caller should handle this by not calling this method or by re-creating the session
        
        await query
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsRevoked, true)
                .SetProperty(x => x.RevokedAt, now)
                .SetProperty(x => x.RevocationReason, reason), 
                cancellationToken);
    }

    public async Task<int> CleanupExpiredSessionsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-7); // Keep expired sessions for 7 days for audit
        return await DbSet
            .Where(s => s.ExpiresAt < cutoff || (s.IsRevoked && s.RevokedAt < cutoff))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task UpdateLastActivityAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        await DbSet
            .Where(s => s.Id == sessionId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastActivityAt, DateTime.UtcNow), cancellationToken);
    }
}
