namespace VaultGuard.Domain.Enums;

/// <summary>
/// Types of audit events for security logging.
/// </summary>
public enum AuditEventType
{
    // Authentication Events (100-199)
    UserRegistered = 100,
    UserLoggedIn = 101,
    UserLoggedOut = 102,
    UserLoginFailed = 103,
    UserLockedOut = 104,
    PasswordChanged = 105,
    PasswordChangeFailed = 106,
    PasswordResetRequested = 107,
    PasswordResetCompleted = 108,
    EmailVerificationSent = 109,
    EmailVerified = 110,
    TwoFactorEnabled = 111,
    TwoFactorDisabled = 112,
    TwoFactorChallenged = 113,
    TwoFactorFailed = 114,
    SessionCreated = 115,
    SessionRevoked = 116,
    SessionExpired = 117,
    AllSessionsRevoked = 118,

    // Vault Events (200-299)
    VaultCreated = 200,
    VaultAccessed = 201,
    VaultSynced = 202,
    VaultExported = 203,
    VaultImported = 204,

    // Vault Item Events (300-399)
    VaultItemCreated = 300,
    VaultItemUpdated = 301,
    VaultItemDeleted = 302,
    VaultItemAccessed = 303,
    VaultItemRestored = 304,
    VaultItemPermanentlyDeleted = 305,

    // Folder Events (400-499)
    FolderCreated = 400,
    FolderUpdated = 401,
    FolderDeleted = 402,

    // Security Events (500-599)
    SuspiciousActivity = 500,
    RateLimitExceeded = 501,
    InvalidToken = 502,
    UnauthorizedAccess = 503,
    DataIntegrityViolation = 504,
    EncryptionKeyRotated = 505,

    // System Events (900-999)
    SystemStartup = 900,
    SystemShutdown = 901,
    MaintenanceStarted = 902,
    MaintenanceCompleted = 903,
    DatabaseMigration = 904
}
