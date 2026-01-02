namespace VaultGuard.Domain.Entities;

/// <summary>
/// Represents a user in the system.
/// The server stores authentication verification data, not the actual master password.
/// Zero-knowledge: we only store derived hashes, never plaintext passwords.
/// </summary>
public class User : BaseEntity
{
    /// <summary>
    /// User's email address (unique identifier for login).
    /// </summary>
    public required string Email { get; set; }

    /// <summary>
    /// Normalized (uppercase) email for case-insensitive lookups.
    /// Used for efficient, culture-independent email comparison.
    /// </summary>
    public required string NormalizedEmail { get; set; }

    /// <summary>
    /// Display name for the user.
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// Server-side password hash for authentication verification.
    /// This is derived from the client-side hash using Argon2id.
    /// The actual master password never reaches the server.
    /// </summary>
    public required byte[] PasswordHash { get; set; }

    /// <summary>
    /// Salt used for server-side password hashing.
    /// </summary>
    public required byte[] PasswordSalt { get; set; }

    /// <summary>
    /// Client-side key derivation salt (sent to client for deriving encryption key).
    /// This is different from PasswordSalt for separation of concerns.
    /// </summary>
    public required byte[] EncryptionKeySalt { get; set; }

    /// <summary>
    /// Number of Argon2id iterations used for key derivation.
    /// Stored per-user to allow migration to stronger settings.
    /// </summary>
    public int KeyDerivationIterations { get; set; }

    /// <summary>
    /// Memory cost parameter for Argon2id (in KB).
    /// </summary>
    public int KeyDerivationMemoryCost { get; set; }

    /// <summary>
    /// Parallelism factor for Argon2id.
    /// </summary>
    public int KeyDerivationParallelism { get; set; }

    /// <summary>
    /// User's vault containing all encrypted credentials.
    /// </summary>
    public Vault? Vault { get; set; }

    /// <summary>
    /// Audit log entries for this user.
    /// </summary>
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    /// <summary>
    /// User's active sessions.
    /// </summary>
    public ICollection<UserSession> Sessions { get; set; } = new List<UserSession>();

    /// <summary>
    /// Whether email has been verified.
    /// </summary>
    public bool EmailVerified { get; set; }

    /// <summary>
    /// Email verification token.
    /// </summary>
    public string? EmailVerificationToken { get; set; }

    /// <summary>
    /// Email verification token expiry.
    /// </summary>
    public DateTime? EmailVerificationTokenExpiry { get; set; }

    /// <summary>
    /// Password reset token (encrypted).
    /// </summary>
    public string? PasswordResetToken { get; set; }

    /// <summary>
    /// Password reset token expiry.
    /// </summary>
    public DateTime? PasswordResetTokenExpiry { get; set; }

    /// <summary>
    /// Failed login attempts count for rate limiting.
    /// </summary>
    public int FailedLoginAttempts { get; set; }

    /// <summary>
    /// Lockout end time if account is locked.
    /// </summary>
    public DateTime? LockoutEnd { get; set; }

    /// <summary>
    /// Two-factor authentication enabled.
    /// </summary>
    public bool TwoFactorEnabled { get; set; }

    /// <summary>
    /// Encrypted TOTP secret for 2FA.
    /// </summary>
    public byte[]? TwoFactorSecret { get; set; }
}
