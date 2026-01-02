using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using VaultGuard.Domain.Constants;

namespace VaultGuard.Services.Cryptography;

/// <summary>
/// Implementation of cryptographic operations.
/// </summary>
public class CryptographyService : ICryptographyService
{
    public byte[] GenerateSalt(int length = 32)
    {
        return RandomNumberGenerator.GetBytes(length);
    }

    public byte[] GenerateNonce()
    {
        return RandomNumberGenerator.GetBytes(SecurityConstants.AesNonceSize);
    }

    public string GenerateSecureToken(int length = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(length);
        return Convert.ToBase64String(bytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
    }

    public byte[] DeriveKey(string password, byte[] salt, int iterations, int memoryCost, int parallelism)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        ArgumentNullException.ThrowIfNull(salt);

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = parallelism,
            MemorySize = memoryCost,
            Iterations = iterations
        };

        return argon2.GetBytes(SecurityConstants.DerivedKeySize);
    }

    public byte[] DeriveKeyWithDefaults(string password, byte[] salt)
    {
        return DeriveKey(
            password, 
            salt, 
            SecurityConstants.DefaultArgon2Iterations,
            SecurityConstants.DefaultArgon2MemoryCost,
            SecurityConstants.DefaultArgon2Parallelism);
    }

    public byte[] HashSha256(byte[] data)
    {
        return SHA256.HashData(data);
    }

    public byte[] HashSha256(string data)
    {
        return SHA256.HashData(Encoding.UTF8.GetBytes(data));
    }

    public bool ConstantTimeEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null)
            return a == b;

        if (a.Length != b.Length)
            return false;

        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
