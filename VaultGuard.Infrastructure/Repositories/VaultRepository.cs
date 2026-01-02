using Microsoft.EntityFrameworkCore;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Data;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// Vault repository implementation.
/// </summary>
public class VaultRepository : Repository<Vault>, IVaultRepository
{
    public VaultRepository(VaultGuardDbContext context) : base(context)
    {
    }

    public async Task<Vault?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .FirstOrDefaultAsync(v => v.UserId == userId, cancellationToken);
    }

    public async Task<Vault?> GetWithItemsAsync(Guid vaultId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(v => v.Items)
            .FirstOrDefaultAsync(v => v.Id == vaultId, cancellationToken);
    }

    public async Task<Vault?> GetFullVaultAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await DbSet
            .Include(v => v.Items)
            .Include(v => v.Folders)
            .AsSplitQuery() // Prevents N+1 query by using separate queries for collections
            .FirstOrDefaultAsync(v => v.UserId == userId, cancellationToken);
    }

    public async Task<Vault?> GetFullVaultPaginatedAsync(
        Guid userId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var vault = await DbSet
            .FirstOrDefaultAsync(v => v.UserId == userId, cancellationToken);

        if (vault == null)
            return null;

        // Load items with pagination
        await DbSet
            .Where(v => v.Id == vault.Id)
            .SelectMany(v => v.Items
                .OrderBy(i => i.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize))
            .LoadAsync(cancellationToken);

        // Load all folders (typically smaller dataset)
        await DbSet
            .Where(v => v.Id == vault.Id)
            .SelectMany(v => v.Folders)
            .LoadAsync(cancellationToken);

        return vault;
    }

    public async Task UpdateLastAccessedAsync(Guid vaultId, CancellationToken cancellationToken = default)
    {
        await DbSet
            .Where(v => v.Id == vaultId)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.LastAccessedAt, DateTime.UtcNow), cancellationToken);
    }
}
