using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// VaultItem-specific repository interface.
/// </summary>
public interface IVaultItemRepository : IRepository<VaultItem>
{
    /// <summary>
    /// Gets all items in a vault.
    /// </summary>
    Task<IEnumerable<VaultItem>> GetByVaultIdAsync(Guid vaultId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets items by type in a vault.
    /// </summary>
    Task<IEnumerable<VaultItem>> GetByTypeAsync(Guid vaultId, VaultItemType itemType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets favorite items in a vault.
    /// </summary>
    Task<IEnumerable<VaultItem>> GetFavoritesAsync(Guid vaultId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets items in a specific folder.
    /// </summary>
    Task<IEnumerable<VaultItem>> GetByFolderIdAsync(Guid vaultId, Guid? folderId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets an item with its history.
    /// </summary>
    Task<VaultItem?> GetWithHistoryAsync(Guid itemId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets items modified since a specific version.
    /// </summary>
    Task<IEnumerable<VaultItem>> GetModifiedSinceVersionAsync(Guid vaultId, long sinceVersion, CancellationToken cancellationToken = default);
}
