using VaultGuard.Domain.Enums;

namespace VaultGuard.Domain.Entities;

/// <summary>
/// Audit log entry for tracking security-relevant events.
/// </summary>
public class AuditLog : BaseEntity
{
    /// <summary>
    /// User who performed the action (null for system events).
    /// </summary>
    public Guid? UserId { get; set; }
    public User? User { get; set; }

    /// <summary>
    /// Type of audit event.
    /// </summary>
    public AuditEventType EventType { get; set; }

    /// <summary>
    /// Entity type affected (e.g., "VaultItem", "User").
    /// </summary>
    public required string EntityType { get; set; }

    /// <summary>
    /// ID of the affected entity.
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// IP address of the request.
    /// </summary>
    public string? IpAddress { get; set; }

    /// <summary>
    /// User agent string.
    /// </summary>
    public string? UserAgent { get; set; }

    /// <summary>
    /// Correlation ID for request tracing.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Additional event details (JSON, non-sensitive only).
    /// </summary>
    public string? Details { get; set; }

    /// <summary>
    /// Whether the action was successful.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Error message if action failed.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Geolocation data (optional, from IP lookup).
    /// </summary>
    public string? GeoLocation { get; set; }

    /// <summary>
    /// Device fingerprint for suspicious activity detection.
    /// </summary>
    public string? DeviceFingerprint { get; set; }
}
