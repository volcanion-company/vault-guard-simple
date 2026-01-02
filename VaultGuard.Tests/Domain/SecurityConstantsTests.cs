using FluentAssertions;
using VaultGuard.Domain.Constants;

namespace VaultGuard.Tests.Domain;

public class SecurityConstantsTests
{
    [Fact]
    public void SecurityConstants_AesKeySize_ShouldBe32Bytes()
    {
        // Assert
        SecurityConstants.AesKeySize.Should().Be(32);
    }

    [Fact]
    public void SecurityConstants_AesNonceSize_ShouldBe12Bytes()
    {
        // Assert
        SecurityConstants.AesNonceSize.Should().Be(12);
    }

    [Fact]
    public void SecurityConstants_AesTagSize_ShouldBe16Bytes()
    {
        // Assert
        SecurityConstants.AesTagSize.Should().Be(16);
    }

    [Fact]
    public void SecurityConstants_SaltSize_ShouldBe32Bytes()
    {
        // Assert
        SecurityConstants.SaltSize.Should().Be(32);
    }

    [Fact]
    public void SecurityConstants_MaxEncryptedNameSize_ShouldBe1KB()
    {
        // Assert
        SecurityConstants.MaxEncryptedNameSize.Should().Be(1024);
    }

    [Fact]
    public void SecurityConstants_MaxEncryptedDataSize_ShouldBe100KB()
    {
        // Assert
        SecurityConstants.MaxEncryptedDataSize.Should().Be(102400);
    }

    [Fact]
    public void SecurityConstants_MaxEncryptedCustomFieldsSize_ShouldBe50KB()
    {
        // Assert
        SecurityConstants.MaxEncryptedCustomFieldsSize.Should().Be(51200);
    }

    [Fact]
    public void SecurityConstants_MaxEncryptedFolderNameSize_ShouldBe512Bytes()
    {
        // Assert
        SecurityConstants.MaxEncryptedFolderNameSize.Should().Be(512);
    }

    [Fact]
    public void SecurityConstants_MinMasterPasswordLength_ShouldBe12()
    {
        // Assert
        SecurityConstants.MinMasterPasswordLength.Should().Be(12);
    }

    [Fact]
    public void SecurityConstants_MaxFailedLoginAttempts_ShouldBe5()
    {
        // Assert
        SecurityConstants.MaxFailedLoginAttempts.Should().Be(5);
    }

    [Fact]
    public void SecurityConstants_LockoutDurationMinutes_ShouldBe15()
    {
        // Assert
        SecurityConstants.LockoutDurationMinutes.Should().Be(15);
    }

    [Fact]
    public void SecurityConstants_AccessTokenExpiryMinutes_ShouldBe15()
    {
        // Assert
        SecurityConstants.AccessTokenExpiryMinutes.Should().Be(15);
    }

    [Fact]
    public void SecurityConstants_RefreshTokenExpiryDays_ShouldBe30()
    {
        // Assert
        SecurityConstants.RefreshTokenExpiryDays.Should().Be(30);
    }

    [Fact]
    public void SecurityConstants_Argon2Settings_ShouldBeSecure()
    {
        // Assert - Validate Argon2 settings meet security requirements
        SecurityConstants.DefaultArgon2Iterations.Should().BeGreaterThanOrEqualTo(3);
        SecurityConstants.DefaultArgon2MemoryCost.Should().BeGreaterThanOrEqualTo(65536); // 64 MB minimum
        SecurityConstants.DefaultArgon2Parallelism.Should().BeGreaterThanOrEqualTo(2);
        SecurityConstants.DerivedKeySize.Should().Be(32); // 256-bit key
    }
}
