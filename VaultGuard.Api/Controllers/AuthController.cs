using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Asp.Versioning;
using VaultGuard.Api.Middleware;
using VaultGuard.Services.Auth;
using VaultGuard.Services.DTOs.Auth;

namespace VaultGuard.Api.Controllers;

/// <summary>
/// Controller for authentication operations.
/// </summary>
[EnableRateLimiting("auth")]
[ApiVersion("1.0")]
public class AuthController : BaseController
{
    private readonly IAuthService _authService;
    private readonly ISessionService _sessionService;
    private readonly IPasswordService _passwordService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthService authService,
        ISessionService sessionService,
        IPasswordService passwordService,
        ILogger<AuthController> logger)
    {
        _authService = authService;
        _sessionService = sessionService;
        _passwordService = passwordService;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user account.
    /// </summary>
    /// <remarks>
    /// The client should:
    /// 1. Generate encryption key salt
    /// 2. Derive client password hash using Argon2id(masterPassword, email)
    /// 3. Send the derived hash, NOT the raw password
    /// </remarks>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(
            request, 
            ClientIpAddress, 
            UserAgent, 
            cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "VALIDATION_ERROR" => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage!, 
                    ValidationErrors = result.ValidationErrors 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Authenticate and receive access tokens.
    /// </summary>
    /// <remarks>
    /// The client should:
    /// 1. Derive client password hash using Argon2id(masterPassword, email)
    /// 2. Send the derived hash, NOT the raw password
    /// </remarks>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(TwoFactorRequiredResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _authService.LoginAsync(
                request, 
                ClientIpAddress, 
                UserAgent, 
                cancellationToken);

            if (!result.IsSuccess)
            {
                return result.ErrorCode switch
                {
                    "UNAUTHORIZED" => Unauthorized(new ErrorResponse 
                    { 
                        ErrorCode = result.ErrorCode, 
                        Message = result.ErrorMessage! 
                    }),
                    "TOO_MANY_REQUESTS" => StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponse 
                    { 
                        ErrorCode = result.ErrorCode, 
                        Message = result.ErrorMessage! 
                    }),
                    _ => BadRequest(new ErrorResponse 
                    { 
                        ErrorCode = result.ErrorCode ?? "ERROR", 
                        Message = result.ErrorMessage ?? "An error occurred." 
                    })
                };
            }

            return Ok(result.Data);
        }
        catch (TwoFactorRequiredException ex)
        {
            // Return 202 Accepted with 2FA token
            return StatusCode(StatusCodes.Status202Accepted, ex.Response);
        }
    }

    /// <summary>
    /// Refresh access token using refresh token.
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sessionService.RefreshTokenAsync(
            request, 
            ClientIpAddress,
            Request.Headers["User-Agent"].ToString(),
            cancellationToken);

        if (!result.IsSuccess)
        {
            return Unauthorized(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "UNAUTHORIZED", 
                Message = result.ErrorMessage ?? "Invalid token." 
            });
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Logout current session.
    /// </summary>
    [HttpPost("logout")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await _sessionService.LogoutAsync(UserId, SessionId, CurrentToken, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Logout all sessions except current.
    /// </summary>
    [HttpPost("logout-all")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LogoutAll(
        [FromQuery] bool keepCurrent = true,
        CancellationToken cancellationToken = default)
    {
        await _authService.LogoutAllSessionsAsync(
            UserId, 
            keepCurrent ? SessionId : null, 
            cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Get active sessions for current user.
    /// </summary>
    [HttpGet("sessions")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(typeof(IEnumerable<SessionInfo>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSessions(CancellationToken cancellationToken)
    {
        var result = await _sessionService.GetActiveSessionsAsync(UserId, cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "ERROR", 
                Message = result.ErrorMessage ?? "An error occurred." 
            });
        }

        // Mark current session
        var sessions = result.Data!.Select(s => s with 
        { 
            IsCurrent = s.Id == SessionId 
        });

        return Ok(sessions);
    }

    /// <summary>
    /// Revoke a specific session.
    /// </summary>
    [HttpDelete("sessions/{sessionId:guid}")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevokeSession(
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var result = await _sessionService.LogoutAsync(UserId, sessionId, CurrentToken, cancellationToken);

        if (!result.IsSuccess)
        {
            return NotFound(new ErrorResponse 
            { 
                ErrorCode = result.ErrorCode ?? "NOT_FOUND", 
                Message = result.ErrorMessage ?? "Session not found." 
            });
        }

        return NoContent();
    }

    /// <summary>
    /// Initiate two-factor authentication setup.
    /// </summary>
    /// <remarks>
    /// Returns QR code and manual entry key for setting up authenticator app.
    /// Must be authenticated to call this endpoint.
    /// </remarks>
    [HttpPost("2fa/setup")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(typeof(TwoFactorSetupResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> InitiateTwoFactorSetup(CancellationToken cancellationToken)
    {
        var result = await _authService.InitiateTwoFactorSetupAsync(UserId, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Enable two-factor authentication after verifying setup.
    /// </summary>
    /// <remarks>
    /// User must provide valid TOTP code from their authenticator app to enable 2FA.
    /// </remarks>
    [HttpPost("2fa/enable")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> EnableTwoFactor(
        [FromBody] EnableTwoFactorRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.EnableTwoFactorAsync(UserId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "VALIDATION_ERROR" => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage!, 
                    ValidationErrors = result.ValidationErrors 
                }),
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return NoContent();
    }

    /// <summary>
    /// Disable two-factor authentication.
    /// </summary>
    /// <remarks>
    /// User must provide valid TOTP code to disable 2FA.
    /// </remarks>
    [HttpPost("2fa/disable")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DisableTwoFactor(
        [FromBody] DisableTwoFactorRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.DisableTwoFactorAsync(UserId, request, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "VALIDATION_ERROR" => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage!, 
                    ValidationErrors = result.ValidationErrors 
                }),
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return NoContent();
    }

    /// <summary>
    /// Verify two-factor authentication code and complete login.
    /// </summary>
    /// <remarks>
    /// Called after receiving 202 Accepted from login endpoint.
    /// Provide the temporary 2FA token and TOTP code from authenticator app.
    /// </remarks>
    [HttpPost("2fa/verify")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyTwoFactor(
        [FromBody] VerifyTwoFactorRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyTwoFactorAsync(
            request, 
            ClientIpAddress, 
            UserAgent, 
            cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "UNAUTHORIZED" => Unauthorized(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return Ok(result.Data);
    }

    /// <summary>
    /// Send email verification link to current user.
    /// </summary>
    [HttpPost("email/verify/send")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SendEmailVerification(CancellationToken cancellationToken)
    {
        var result = await _authService.SendEmailVerificationAsync(UserId, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return NoContent();
    }

    /// <summary>
    /// Verify email address using token from verification link.
    /// </summary>
    [HttpPost("email/verify")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.VerifyEmailAsync(request.Token, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "UNAUTHORIZED" => Unauthorized(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "CONFLICT" => Conflict(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "VALIDATION_ERROR" => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage!, 
                    ValidationErrors = result.ValidationErrors 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return NoContent();
    }

    /// <summary>
    /// Request password reset by email.
    /// </summary>
    [HttpPost("password/reset/request")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RequestPasswordReset(
        [FromBody] RequestPasswordResetRequest request,
        CancellationToken cancellationToken)
    {
        // Always return success to prevent email enumeration
        await _passwordService.RequestPasswordResetAsync(
            request, 
            cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Reset password using reset token.
    /// </summary>
    [HttpPost("password/reset")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passwordService.ResetPasswordAsync(
            request, 
            ClientIpAddress, 
            cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "UNAUTHORIZED" => Unauthorized(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "VALIDATION_ERROR" => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage!, 
                    ValidationErrors = result.ValidationErrors 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return NoContent();
    }

    /// <summary>
    /// Change password for authenticated user.
    /// </summary>
    [HttpPost("password/change")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _passwordService.ChangePasswordAsync(
            UserId, 
            request, 
            ClientIpAddress, 
            cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "UNAUTHORIZED" => Unauthorized(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage! 
                }),
                "VALIDATION_ERROR" => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode, 
                    Message = result.ErrorMessage!, 
                    ValidationErrors = result.ValidationErrors 
                }),
                _ => BadRequest(new ErrorResponse 
                { 
                    ErrorCode = result.ErrorCode ?? "ERROR", 
                    Message = result.ErrorMessage ?? "An error occurred." 
                })
            };
        }

        return NoContent();
    }
}
