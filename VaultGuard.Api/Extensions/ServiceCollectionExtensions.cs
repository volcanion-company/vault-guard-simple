using System.Text;
using System.Threading.Channels;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using VaultGuard.Api.Middleware;
using VaultGuard.Api.Observability;
using VaultGuard.Domain.Entities;
using VaultGuard.Infrastructure.Data;
using VaultGuard.Infrastructure.Repositories;
using VaultGuard.Infrastructure.UnitOfWork;
using VaultGuard.Services.Audit;
using VaultGuard.Services.Auth;
using VaultGuard.Services.Configuration;
using VaultGuard.Services.Cryptography;
using VaultGuard.Services.Vault;

namespace VaultGuard.Api.Extensions;

/// <summary>
/// Extension methods for service registration.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddVaultGuardServices(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Memory cache
        services.AddMemoryCache(options =>
        {
            options.SizeLimit = 1000; // Limit cache entries
        });

        // Distributed cache (Redis)
        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrEmpty(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "VaultGuard_";
            });
        }
        else
        {
            // Fallback to in-memory distributed cache for development
            services.AddDistributedMemoryCache();
        }

        // Database
        services.AddDbContext<VaultGuardDbContext>(options =>
        {
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions =>
                {
                    // Enable retry on failure with exponential backoff
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorCodesToAdd: null);
                    npgsqlOptions.CommandTimeout(30);
                });
            
            // Enable sensitive logging only in development
            #if DEBUG
            options.EnableSensitiveDataLogging();
            options.EnableDetailedErrors();
            #endif
        });

        // Repositories
        // Register UserRepository with caching decorator
        services.AddScoped<UserRepository>();
        services.AddScoped<IUserRepository>(sp =>
        {
            var innerRepo = sp.GetRequiredService<UserRepository>();
            var cache = sp.GetRequiredService<IMemoryCache>();
            var logger = sp.GetRequiredService<ILogger<CachedUserRepository>>();
            return new CachedUserRepository(innerRepo, cache, logger);
        });
        
        services.AddScoped<IVaultRepository, VaultRepository>();
        services.AddScoped<IVaultItemRepository, VaultItemRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IRepository<VaultFolder>, Repository<VaultFolder>>();
        services.AddScoped<IRepository<VaultItemHistory>, Repository<VaultItemHistory>>();

        // Unit of Work
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Services
        services.AddScoped<ICryptographyService, CryptographyService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISessionService, SessionService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IVaultService, VaultService>();
        services.AddScoped<ITwoFactorService, TwoFactorService>();
        services.AddScoped<ITwoFactorTokenStore, RedisTwoFactorTokenStore>();
        services.AddScoped<ITokenBlacklistService, RedisTokenBlacklistService>();
        services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();
        
        // Audit service with optional background queue injection
        services.AddScoped<IAuditService>(sp =>
        {
            var auditLogRepository = sp.GetRequiredService<IAuditLogRepository>();
            var unitOfWork = sp.GetRequiredService<IUnitOfWork>();
            var logger = sp.GetRequiredService<ILogger<AuditService>>();
            var correlationIdAccessor = sp.GetRequiredService<ICorrelationIdAccessor>();
            var backgroundService = sp.GetService<VaultGuard.Api.BackgroundServices.AuditLogBackgroundService>();
            
            return new AuditService(
                auditLogRepository, 
                unitOfWork, 
                logger, 
                correlationIdAccessor,
                backgroundService?.Writer);
        });

        // Configuration
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        return services;
    }

    public static IServiceCollection AddVaultGuardAuthentication(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
            ?? throw new InvalidOperationException("JWT settings not configured.");

        // Validate JWT secret key length for security
        if (jwtSettings.SecretKey.Length < 64)
        {
            throw new InvalidOperationException(
                "JWT secret key must be at least 64 characters for security. " +
                $"Current length: {jwtSettings.SecretKey.Length}");
        }

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidAudience = jwtSettings.Audience,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey)),
                ClockSkew = TimeSpan.FromMinutes(1)
            };

            options.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = context =>
                {
                    if (context.Exception is SecurityTokenExpiredException)
                    {
                        context.Response.Headers.Append("Token-Expired", "true");
                    }
                    return Task.CompletedTask;
                }
            };
        });

        services.AddAuthorization();

        return services;
    }

    public static IServiceCollection AddVaultGuardObservability(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Custom metrics
        services.AddSingleton<VaultGuardMetrics>();

        // OpenTelemetry
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(serviceName: "VaultGuard", serviceVersion: "1.0.0"))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                {
                    options.RecordException = true;
                    options.Filter = ctx => 
                        !ctx.Request.Path.StartsWithSegments("/health") &&
                        !ctx.Request.Path.StartsWithSegments("/metrics");
                })
                .AddHttpClientInstrumentation()
                .AddSource(VaultGuardActivitySource.Name))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddMeter(VaultGuardMetrics.MeterName)
                .AddPrometheusExporter());

        return services;
    }

    public static IServiceCollection AddVaultGuardCors(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() 
            ?? ["http://localhost:3000"];

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()
                    .WithExposedHeaders("X-Correlation-ID", "Token-Expired");
            });
        });

        return services;
    }
}
