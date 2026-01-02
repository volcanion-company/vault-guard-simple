namespace VaultGuard.Services.DTOs.Auth;

/// <summary>
/// Request to initiate password reset.
/// </summary>
public record RequestPasswordResetRequest
{
    /// <summary>
    /// User's email address.
    /// </summary>
    public required string Email { get; init; }
}

/// <summary>
/// Request to reset password with token.
/// </summary>
public record ResetPasswordRequest
{
    /// <summary>
    /// Password reset token from email.
    /// </summary>
    public required string Token { get; init; }

    /// <summary>
    /// New client-side derived password hash.
    /// </summary>
    public required string NewClientPasswordHash { get; init; }

    /// <summary>
    /// New encryption key salt (user must re-encrypt all vault data client-side).
    /// </summary>
    public required string NewEncryptionKeySalt { get; init; }
}

/// <summary>
/// Request to change password for authenticated user.
/// </summary>
public record ChangePasswordRequest
{
    /// <summary>
    /// Current client-side derived password hash for verification.
    /// </summary>
    public required string CurrentClientPasswordHash { get; init; }

    /// <summary>
    /// New client-side derived password hash.
    /// </summary>
    public required string NewClientPasswordHash { get; init; }

    /// <summary>
    /// New encryption key salt (user must re-encrypt all vault data client-side).
    /// </summary>
    public required string NewEncryptionKeySalt { get; init; }
}
