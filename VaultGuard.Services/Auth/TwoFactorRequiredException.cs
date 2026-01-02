using VaultGuard.Services.DTOs.Auth;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Exception thrown when two-factor authentication is required.
/// </summary>
public class TwoFactorRequiredException : Exception
{
    public TwoFactorRequiredResponse Response { get; }

    public TwoFactorRequiredException(TwoFactorRequiredResponse response) 
        : base("Two-factor authentication is required.")
    {
        Response = response;
    }
}
