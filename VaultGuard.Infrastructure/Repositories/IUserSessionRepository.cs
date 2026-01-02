using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// UserSession-specific repository interface.
/// </summary>
public interface IUserSessionRepository : IRepository<UserSession>
{
    /// <summary>
    /// Gets active sessions for a user.
    /// </summary>
    Task<IEnumerable<UserSession>> GetActiveSessionsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a session by refresh token hash.
    /// </summary>
    Task<UserSession?> GetByRefreshTokenHashAsync(byte[] tokenHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes all sessions for a user except the current one.
    /// </summary>
    Task RevokeAllSessionsExceptAsync(Guid userId, Guid currentSessionId, string reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Revokes all sessions for a user.
    /// </summary>
    Task RevokeAllSessionsAsync(Guid userId, string reason, CancellationToken cancellationToken = default, bool exceptCurrentSession = false);

    /// <summary>
    /// Cleans up expired sessions.
    /// </summary>
    Task<int> CleanupExpiredSessionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates session last activity.
    /// </summary>
    Task UpdateLastActivityAsync(Guid sessionId, CancellationToken cancellationToken = default);
}
