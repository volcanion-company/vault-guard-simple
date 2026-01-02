using VaultGuard.Domain.Enums;

namespace VaultGuard.Domain.Entities;

/// <summary>
/// Represents an encrypted item in the vault (credentials, secure notes, etc.).
/// All sensitive data is encrypted client-side; the server never sees plaintext.
/// </summary>
public class VaultItem : BaseEntity
{
    /// <summary>
    /// Reference to the parent vault.
    /// </summary>
    public Guid VaultId { get; set; }
    public Vault? Vault { get; set; }

    /// <summary>
    /// Optional folder for organization.
    /// </summary>
    public Guid? FolderId { get; set; }
    public VaultFolder? Folder { get; set; }

    /// <summary>
    /// Type of vault item (Login, SecureNote, Card, Identity).
    /// </summary>
    public VaultItemType ItemType { get; set; }

    /// <summary>
    /// Encrypted item name/title.
    /// Client encrypts before sending; server stores ciphertext only.
    /// </summary>
    public required byte[] EncryptedName { get; set; }

    /// <summary>
    /// Nonce/IV for name encryption (AES-256-GCM requires unique nonce per encryption).
    /// </summary>
    public required byte[] NameNonce { get; set; }

    /// <summary>
    /// Encrypted main data blob containing all item-specific fields.
    /// Structure varies by ItemType but is always encrypted JSON.
    /// For Login: { username, password, uri, totp, notes }
    /// For SecureNote: { content }
    /// For Card: { cardholderName, number, expMonth, expYear, cvv }
    /// </summary>
    public required byte[] EncryptedData { get; set; }

    /// <summary>
    /// Nonce/IV for data encryption.
    /// </summary>
    public required byte[] DataNonce { get; set; }

    /// <summary>
    /// Authentication tag from AES-GCM encryption for integrity verification.
    /// </summary>
    public required byte[] AuthTag { get; set; }

    /// <summary>
    /// Indicates if this item is marked as favorite.
    /// </summary>
    public bool IsFavorite { get; set; }

    /// <summary>
    /// Sort order for manual reordering.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Item-level version for conflict resolution.
    /// </summary>
    public long Version { get; set; }

    /// <summary>
    /// Encrypted custom fields (additional key-value pairs).
    /// </summary>
    public byte[]? EncryptedCustomFields { get; set; }

    /// <summary>
    /// Nonce for custom fields encryption.
    /// </summary>
    public byte[]? CustomFieldsNonce { get; set; }

    /// <summary>
    /// History of previous encrypted data (for password history).
    /// </summary>
    public ICollection<VaultItemHistory> History { get; set; } = new List<VaultItemHistory>();
}
