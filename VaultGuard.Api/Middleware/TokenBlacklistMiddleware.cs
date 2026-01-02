using System.IdentityModel.Tokens.Jwt;
using VaultGuard.Services.Auth;

namespace VaultGuard.Api.Middleware;

/// <summary>
/// Middleware to check if JWT tokens are blacklisted.
/// </summary>
public class TokenBlacklistMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TokenBlacklistMiddleware> _logger;

    public TokenBlacklistMiddleware(RequestDelegate next, ILogger<TokenBlacklistMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITokenBlacklistService blacklistService)
    {
        // Skip if no authorization header
        if (!context.Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            await _next(context);
            return;
        }

        var token = authHeader.ToString().Replace("Bearer ", "", StringComparison.OrdinalIgnoreCase);
        
        if (string.IsNullOrWhiteSpace(token))
        {
            await _next(context);
            return;
        }

        try
        {
            // Check if token itself is blacklisted
            if (await blacklistService.IsTokenBlacklistedAsync(token))
            {
                _logger.LogWarning("Blocked request with blacklisted token");
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    errorCode = "TOKEN_REVOKED",
                    message = "This token has been revoked."
                });
                return;
            }

            // Extract userId from token and check if user's tokens are blacklisted
            var handler = new JwtSecurityTokenHandler();
            if (handler.CanReadToken(token))
            {
                var jwtToken = handler.ReadJwtToken(token);
                var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "sub" || c.Type == "userId");
                
                if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
                {
                    if (await blacklistService.IsUserBlacklistedAsync(userId))
                    {
                        // Check if token was issued after the invalidation time
                        var issuedAt = jwtToken.IssuedAt;
                        var invalidationTime = await ((RedisTokenBlacklistService)blacklistService)
                            .GetUserInvalidationTimeAsync(userId);

                        if (invalidationTime.HasValue && issuedAt < invalidationTime.Value)
                        {
                            _logger.LogWarning("Blocked request with token issued before user invalidation. UserId: {UserId}", userId);
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            await context.Response.WriteAsJsonAsync(new
                            {
                                errorCode = "TOKEN_REVOKED",
                                message = "This token has been revoked due to security reasons."
                            });
                            return;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking token blacklist");
            // Continue on error to avoid breaking authentication
        }

        await _next(context);
    }
}

/// <summary>
/// Extension methods for token blacklist middleware.
/// </summary>
public static class TokenBlacklistMiddlewareExtensions
{
    public static IApplicationBuilder UseTokenBlacklist(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<TokenBlacklistMiddleware>();
    }
}
