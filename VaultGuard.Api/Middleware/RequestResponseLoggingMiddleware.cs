using System.Diagnostics;

namespace VaultGuard.Api.Middleware;

/// <summary>
/// Middleware for logging HTTP requests and responses with structured data.
/// Does not log sensitive data like passwords, tokens, or vault content.
/// </summary>
public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;
    
    private static readonly HashSet<string> SensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Cookie",
        "Set-Cookie",
        "X-Api-Key"
    };

    private static readonly HashSet<string> SensitivePaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/login",
        "/api/auth/register",
        "/api/auth/password"
    };

    public RequestResponseLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var startTime = Stopwatch.GetTimestamp();
        var correlationId = GetOrCreateCorrelationId(context);
        
        // Skip logging for health check and static files
        if (ShouldSkipLogging(context.Request.Path))
        {
            await _next(context);
            return;
        }

        var userId = GetUserId(context);
        var requestPath = context.Request.Path.Value ?? "/";
        var requestMethod = context.Request.Method;
        var queryString = GetSafeQueryString(context.Request.QueryString);

        try
        {
            await _next(context);
        }
        finally
        {
            var elapsed = Stopwatch.GetElapsedTime(startTime);
            var statusCode = context.Response.StatusCode;

            // Log with structured data
            using (_logger.BeginScope(new Dictionary<string, object>
            {
                ["CorrelationId"] = correlationId,
                ["UserId"] = userId ?? "anonymous",
                ["Method"] = requestMethod,
                ["Path"] = requestPath,
                ["QueryString"] = queryString,
                ["StatusCode"] = statusCode,
                ["DurationMs"] = elapsed.TotalMilliseconds,
                ["UserAgent"] = GetUserAgent(context)
            }))
            {
                var logLevel = GetLogLevel(statusCode);
                _logger.Log(logLevel, 
                    "HTTP {Method} {Path} responded {StatusCode} in {DurationMs}ms",
                    requestMethod, requestPath, statusCode, elapsed.TotalMilliseconds);
            }
        }
    }

    private static string GetOrCreateCorrelationId(HttpContext context)
    {
        // Try to get correlation ID from header
        if (context.Request.Headers.TryGetValue("X-Correlation-ID", out var correlationId) 
            && !string.IsNullOrEmpty(correlationId))
        {
            return correlationId.ToString();
        }

        // Generate new correlation ID
        var newCorrelationId = Guid.NewGuid().ToString();
        context.Response.Headers["X-Correlation-ID"] = newCorrelationId;
        return newCorrelationId;
    }

    private static string? GetUserId(HttpContext context)
    {
        return context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    }

    private static string GetSafeQueryString(QueryString queryString)
    {
        if (!queryString.HasValue)
        {
            return string.Empty;
        }

        // Don't log query string for sensitive paths
        return "[redacted]";
    }

    private static string GetUserAgent(HttpContext context)
    {
        return context.Request.Headers["User-Agent"].ToString() ?? "unknown";
    }

    private static bool ShouldSkipLogging(PathString path)
    {
        var pathValue = path.Value?.ToLowerInvariant() ?? "";
        
        return pathValue.StartsWith("/health") ||
               pathValue.StartsWith("/swagger") ||
               pathValue.StartsWith("/_framework") ||
               pathValue.StartsWith("/css") ||
               pathValue.StartsWith("/js");
    }

    private static LogLevel GetLogLevel(int statusCode)
    {
        return statusCode switch
        {
            >= 500 => LogLevel.Error,
            >= 400 => LogLevel.Warning,
            _ => LogLevel.Information
        };
    }
}

/// <summary>
/// Extension methods for registering the request/response logging middleware.
/// </summary>
public static class RequestResponseLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestResponseLoggingMiddleware>();
    }
}
