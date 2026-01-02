using System.Threading.RateLimiting;
using Asp.Versioning;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Scalar.AspNetCore;
using Serilog;
using VaultGuard.Api.BackgroundServices;
using VaultGuard.Api.Configuration;
using VaultGuard.Api.Extensions;
using VaultGuard.Api.Middleware;

// Configure Serilog early for bootstrap logging
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

Log.Information("Starting VaultGuard API");

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel limits
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 10 * 1024 * 1024; // 10MB
    options.Limits.MaxRequestHeadersTotalSize = 32 * 1024; // 32KB
    options.Limits.MaxRequestLineSize = 8 * 1024; // 8KB
});

// Validate configuration early
ConfigurationValidator.ValidateConfiguration(builder.Configuration, builder.Environment);

// Configure Serilog
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    .Enrich.WithProperty("Application", "VaultGuard")
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/vaultguard-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}"));

// Add services
builder.Services.AddControllers();

// Response Caching
builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 1024 * 1024; // 1MB max cache size per response
    options.SizeLimit = 100 * 1024 * 1024; // 100MB total cache size
});

// FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// API Versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("X-Api-Version"),
        new QueryStringApiVersionReader("api-version"));
});

builder.Services.AddOpenApi();
builder.Services.AddResiliencePolicies(); // Circuit breaker and retry policies
builder.Services.AddVaultGuardServices(builder.Configuration);
builder.Services.AddVaultGuardAuthentication(builder.Configuration);
builder.Services.AddVaultGuardObservability(builder.Configuration);
builder.Services.AddVaultGuardCors(builder.Configuration);

// Health Checks
if (builder.Environment.EnvironmentName == "Testing")
{
    // Simple health check for testing
    builder.Services.AddHealthChecks()
        .AddCheck("test", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy("Test environment"));
}
else
{
    var healthChecksBuilder = builder.Services.AddHealthChecks()
        .AddNpgSql(
            builder.Configuration.GetConnectionString("DefaultConnection")!,
            name: "database",
            tags: new[] { "db", "sql", "postgresql" });

    var redisConnection = builder.Configuration.GetConnectionString("Redis");
    if (!string.IsNullOrEmpty(redisConnection))
    {
        healthChecksBuilder.AddRedis(
            redisConnection,
            name: "redis",
            tags: new[] { "cache", "redis" });
    }
}

// Background services
builder.Services.AddSingleton<AuditLogBackgroundService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<AuditLogBackgroundService>());
builder.Services.AddHostedService<SessionCleanupService>();

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("auth", config =>
    {
        config.PermitLimit = 5;
        config.Window = TimeSpan.FromMinutes(1);
        config.QueueLimit = 0;
    });

    options.AddFixedWindowLimiter("api", config =>
    {
        config.PermitLimit = 100;
        config.Window = TimeSpan.FromMinutes(1);
        config.QueueLimit = 10;
    });
});

var app = builder.Build();

// Configure pipeline
app.UseExceptionHandling();
app.UseCorrelationId();
app.UseRequestResponseLogging(); // Structured request/response logging
app.UseSecurityHeaders();

// HSTS (HTTP Strict Transport Security)
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();

app.UseSerilogRequestLogging(options =>
{
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.FirstOrDefault());
        diagnosticContext.Set("ClientIP", httpContext.Connection.RemoteIpAddress?.ToString());
    };
});

// OpenAPI / Scalar UI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("VaultGuard API");
    });
}

app.UseCors();
app.UseResponseCaching(); // Response caching for GET requests
app.UseCacheInvalidation(); // Invalidate cache on write operations
app.UseAuthentication();
app.UseTokenBlacklist(); // Check token blacklist after authentication
app.UseAuthorization();
app.UseRateLimiter();

// Prometheus metrics endpoint
app.UseOpenTelemetryPrometheusScrapingEndpoint();

// Map controllers with rate limiting
app.MapControllers()
    .RequireRateLimiting("api");

// Health checks
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            timestamp = DateTime.UtcNow,
            duration = report.TotalDuration,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration,
                tags = e.Value.Tags
            })
        });
        await context.Response.WriteAsync(result);
    }
}).ExcludeFromDescription();

// Readiness probe (for Kubernetes)
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("db") || check.Tags.Contains("cache")
}).ExcludeFromDescription();

// Liveness probe (for Kubernetes)
app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = _ => false // Just checks if app is running
}).ExcludeFromDescription();

Log.Information("VaultGuard API started successfully");
Log.Information("Scalar API documentation available at: /scalar/v1");

try
{
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

// Make the implicit Program class public for integration tests
public partial class Program { }