namespace VaultGuard.Domain.Enums;

/// <summary>
/// Types of items that can be stored in a vault.
/// </summary>
public enum VaultItemType
{
    /// <summary>
    /// Login credentials (username, password, URI).
    /// </summary>
    Login = 1,

    /// <summary>
    /// Secure text note.
    /// </summary>
    SecureNote = 2,

    /// <summary>
    /// Payment card information.
    /// </summary>
    Card = 3,

    /// <summary>
    /// Identity information (name, address, etc.).
    /// </summary>
    Identity = 4,

    /// <summary>
    /// SSH key or certificate.
    /// </summary>
    SshKey = 5,

    /// <summary>
    /// API key or secret.
    /// </summary>
    ApiCredential = 6
}
