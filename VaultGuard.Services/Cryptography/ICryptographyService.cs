namespace VaultGuard.Services.Cryptography;

/// <summary>
/// Interface for cryptographic operations.
/// Implements AES-256-GCM for authenticated encryption.
/// </summary>
public interface ICryptographyService
{
    /// <summary>
    /// Generates a cryptographically secure random salt.
    /// </summary>
    byte[] GenerateSalt(int length = 32);

    /// <summary>
    /// Generates a cryptographically secure random nonce for AES-GCM.
    /// </summary>
    byte[] GenerateNonce();

    /// <summary>
    /// Generates a cryptographically secure random token.
    /// </summary>
    string GenerateSecureToken(int length = 32);

    /// <summary>
    /// Derives a key from a password using Argon2id.
    /// </summary>
    byte[] DeriveKey(string password, byte[] salt, int iterations, int memoryCost, int parallelism);

    /// <summary>
    /// Derives a key using default security parameters.
    /// </summary>
    byte[] DeriveKeyWithDefaults(string password, byte[] salt);

    /// <summary>
    /// Hashes data using SHA-256.
    /// </summary>
    byte[] HashSha256(byte[] data);

    /// <summary>
    /// Hashes a string using SHA-256.
    /// </summary>
    byte[] HashSha256(string data);

    /// <summary>
    /// Compares two byte arrays in constant time to prevent timing attacks.
    /// </summary>
    bool ConstantTimeEquals(byte[] a, byte[] b);
}
