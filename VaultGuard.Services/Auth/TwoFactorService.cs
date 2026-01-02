using System.Security.Cryptography;
using OtpNet;
using QRCoder;
using VaultGuard.Services.DTOs.Auth;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Service for handling Two-Factor Authentication operations.
/// </summary>
public interface ITwoFactorService
{
    /// <summary>
    /// Generate a new TOTP secret for a user.
    /// </summary>
    /// <returns>Base32-encoded secret</returns>
    byte[] GenerateSecret();

    /// <summary>
    /// Generate 2FA setup information including QR code.
    /// </summary>
    /// <param name="secret">The TOTP secret</param>
    /// <param name="email">User's email</param>
    /// <param name="issuer">Issuer name (app name)</param>
    /// <returns>Setup response with QR code</returns>
    TwoFactorSetupResponse GenerateSetupInfo(byte[] secret, string email, string issuer = "VaultGuard");

    /// <summary>
    /// Verify a TOTP code against a secret.
    /// </summary>
    /// <param name="secret">The user's TOTP secret</param>
    /// <param name="code">The 6-digit code from authenticator</param>
    /// <param name="timeWindow">Number of time windows to check (default: 1 = 30 seconds)</param>
    /// <returns>True if valid</returns>
    bool VerifyCode(byte[] secret, string code, int timeWindow = 1);

    /// <summary>
    /// Generate a temporary 2FA token for completing login.
    /// </summary>
    /// <returns>Temporary token string</returns>
    string GenerateTwoFactorToken();
}

/// <summary>
/// Implementation of Two-Factor Authentication service using TOTP.
/// </summary>
public class TwoFactorService : ITwoFactorService
{
    /// <summary>
    /// Generate a new TOTP secret (20 bytes = 160 bits as per RFC 6238).
    /// </summary>
    public byte[] GenerateSecret()
    {
        var secret = new byte[20];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(secret);
        return secret;
    }

    /// <summary>
    /// Generate 2FA setup information including QR code.
    /// </summary>
    public TwoFactorSetupResponse GenerateSetupInfo(byte[] secret, string email, string issuer = "VaultGuard")
    {
        var base32Secret = Base32Encoding.ToString(secret);

        // Format secret with spaces for easier manual entry
        var manualEntryKey = FormatSecretForManualEntry(base32Secret);

        // Generate OTP Auth URI
        var otpAuthUri = $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(email)}?secret={base32Secret}&issuer={Uri.EscapeDataString(issuer)}";

        // Generate QR code
        var qrCodeDataUrl = GenerateQrCode(otpAuthUri);

        return new TwoFactorSetupResponse
        {
            Secret = base32Secret,
            QrCodeDataUrl = qrCodeDataUrl,
            ManualEntryKey = manualEntryKey,
            Issuer = issuer,
            AccountName = email
        };
    }

    /// <summary>
    /// Verify a TOTP code against a secret.
    /// </summary>
    public bool VerifyCode(byte[] secret, string code, int timeWindow = 1)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != 6)
        {
            return false;
        }

        if (!long.TryParse(code, out _))
        {
            return false;
        }

        var totp = new Totp(secret);

        // Check current window and adjacent windows (±timeWindow)
        var now = DateTime.UtcNow;
        for (int i = -timeWindow; i <= timeWindow; i++)
        {
            var timeStep = now.AddSeconds(i * 30);
            var expectedCode = totp.ComputeTotp(timeStep);
            if (expectedCode == code)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Generate a temporary 2FA token (32 bytes = 256 bits).
    /// </summary>
    public string GenerateTwoFactorToken()
    {
        var token = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(token);
        return Convert.ToBase64String(token);
    }

    /// <summary>
    /// Format Base32 secret with spaces for easier manual entry.
    /// Example: JBSW Y3DP EHPK 3PXP
    /// </summary>
    private static string FormatSecretForManualEntry(string base32Secret)
    {
        var chunks = new List<string>();
        for (int i = 0; i < base32Secret.Length; i += 4)
        {
            var chunkSize = Math.Min(4, base32Secret.Length - i);
            chunks.Add(base32Secret.Substring(i, chunkSize));
        }
        return string.Join(" ", chunks);
    }

    /// <summary>
    /// Generate QR code as PNG data URL.
    /// </summary>
    private static string GenerateQrCode(string data)
    {
        using var qrGenerator = new QRCodeGenerator();
        using var qrCodeData = qrGenerator.CreateQrCode(data, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrCodeData);
        var qrCodeBytes = qrCode.GetGraphic(20);
        var base64 = Convert.ToBase64String(qrCodeBytes);
        return $"data:image/png;base64,{base64}";
    }
}
