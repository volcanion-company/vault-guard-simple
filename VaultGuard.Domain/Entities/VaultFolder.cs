namespace VaultGuard.Domain.Entities;

/// <summary>
/// Folders for organizing vault items.
/// </summary>
public class VaultFolder : BaseEntity
{
    /// <summary>
    /// Reference to the parent vault.
    /// </summary>
    public Guid VaultId { get; set; }
    public Vault? Vault { get; set; }

    /// <summary>
    /// Optional parent folder for nested folders.
    /// </summary>
    public Guid? ParentFolderId { get; set; }
    public VaultFolder? ParentFolder { get; set; }

    /// <summary>
    /// Encrypted folder name.
    /// </summary>
    public required byte[] EncryptedName { get; set; }

    /// <summary>
    /// Nonce for name encryption.
    /// </summary>
    public required byte[] NameNonce { get; set; }

    /// <summary>
    /// Sort order for manual reordering.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Child folders.
    /// </summary>
    public ICollection<VaultFolder> ChildFolders { get; set; } = new List<VaultFolder>();

    /// <summary>
    /// Items in this folder.
    /// </summary>
    public ICollection<VaultItem> Items { get; set; } = new List<VaultItem>();
}
