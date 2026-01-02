using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace VaultGuard.Infrastructure.Data;

/// <summary>
/// Factory for creating VaultGuardDbContext instances at design-time for EF Core migrations.
/// </summary>
public class VaultGuardDbContextFactory : IDesignTimeDbContextFactory<VaultGuardDbContext>
{
    public VaultGuardDbContext CreateDbContext(string[] args)
    {
        // Build configuration from appsettings.json in the API project
        var configuration = new ConfigurationBuilder()
            .SetBasePath(System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "../VaultGuard.Api"))
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .Build();
        
        var optionsBuilder = new DbContextOptionsBuilder<VaultGuardDbContext>();
        
        // Read connection string from configuration
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found in configuration.");
        
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsqlOptions => npgsqlOptions.MigrationsAssembly("VaultGuard.Infrastructure"));

        return new VaultGuardDbContext(optionsBuilder.Options);
    }
}
