namespace VaultGuard.Domain.Entities;

/// <summary>
/// User session for token management and device tracking.
/// </summary>
public class UserSession : BaseEntity
{
    /// <summary>
    /// User who owns this session.
    /// </summary>
    public Guid UserId { get; set; }
    public User? User { get; set; }

    /// <summary>
    /// Hashed refresh token for secure comparison.
    /// </summary>
    public required byte[] RefreshTokenHash { get; set; }

    /// <summary>
    /// When the refresh token expires.
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Device/client identifier.
    /// </summary>
    public string? DeviceIdentifier { get; set; }

    /// <summary>
    /// Device name for user display (e.g., "Chrome on Windows").
    /// </summary>
    public string? DeviceName { get; set; }

    /// <summary>
    /// IP address at session creation.
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// Last activity timestamp.
    /// </summary>
    public DateTime LastActivityAt { get; set; }

    /// <summary>
    /// Whether this session has been revoked.
    /// </summary>
    public bool IsRevoked { get; set; }

    /// <summary>
    /// When the session was revoked.
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Reason for revocation.
    /// </summary>
    public string? RevocationReason { get; set; }
}
