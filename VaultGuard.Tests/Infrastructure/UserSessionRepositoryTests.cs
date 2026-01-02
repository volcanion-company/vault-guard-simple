using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Data;
using VaultGuard.Infrastructure.Repositories;
using Xunit;

namespace VaultGuard.Tests.Infrastructure;

public class UserSessionRepositoryTests
{
    private VaultGuardDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<VaultGuardDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new VaultGuardDbContext(options);
    }

    [Fact]
    public async Task AddAsync_ShouldAddSessionWithAuditFields()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserSessionRepository(context);

        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = new byte[32],
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = "127.0.0.1"
        };

        // Act
        await repository.AddAsync(session);
        await context.SaveChangesAsync();

        // Assert
        session.Id.Should().NotBeEmpty();
        session.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        var savedSession = await context.UserSessions.FindAsync(session.Id);
        savedSession.Should().NotBeNull();
    }

    [Fact]
    public async Task GetByRefreshTokenHashAsync_ShouldReturnSessionWhenExists()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserSessionRepository(context);

        var tokenHash = new byte[32];
        Random.Shared.NextBytes(tokenHash);

        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IpAddress = "127.0.0.1"
        };

        await repository.AddAsync(session);
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetByRefreshTokenHashAsync(tokenHash);

        // Assert
        result.Should().NotBeNull();
        result!.RefreshTokenHash.Should().Equal(tokenHash);
    }

    [Fact]
    public async Task GetByRefreshTokenHashAsync_ShouldReturnNullForRevokedSession()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserSessionRepository(context);

        var tokenHash = new byte[32];
        Random.Shared.NextBytes(tokenHash);

        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            IsRevoked = true,
            IpAddress = "127.0.0.1"
        };

        await repository.AddAsync(session);
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetByRefreshTokenHashAsync(tokenHash);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByRefreshTokenHashAsync_ShouldReturnNullForExpiredSession()
    {
        // Arrange
        using var context = CreateInMemoryContext();
        var repository = new UserSessionRepository(context);

        var tokenHash = new byte[32];
        Random.Shared.NextBytes(tokenHash);

        var session = new UserSession
        {
            UserId = Guid.NewGuid(),
            RefreshTokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(-1), // Expired
            IpAddress = "127.0.0.1"
        };

        await repository.AddAsync(session);
        await context.SaveChangesAsync();

        // Act
        var result = await repository.GetByRefreshTokenHashAsync(tokenHash);

        // Assert
        result.Should().BeNull();
    }

}
