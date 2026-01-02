using VaultGuard.Services.DTOs.Auth;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Service for managing password operations.
/// </summary>
public interface IPasswordService
{
    /// <summary>
    /// Validates if a password is correct for a user.
    /// </summary>
    Task<ServiceResult<bool>> ValidatePasswordAsync(
        Guid userId,
        string clientPasswordHash,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Changes a user's password after validating the current password.
    /// </summary>
    Task<ServiceResult> ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        string ipAddress,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Initiates a password reset request by sending a reset token.
    /// </summary>
    Task<ServiceResult> RequestPasswordResetAsync(
        RequestPasswordResetRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets a user's password using a valid reset token.
    /// </summary>
    Task<ServiceResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        string ipAddress,
        CancellationToken cancellationToken = default);
}
