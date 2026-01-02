using VaultGuard.Services.DTOs.Auth;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Service interface for authentication operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Registers a new user.
    /// </summary>
    Task<ServiceResult<AuthResponse>> RegisterAsync(
        RegisterRequest request, 
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Authenticates a user and returns tokens.
    /// </summary>
    Task<ServiceResult<AuthResponse>> LoginAsync(
        LoginRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Refreshes an access token using a refresh token.
    /// </summary>
    Task<ServiceResult<AuthResponse>> RefreshTokenAsync(
        string refreshToken,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Logs out the current session.
    /// </summary>
    Task<ServiceResult> LogoutAsync(
        Guid userId,
        Guid sessionId,
        string? currentToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Logs out all sessions for a user.
    /// </summary>
    Task<ServiceResult> LogoutAllSessionsAsync(
        Guid userId,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets active sessions for a user.
    /// </summary>
    Task<ServiceResult<IEnumerable<SessionInfo>>> GetActiveSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Validates a password for a user (for sensitive operations).
    /// </summary>
    Task<ServiceResult<bool>> ValidatePasswordAsync(
        Guid userId,
        string clientPasswordHash,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates 2FA setup for a user and returns QR code.
    /// </summary>
    Task<ServiceResult<TwoFactorSetupResponse>> InitiateTwoFactorSetupAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Enables 2FA for a user after verifying the setup code.
    /// </summary>
    Task<ServiceResult> EnableTwoFactorAsync(
        Guid userId,
        EnableTwoFactorRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Disables 2FA for a user after verifying current code.
    /// </summary>
    Task<ServiceResult> DisableTwoFactorAsync(
        Guid userId,
        DisableTwoFactorRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies 2FA code and completes login.
    /// </summary>
    Task<ServiceResult<AuthResponse>> VerifyTwoFactorAsync(
        VerifyTwoFactorRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends email verification link to user.
    /// </summary>
    Task<ServiceResult> SendEmailVerificationAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Verifies email using token from verification link.
    /// </summary>
    Task<ServiceResult> VerifyEmailAsync(
        string token,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates password reset by sending reset token to email.
    /// </summary>
    Task<ServiceResult> RequestPasswordResetAsync(
        string email,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets password using reset token.
    /// </summary>
    Task<ServiceResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes password for authenticated user.
    /// </summary>
    Task<ServiceResult> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        string ipAddress,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Information about a user session.
/// </summary>
public record SessionInfo
{
    public required Guid Id { get; init; }
    public string? DeviceName { get; init; }
    public string? IpAddress { get; init; }
    public required DateTime CreatedAt { get; init; }
    public required DateTime LastActivityAt { get; init; }
    public required bool IsCurrent { get; init; }
}
