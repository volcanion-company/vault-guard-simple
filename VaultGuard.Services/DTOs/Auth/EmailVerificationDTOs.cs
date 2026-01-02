namespace VaultGuard.Services.DTOs.Auth;

/// <summary>
/// Request to send email verification.
/// </summary>
public record SendEmailVerificationRequest
{
    /// <summary>
    /// User's email address to send verification to.
    /// </summary>
    public required string Email { get; init; }
}

/// <summary>
/// Request to verify email with token.
/// </summary>
public record VerifyEmailRequest
{
    /// <summary>
    /// Email verification token from the email link.
    /// </summary>
    public required string Token { get; init; }
}

/// <summary>
/// Response after successful email verification.
/// </summary>
public record EmailVerificationResponse
{
    /// <summary>
    /// Indicates if email was verified successfully.
    /// </summary>
    public required bool Success { get; init; }

    /// <summary>
    /// Message describing the result.
    /// </summary>
    public required string Message { get; init; }
}
