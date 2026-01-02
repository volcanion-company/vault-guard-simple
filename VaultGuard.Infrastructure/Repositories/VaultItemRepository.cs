using Microsoft.EntityFrameworkCore;
using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;
using VaultGuard.Infrastructure.Data;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// VaultItem repository implementation.
/// </summary>
public class VaultItemRepository : Repository<VaultItem>, IVaultItemRepository
{
    public VaultItemRepository(VaultGuardDbContext context) : base(context)
    {
    }

    public async Task<IEnumerable<VaultItem>> GetByVaultIdAsync(Guid vaultId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(i => i.VaultId == vaultId)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<VaultItem>> GetByTypeAsync(Guid vaultId, VaultItemType itemType, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(i => i.VaultId == vaultId && i.ItemType == itemType)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<VaultItem>> GetFavoritesAsync(Guid vaultId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(i => i.VaultId == vaultId && i.IsFavorite)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<VaultItem>> GetByFolderIdAsync(Guid vaultId, Guid? folderId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(i => i.VaultId == vaultId && i.FolderId == folderId)
            .OrderBy(i => i.SortOrder)
            .ThenBy(i => i.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<VaultItem?> GetWithHistoryAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(i => i.History.OrderByDescending(h => h.ArchivedAt))
            .FirstOrDefaultAsync(i => i.Id == itemId, cancellationToken);
    }

    public async Task<IEnumerable<VaultItem>> GetModifiedSinceVersionAsync(Guid vaultId, long sinceVersion, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Where(i => i.VaultId == vaultId && i.Version > sinceVersion)
            .ToListAsync(cancellationToken);
    }
}
