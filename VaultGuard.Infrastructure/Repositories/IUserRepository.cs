using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// User-specific repository interface with additional query methods.
/// </summary>
public interface IUserRepository : IRepository<User>
{
    /// <summary>
    /// Gets a user by email address.
    /// </summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a user with their vault.
    /// </summary>
    Task<User?> GetWithVaultAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if an email is already registered.
    /// </summary>
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets user by password reset token.
    /// </summary>
    Task<User?> GetByPasswordResetTokenAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets user by email verification token.
    /// </summary>
    Task<User?> GetByEmailVerificationTokenAsync(string token, CancellationToken cancellationToken = default);
}
