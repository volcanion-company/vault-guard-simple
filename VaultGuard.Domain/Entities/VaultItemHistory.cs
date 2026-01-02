namespace VaultGuard.Domain.Entities;

/// <summary>
/// Stores historical versions of vault item data for password history.
/// </summary>
public class VaultItemHistory : BaseEntity
{
    /// <summary>
    /// Reference to the parent vault item.
    /// </summary>
    public Guid VaultItemId { get; set; }
    public VaultItem? VaultItem { get; set; }

    /// <summary>
    /// Previous encrypted data blob.
    /// </summary>
    public required byte[] EncryptedData { get; set; }

    /// <summary>
    /// Nonce for the historical data.
    /// </summary>
    public required byte[] DataNonce { get; set; }

    /// <summary>
    /// Auth tag for integrity.
    /// </summary>
    public required byte[] AuthTag { get; set; }

    /// <summary>
    /// When this version was superseded.
    /// </summary>
    public DateTime ArchivedAt { get; set; }
}
