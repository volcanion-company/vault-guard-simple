namespace VaultGuard.Api.Configuration;

/// <summary>
/// Validates application configuration on startup.
/// </summary>
public static class ConfigurationValidator
{
    private const string PlaceholderJwtSecret = "REPLACE_WITH_AT_LEAST_64_CHARACTER_SECRET_KEY_FOR_PRODUCTION_USE_ONLY";
    private const string PlaceholderPassword = "postgres";

    /// <summary>
    /// Validates critical configuration values to ensure placeholders are replaced in production.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="environment">The hosting environment.</param>
    /// <exception cref="InvalidOperationException">Thrown when placeholder values are detected in production.</exception>
    public static void ValidateConfiguration(IConfiguration configuration, IHostEnvironment environment)
    {
        // Skip validation for test environment
        if (environment.EnvironmentName == "Testing")
        {
            return;
        }
        
        var errors = new List<string>();

        // Validate JWT Secret Key
        var jwtSecretKey = configuration["JwtSettings:SecretKey"];
        if (string.IsNullOrWhiteSpace(jwtSecretKey))
        {
            errors.Add("JWT SecretKey is missing in configuration.");
        }
        else if (jwtSecretKey == PlaceholderJwtSecret)
        {
            errors.Add("JWT SecretKey contains placeholder value. Replace with a secure secret key (64+ characters).");
        }
        else if (jwtSecretKey.Length < 64)
        {
            errors.Add($"JWT SecretKey is too short ({jwtSecretKey.Length} characters). Must be at least 64 characters.");
        }

        // Validate Database Password in production
        if (environment.IsProduction())
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                if (connectionString.Contains($"Password={PlaceholderPassword}", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add("Database connection string contains placeholder password 'postgres'. Replace with a secure password in production.");
                }

                if (connectionString.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
                    connectionString.Contains("127.0.0.1"))
                {
                    errors.Add("Database connection string points to localhost in production. Update to production database server.");
                }
            }

            // Validate AllowedHosts
            var allowedHosts = configuration["AllowedHosts"];
            if (allowedHosts == "*")
            {
                errors.Add("AllowedHosts is set to '*' (allow all) in production. Specify explicit allowed hosts.");
            }
        }

        // Validate CORS origins
        var corsOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        if (corsOrigins != null && corsOrigins.Any())
        {
            if (environment.IsProduction())
            {
                var localhostOrigins = corsOrigins.Where(o =>
                    o.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
                    o.Contains("127.0.0.1")).ToList();

                if (localhostOrigins.Count != 0)
                {
                    errors.Add($"CORS AllowedOrigins contains localhost addresses in production: {string.Join(", ", localhostOrigins)}");
                }
            }
        }

        if (errors.Any())
        {
            var errorMessage = $"Configuration validation failed:{Environment.NewLine}{string.Join(Environment.NewLine, errors.Select(e => $"  - {e}"))}";
            throw new InvalidOperationException(errorMessage);
        }
    }
}
