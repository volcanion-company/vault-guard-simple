namespace VaultGuard.Services.DTOs.Auth;

/// <summary>
/// Request to register a new user.
/// </summary>
public record RegisterRequest
{
    /// <summary>
    /// User's email address.
    /// </summary>
    public required string Email { get; init; }

    /// <summary>
    /// User's display name.
    /// </summary>
    public required string DisplayName { get; init; }

    /// <summary>
    /// Client-side derived password hash.
    /// The raw password should never be sent to the server.
    /// This is the output of Argon2id(masterPassword, email) computed client-side.
    /// </summary>
    public required string ClientPasswordHash { get; init; }

    /// <summary>
    /// Client-generated encryption key salt.
    /// </summary>
    public required string EncryptionKeySalt { get; init; }
}

/// <summary>
/// Request to login.
/// </summary>
public record LoginRequest
{
    /// <summary>
    /// User's email address.
    /// </summary>
    public required string Email { get; init; }

    /// <summary>
    /// Client-side derived password hash.
    /// </summary>
    public required string ClientPasswordHash { get; init; }

    /// <summary>
    /// Optional device identifier for session tracking.
    /// </summary>
    public string? DeviceIdentifier { get; init; }

    /// <summary>
    /// Optional device name for user display.
    /// </summary>
    public string? DeviceName { get; init; }

    /// <summary>
    /// Two-factor authentication code if enabled.
    /// </summary>
    public string? TwoFactorCode { get; init; }
}

/// <summary>
/// Request to refresh access token.
/// </summary>
public record RefreshTokenRequest
{
    /// <summary>
    /// The refresh token.
    /// </summary>
    public required string RefreshToken { get; init; }
}

/// <summary>
/// Response containing authentication tokens.
/// </summary>
public record AuthResponse
{
    /// <summary>
    /// JWT access token.
    /// </summary>
    public required string AccessToken { get; init; }

    /// <summary>
    /// Refresh token for obtaining new access tokens.
    /// </summary>
    public required string RefreshToken { get; init; }

    /// <summary>
    /// Access token expiry in UTC.
    /// </summary>
    public required DateTime AccessTokenExpiry { get; init; }

    /// <summary>
    /// Refresh token expiry in UTC.
    /// </summary>
    public required DateTime RefreshTokenExpiry { get; init; }

    /// <summary>
    /// User information.
    /// </summary>
    public required UserInfo User { get; init; }

    /// <summary>
    /// Encryption key salt for client-side key derivation.
    /// </summary>
    public required string EncryptionKeySalt { get; init; }

    /// <summary>
    /// Key derivation parameters.
    /// </summary>
    public required KeyDerivationParams KeyDerivation { get; init; }
}

/// <summary>
/// Basic user information returned after authentication.
/// </summary>
public record UserInfo
{
    public required Guid Id { get; init; }
    public required string Email { get; init; }
    public required string DisplayName { get; init; }
    public required bool EmailVerified { get; init; }
    public required bool TwoFactorEnabled { get; init; }
}

/// <summary>
/// Key derivation parameters for client-side encryption.
/// </summary>
public record KeyDerivationParams
{
    public required int Iterations { get; init; }
    public required int MemoryCost { get; init; }
    public required int Parallelism { get; init; }
}

/// <summary>
/// Response when 2FA is required.
/// </summary>
public record TwoFactorRequiredResponse
{
    /// <summary>
    /// User ID for completing 2FA verification.
    /// </summary>
    public required Guid UserId { get; init; }

    /// <summary>
    /// Temporary token for completing 2FA.
    /// </summary>
    public required string TwoFactorToken { get; init; }

    /// <summary>
    /// Indicates 2FA is required.
    /// </summary>
    public bool TwoFactorRequired => true;
}
