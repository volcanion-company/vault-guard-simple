using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Data;
using VaultGuard.Infrastructure.Repositories;
using Xunit;

namespace VaultGuard.Tests.Infrastructure;

public class UserRepositoryTests
{
    private VaultGuardDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<VaultGuardDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new VaultGuardDbContext(options);
        return context;
    }

    [Fact]
    public async Task AddAsync_ShouldAddUserAndSetAuditFields()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserRepository(context);

        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32]
        };

        // Act
        await repository.AddAsync(user);
        await context.SaveChangesAsync();

        // Assert
        user.Id.Should().NotBeEmpty();
        user.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        
        var savedUser = await context.Users.FindAsync(user.Id);
        savedUser.Should().NotBeNull();
        savedUser!.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetByEmailAsync_ShouldReturnUserWhenExists()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserRepository(context);

        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32]
        };

        await repository.AddAsync(user);
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetByEmailAsync("TEST@EXAMPLE.COM");

        // Assert
        result.Should().NotBeNull();
        result!.Email.Should().Be("test@example.com");
        result.DisplayName.Should().Be("Test User");
    }

    [Fact]
    public async Task GetByEmailAsync_ShouldReturnNullWhenNotExists()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserRepository(context);

        // Act
        var result = await repository.GetByEmailAsync("NONEXISTENT@EXAMPLE.COM");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnUserWhenExists()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserRepository(context);

        var user = new User
        {
            Email = "test@example.com",
            NormalizedEmail = "TEST@EXAMPLE.COM",
            DisplayName = "Test User",
            PasswordHash = new byte[32],
            PasswordSalt = new byte[32],
            EncryptionKeySalt = new byte[32]
        };

        await repository.AddAsync(user);
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetByIdAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Email.Should().Be("test@example.com");
    }

}
