using VaultGuard.Services.DTOs.Auth;
using VaultGuard.Services.Results;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Service for managing user sessions and refresh tokens.
/// </summary>
public interface ISessionService
{
    /// <summary>
    /// Refreshes an access token using a valid refresh token.
    /// </summary>
    Task<ServiceResult<AuthResponse>> RefreshTokenAsync(
        RefreshTokenRequest request,
        string ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Logs out the current session and blacklists the token.
    /// </summary>
    Task<ServiceResult> LogoutAsync(
        Guid userId,
        Guid sessionId,
        string? currentToken,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Logs out all sessions for a user and blacklists all tokens.
    /// </summary>
    Task<ServiceResult> LogoutAllSessionsAsync(
        Guid userId,
        Guid? exceptSessionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all active sessions for a user.
    /// </summary>
    Task<ServiceResult<IEnumerable<SessionInfo>>> GetActiveSessionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
