using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// Vault-specific repository interface.
/// </summary>
public interface IVaultRepository : IRepository<Vault>
{
    /// <summary>
    /// Gets the vault for a specific user.
    /// </summary>
    Task<Vault?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the vault with all items for sync.
    /// </summary>
    Task<Vault?> GetWithItemsAsync(Guid vaultId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the vault with all items and folders.
    /// </summary>
    Task<Vault?> GetFullVaultAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the vault with paginated items and folders.
    /// </summary>
    Task<Vault?> GetFullVaultPaginatedAsync(
        Guid userId, 
        int pageNumber, 
        int pageSize, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the vault's last accessed timestamp.
    /// </summary>
    Task UpdateLastAccessedAsync(Guid vaultId, CancellationToken cancellationToken = default);
}
