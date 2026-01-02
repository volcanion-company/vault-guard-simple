namespace VaultGuard.Domain.Constants;

/// <summary>
/// Security-related constants.
/// </summary>
public static class SecurityConstants
{
    /// <summary>
    /// AES-256-GCM key size in bytes.
    /// </summary>
    public const int AesKeySize = 32; // 256 bits

    /// <summary>
    /// AES-GCM nonce size in bytes.
    /// </summary>
    public const int AesNonceSize = 12; // 96 bits (recommended for GCM)

    /// <summary>
    /// AES-GCM authentication tag size in bytes.
    /// </summary>
    public const int AesTagSize = 16; // 128 bits

    /// <summary>
    /// Salt size for Argon2id.
    /// </summary>
    public const int SaltSize = 32; // 256 bits

    /// <summary>
    /// Default Argon2id iterations (time cost).
    /// </summary>
    public const int DefaultArgon2Iterations = 4;

    /// <summary>
    /// Default Argon2id memory cost in KB.
    /// </summary>
    public const int DefaultArgon2MemoryCost = 65536; // 64 MB

    /// <summary>
    /// Default Argon2id parallelism.
    /// </summary>
    public const int DefaultArgon2Parallelism = 4;

    /// <summary>
    /// Derived key size for Argon2id output.
    /// </summary>
    public const int DerivedKeySize = 32; // 256 bits

    /// <summary>
    /// Maximum failed login attempts before lockout.
    /// </summary>
    public const int MaxFailedLoginAttempts = 5;

    /// <summary>
    /// Lockout duration in minutes.
    /// </summary>
    public const int LockoutDurationMinutes = 15;

    /// <summary>
    /// Access token expiry in minutes.
    /// </summary>
    public const int AccessTokenExpiryMinutes = 15;

    /// <summary>
    /// Refresh token expiry in days.
    /// </summary>
    public const int RefreshTokenExpiryDays = 30;

    /// <summary>
    /// Maximum password history entries to keep.
    /// </summary>
    public const int MaxPasswordHistoryEntries = 10;

    /// <summary>
    /// Minimum master password length.
    /// </summary>
    public const int MinMasterPasswordLength = 12;

    /// <summary>
    /// Maximum size for encrypted vault item name in bytes (Base64 decoded).
    /// </summary>
    public const int MaxEncryptedNameSize = 1024; // 1 KB

    /// <summary>
    /// Maximum size for encrypted vault item data in bytes (Base64 decoded).
    /// </summary>
    public const int MaxEncryptedDataSize = 102400; // 100 KB

    /// <summary>
    /// Maximum size for encrypted custom fields in bytes (Base64 decoded).
    /// </summary>
    public const int MaxEncryptedCustomFieldsSize = 51200; // 50 KB

    /// <summary>
    /// Maximum size for folder encrypted name in bytes (Base64 decoded).
    /// </summary>
    public const int MaxEncryptedFolderNameSize = 512; // 512 bytes
}
