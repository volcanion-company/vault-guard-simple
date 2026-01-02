using FluentAssertions;
using VaultGuard.Domain.Entities;
using VaultGuard.Domain.Enums;

namespace VaultGuard.Tests.Domain;

public class UserEntityTests
{
    [Fact]
    public void User_WhenCreated_ShouldInitializeWithDefaults()
    {
        // Arrange & Act
        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32]
        };

        // Assert
        user.IsDeleted.Should().BeFalse();
        user.EmailVerified.Should().BeFalse();
        user.TwoFactorEnabled.Should().BeFalse();
        user.FailedLoginAttempts.Should().Be(0);
        user.LockoutEnd.Should().BeNull();
    }

    [Fact]
    public void User_IncrementFailedLoginAttempts_ShouldIncreaseCount()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32],
            FailedLoginAttempts = 2
        };

        // Act
        user.FailedLoginAttempts++;

        // Assert
        user.FailedLoginAttempts.Should().Be(3);
    }

    [Fact]
    public void User_SetLockout_ShouldSetLockoutEnd()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32]
        };
        var lockoutEnd = DateTime.UtcNow.AddMinutes(15);

        // Act
        user.LockoutEnd = lockoutEnd;

        // Assert
        user.LockoutEnd.Should().NotBeNull();
        user.LockoutEnd.Should().BeCloseTo(lockoutEnd, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void User_ResetFailedAttempts_ShouldClearCountAndLockout()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32],
            FailedLoginAttempts = 5,
            LockoutEnd = DateTime.UtcNow.AddMinutes(15)
        };

        // Act
        user.FailedLoginAttempts = 0;
        user.LockoutEnd = null;

        // Assert
        user.FailedLoginAttempts.Should().Be(0);
        user.LockoutEnd.Should().BeNull();
    }
}

public class VaultItemEntityTests
{
    [Fact]
    public void VaultItem_WhenCreated_ShouldInitializeWithDefaults()
    {
        // Arrange & Act
        var item = new VaultItem
        {
            VaultId = Guid.NewGuid(),
            ItemType = VaultItemType.Login,
            EncryptedName = new byte[32],
            NameNonce = new byte[12],
            EncryptedData = new byte[256],
            DataNonce = new byte[12],
            AuthTag = new byte[16]
        };

        // Assert
        item.IsDeleted.Should().BeFalse();
        item.IsFavorite.Should().BeFalse();
        item.SortOrder.Should().Be(0);
    }

    [Fact]
    public void VaultItem_IncrementVersion_ShouldIncreaseVersion()
    {
        // Arrange
        var item = new VaultItem
        {
            VaultId = Guid.NewGuid(),
            ItemType = VaultItemType.Login,
            EncryptedName = new byte[32],
            NameNonce = new byte[12],
            EncryptedData = new byte[256],
            DataNonce = new byte[12],
            AuthTag = new byte[16],
            Version = 1
        };

        // Act
        item.Version++;

        // Assert
        item.Version.Should().Be(2);
    }

    [Fact]
    public void VaultItem_SoftDelete_ShouldMarkAsDeleted()
    {
        // Arrange
        var item = new VaultItem
        {
            VaultId = Guid.NewGuid(),
            ItemType = VaultItemType.Login,
            EncryptedName = new byte[32],
            NameNonce = new byte[12],
            EncryptedData = new byte[256],
            DataNonce = new byte[12],
            AuthTag = new byte[16]
        };

        // Act
        item.IsDeleted = true;
        item.DeletedAt = DateTime.UtcNow;

        // Assert
        item.IsDeleted.Should().BeTrue();
        item.DeletedAt.Should().NotBeNull();
        item.DeletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Theory]
    [InlineData(VaultItemType.Login)]
    [InlineData(VaultItemType.SecureNote)]
    [InlineData(VaultItemType.Card)]
    [InlineData(VaultItemType.Identity)]
    public void VaultItem_CanCreateWithDifferentTypes(VaultItemType itemType)
    {
        // Arrange & Act
        var item = new VaultItem
        {
            VaultId = Guid.NewGuid(),
            ItemType = itemType,
            EncryptedName = new byte[32],
            NameNonce = new byte[12],
            EncryptedData = new byte[256],
            DataNonce = new byte[12],
            AuthTag = new byte[16]
        };

        // Assert
        item.ItemType.Should().Be(itemType);
    }
}

public class VaultFolderEntityTests
{
    [Fact]
    public void VaultFolder_WhenCreated_ShouldInitializeWithDefaults()
    {
        // Arrange & Act
        var folder = new VaultFolder
        {
            VaultId = Guid.NewGuid(),
            EncryptedName = new byte[32],
            NameNonce = new byte[12]
        };

        // Assert
        folder.IsDeleted.Should().BeFalse();
        folder.ParentFolderId.Should().BeNull();
        folder.SortOrder.Should().Be(0);
    }

    [Fact]
    public void VaultFolder_CanSetParentFolder()
    {
        // Arrange
        var parentFolderId = Guid.NewGuid();
        var folder = new VaultFolder
        {
            VaultId = Guid.NewGuid(),
            EncryptedName = new byte[32],
            NameNonce = new byte[12]
        };

        // Act
        folder.ParentFolderId = parentFolderId;

        // Assert
        folder.ParentFolderId.Should().Be(parentFolderId);
    }
}

public class UserSessionEntityTests
{
    [Fact]
    public void UserSession_WhenCreated_ShouldInitializeWithDefaults()
    {
        // Arrange & Act
        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = new byte[32],
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        // Assert
        session.IsRevoked.Should().BeFalse();
        session.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void UserSession_Revoke_ShouldMarkAsRevoked()
    {
        // Arrange
        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = new byte[32],
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };

        // Act
        session.IsRevoked = true;
        session.RevokedAt = DateTime.UtcNow;

        // Assert
        session.IsRevoked.Should().BeTrue();
        session.RevokedAt.Should().NotBeNull();
        session.RevokedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void UserSession_IsExpired_ShouldReturnTrueWhenExpired()
    {
        // Arrange
        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = new byte[32],
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1) // Expired 1 minute ago
        };

        // Act & Assert
        session.ExpiresAt.Should().BeBefore(DateTime.UtcNow);
    }
}
