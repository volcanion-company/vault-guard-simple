using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using VaultGuard.Infrastructure.Data;

namespace VaultGuard.IntegrationTests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Add test configuration
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=test;Username=test;Password=test",
                ["ConnectionStrings:Redis"] = "",
                ["Jwt:SecretKey"] = "TestSecretKey123456789012345678901234567890123456789012345678901234567890",
                ["Jwt:Issuer"] = "VaultGuard.Test",
                ["Jwt:Audience"] = "VaultGuard.Test.Clients"
            });
        });
        
        builder.ConfigureServices(services =>
        {
            // Remove existing database registrations
            var descriptors = services.Where(
                d => d.ServiceType == typeof(DbContextOptions<VaultGuardDbContext>) ||
                     d.ServiceType == typeof(VaultGuardDbContext)).ToList();
            
            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            // Add in-memory database for testing
            services.AddDbContext<VaultGuardDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDatabase");
            });

            // Remove Redis
            services.RemoveAll(typeof(StackExchange.Redis.IConnectionMultiplexer));
        });

        builder.UseEnvironment("Testing");
    }
}
