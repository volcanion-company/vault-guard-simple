using FluentAssertions;
using VaultGuard.Domain.Constants;
using VaultGuard.Services.Cryptography;
using Xunit;

namespace VaultGuard.Tests.Services;

public class CryptographyServiceTests
{
    private readonly CryptographyService _cryptographyService;

    public CryptographyServiceTests()
    {
        _cryptographyService = new CryptographyService();
    }

    [Fact]
    public void GenerateSalt_ShouldReturnCorrectDefaultSize()
    {
        // Act
        var salt = _cryptographyService.GenerateSalt();

        // Assert
        salt.Should().NotBeNull();
        salt.Length.Should().Be(32);
    }

    [Fact]
    public void GenerateSalt_WithCustomLength_ShouldReturnCorrectSize()
    {
        // Arrange
        var customLength = 64;

        // Act
        var salt = _cryptographyService.GenerateSalt(customLength);

        // Assert
        salt.Should().NotBeNull();
        salt.Length.Should().Be(customLength);
    }

    [Fact]
    public void GenerateNonce_ShouldReturnCorrectSize()
    {
        // Act
        var nonce = _cryptographyService.GenerateNonce();

        // Assert
        nonce.Should().NotBeNull();
        nonce.Length.Should().Be(SecurityConstants.AesNonceSize); // 12 bytes for AES-GCM
    }

    [Fact]
    public void GenerateSecureToken_ShouldReturnNonEmptyString()
    {
        // Act
        var token = _cryptographyService.GenerateSecureToken();

        // Assert
        token.Should().NotBeNullOrEmpty();
        token.Should().NotContain("+"); // URL-safe Base64
        token.Should().NotContain("/"); // URL-safe Base64
    }

    [Fact]
    public void GenerateSecureToken_MultipleCalls_ShouldReturnDifferentTokens()
    {
        // Act
        var token1 = _cryptographyService.GenerateSecureToken();
        var token2 = _cryptographyService.GenerateSecureToken();
        var token3 = _cryptographyService.GenerateSecureToken();

        // Assert
        token1.Should().NotBe(token2);
        token2.Should().NotBe(token3);
        token1.Should().NotBe(token3);
    }

    [Fact]
    public void DeriveKeyWithDefaults_ShouldReturnDerivedKey()
    {
        // Arrange
        var password = "SecurePassword123!";
        var salt = _cryptographyService.GenerateSalt();

        // Act
        var key = _cryptographyService.DeriveKeyWithDefaults(password, salt);

        // Assert
        key.Should().NotBeNull();
        key.Length.Should().Be(SecurityConstants.DerivedKeySize); // 32 bytes
    }

    [Fact]
    public void DeriveKeyWithDefaults_SamePasswordAndSalt_ShouldReturnSameKey()
    {
        // Arrange
        var password = "SecurePassword123!";
        var salt = _cryptographyService.GenerateSalt();

        // Act
        var key1 = _cryptographyService.DeriveKeyWithDefaults(password, salt);
        var key2 = _cryptographyService.DeriveKeyWithDefaults(password, salt);

        // Assert
        key1.Should().Equal(key2);
    }

    [Fact]
    public void DeriveKeyWithDefaults_DifferentSalts_ShouldReturnDifferentKeys()
    {
        // Arrange
        var password = "SecurePassword123!";
        var salt1 = _cryptographyService.GenerateSalt();
        var salt2 = _cryptographyService.GenerateSalt();

        // Act
        var key1 = _cryptographyService.DeriveKeyWithDefaults(password, salt1);
        var key2 = _cryptographyService.DeriveKeyWithDefaults(password, salt2);

        // Assert
        key1.Should().NotEqual(key2);
    }

    [Fact]
    public void HashSha256_WithByteArray_ShouldReturnHash()
    {
        // Arrange
        var data = new byte[] { 1, 2, 3, 4, 5 };

        // Act
        var hash = _cryptographyService.HashSha256(data);

        // Assert
        hash.Should().NotBeNull();
        hash.Length.Should().Be(32); // SHA256 hash size
    }

    [Fact]
    public void HashSha256_WithString_ShouldReturnConsistentHash()
    {
        // Arrange
        var data = "test string";

        // Act
        var hash1 = _cryptographyService.HashSha256(data);
        var hash2 = _cryptographyService.HashSha256(data);

        // Assert
        hash1.Should().NotBeNull();
        hash1.Length.Should().Be(32);
        hash1.Should().Equal(hash2);
    }

    [Fact]
    public void ConstantTimeEquals_WithEqualArrays_ShouldReturnTrue()
    {
        // Arrange
        var array1 = new byte[] { 1, 2, 3, 4, 5 };
        var array2 = new byte[] { 1, 2, 3, 4, 5 };

        // Act
        var result = _cryptographyService.ConstantTimeEquals(array1, array2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ConstantTimeEquals_WithDifferentArrays_ShouldReturnFalse()
    {
        // Arrange
        var array1 = new byte[] { 1, 2, 3, 4, 5 };
        var array2 = new byte[] { 1, 2, 3, 4, 6 };

        // Act
        var result = _cryptographyService.ConstantTimeEquals(array1, array2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ConstantTimeEquals_WithDifferentLengths_ShouldReturnFalse()
    {
        // Arrange
        var array1 = new byte[] { 1, 2, 3, 4, 5 };
        var array2 = new byte[] { 1, 2, 3, 4 };

        // Act
        var result = _cryptographyService.ConstantTimeEquals(array1, array2);

        // Assert
        result.Should().BeFalse();
    }
}
