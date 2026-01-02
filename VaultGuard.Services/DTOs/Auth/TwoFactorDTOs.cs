namespace VaultGuard.Services.DTOs.Auth;

/// <summary>
/// Request to enable two-factor authentication.
/// </summary>
public record EnableTwoFactorRequest
{
    /// <summary>
    /// TOTP code to verify setup.
    /// </summary>
    public required string TotpCode { get; init; }
}

/// <summary>
/// Request to verify TOTP code during login.
/// </summary>
public record VerifyTwoFactorRequest
{
    /// <summary>
    /// User ID (from the temporary 2FA token response).
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Temporary 2FA token from login response.
    /// </summary>
    public required string TwoFactorToken { get; init; }

    /// <summary>
    /// TOTP code from authenticator app.
    /// </summary>
    public required string TotpCode { get; init; }
}

/// <summary>
/// Request to disable two-factor authentication.
/// </summary>
public record DisableTwoFactorRequest
{
    /// <summary>
    /// TOTP code to verify before disabling.
    /// </summary>
    public required string TotpCode { get; init; }
}

/// <summary>
/// Response containing 2FA setup information.
/// </summary>
public record TwoFactorSetupResponse
{
    /// <summary>
    /// Base32-encoded secret for manual entry.
    /// </summary>
    public required string Secret { get; init; }

    /// <summary>
    /// QR code as data URL (image/png base64).
    /// </summary>
    public required string QrCodeDataUrl { get; init; }

    /// <summary>
    /// Manual entry key (formatted secret).
    /// </summary>
    public required string ManualEntryKey { get; init; }

    /// <summary>
    /// Issuer name for authenticator apps.
    /// </summary>
    public required string Issuer { get; init; }

    /// <summary>
    /// Account name (user email).
    /// </summary>
    public required string AccountName { get; init; }
}
