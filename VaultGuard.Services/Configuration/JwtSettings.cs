namespace VaultGuard.Services.Configuration;

/// <summary>
/// JWT configuration settings.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    /// <summary>
    /// Secret key for signing tokens (minimum 32 characters).
    /// </summary>
    public required string SecretKey { get; set; }

    /// <summary>
    /// Token issuer.
    /// </summary>
    public required string Issuer { get; set; }

    /// <summary>
    /// Token audience.
    /// </summary>
    public required string Audience { get; set; }
}
