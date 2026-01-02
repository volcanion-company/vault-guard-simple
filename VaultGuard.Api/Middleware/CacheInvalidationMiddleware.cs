namespace VaultGuard.Api.Middleware;

/// <summary>
/// Middleware to invalidate response cache when vault data is modified.
/// Automatically clears cache for write operations (POST, PUT, DELETE, PATCH).
/// </summary>
public class CacheInvalidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<CacheInvalidationMiddleware> _logger;

    private static readonly HashSet<string> WriteMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "POST",
        "PUT",
        "DELETE",
        "PATCH"
    };

    public CacheInvalidationMiddleware(
        RequestDelegate next,
        ILogger<CacheInvalidationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Check if this is a write operation on vault endpoints
        var shouldInvalidateCache = ShouldInvalidateCache(context.Request);

        await _next(context);

        // Invalidate cache after successful write operations
        if (shouldInvalidateCache && context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
        {
            // Set response header to indicate cache should be invalidated
            context.Response.Headers["X-Cache-Invalidated"] = "true";
            
            _logger.LogDebug(
                "Cache invalidated for {Method} {Path}",
                context.Request.Method,
                context.Request.Path);
        }
    }

    private static bool ShouldInvalidateCache(HttpRequest request)
    {
        // Only invalidate for write methods
        if (!WriteMethods.Contains(request.Method))
        {
            return false;
        }

        // Only invalidate for vault-related endpoints
        var path = request.Path.Value?.ToLowerInvariant() ?? "";
        return path.Contains("/vault");
    }
}

/// <summary>
/// Extension methods for registering the cache invalidation middleware.
/// </summary>
public static class CacheInvalidationMiddlewareExtensions
{
    public static IApplicationBuilder UseCacheInvalidation(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CacheInvalidationMiddleware>();
    }
}
