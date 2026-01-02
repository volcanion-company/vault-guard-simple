namespace VaultGuard.Domain.Entities;

/// <summary>
/// Represents a user's vault - the container for all encrypted credentials.
/// Each user has exactly one vault.
/// </summary>
public class Vault : BaseEntity
{
    /// <summary>
    /// Reference to the vault owner.
    /// </summary>
    public Guid UserId { get; set; }
    public User? User { get; set; }

    /// <summary>
    /// Display name for the vault.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Optional encrypted description of the vault.
    /// </summary>
    public byte[]? EncryptedDescription { get; set; }

    /// <summary>
    /// Nonce/IV used for vault description encryption.
    /// </summary>
    public byte[]? DescriptionNonce { get; set; }

    /// <summary>
    /// Version number for optimistic concurrency and sync.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// Last time the vault was synced/accessed.
    /// </summary>
    public DateTime LastAccessedAt { get; set; }

    /// <summary>
    /// Collection of vault items (encrypted credentials).
    /// </summary>
    public ICollection<VaultItem> Items { get; set; } = new List<VaultItem>();

    /// <summary>
    /// Collection of folders for organizing vault items.
    /// </summary>
    public ICollection<VaultFolder> Folders { get; set; } = new List<VaultFolder>();
}
