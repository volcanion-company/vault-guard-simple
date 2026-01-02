using Microsoft.Extensions.Caching.Distributed;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Interface for managing JWT token blacklist (revocation).
/// </summary>
public interface ITokenBlacklistService
{
    /// <summary>
    /// Adds a token to the blacklist.
    /// </summary>
    Task BlacklistTokenAsync(string token, DateTime expiresAt, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a token is blacklisted.
    /// </summary>
    Task<bool> IsTokenBlacklistedAsync(string token, CancellationToken cancellationToken = default);

    /// <summary>
    /// Blacklists all tokens for a user (e.g., on password change).
    /// </summary>
    Task BlacklistAllUserTokensAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if any tokens for a user are blacklisted.
    /// </summary>
    Task<bool> IsUserBlacklistedAsync(Guid userId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Redis-based implementation of token blacklist service.
/// </summary>
public class RedisTokenBlacklistService : ITokenBlacklistService
{
    private readonly IDistributedCache _cache;
    private const string TokenBlacklistPrefix = "blacklist_token_";
    private const string UserBlacklistPrefix = "blacklist_user_";

    public RedisTokenBlacklistService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task BlacklistTokenAsync(string token, DateTime expiresAt, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetTokenCacheKey(token);
        var timeUntilExpiry = expiresAt - DateTime.UtcNow;

        if (timeUntilExpiry > TimeSpan.Zero)
        {
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpiration = expiresAt
            };

            // Store a simple flag - we only care about existence
            await _cache.SetStringAsync(cacheKey, "1", options, cancellationToken);
        }
    }

    public async Task<bool> IsTokenBlacklistedAsync(string token, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetTokenCacheKey(token);
        var value = await _cache.GetStringAsync(cacheKey, cancellationToken);
        return !string.IsNullOrEmpty(value);
    }

    public async Task BlacklistAllUserTokensAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetUserCacheKey(userId);
        
        // Store the timestamp when all tokens were invalidated
        // Tokens issued before this time are considered blacklisted
        var options = new DistributedCacheEntryOptions
        {
            // Keep this for 30 days (max refresh token lifetime)
            AbsoluteExpiration = DateTimeOffset.UtcNow.AddDays(30)
        };

        var invalidationTime = DateTime.UtcNow.Ticks.ToString();
        await _cache.SetStringAsync(cacheKey, invalidationTime, options, cancellationToken);
    }

    public async Task<bool> IsUserBlacklistedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetUserCacheKey(userId);
        var value = await _cache.GetStringAsync(cacheKey, cancellationToken);
        return !string.IsNullOrEmpty(value);
    }

    /// <summary>
    /// Gets the invalidation time for a user (when all their tokens were blacklisted).
    /// </summary>
    public async Task<DateTime?> GetUserInvalidationTimeAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetUserCacheKey(userId);
        var value = await _cache.GetStringAsync(cacheKey, cancellationToken);
        
        if (string.IsNullOrEmpty(value))
            return null;

        if (long.TryParse(value, out var ticks))
            return new DateTime(ticks, DateTimeKind.Utc);

        return null;
    }

    private static string GetTokenCacheKey(string token)
    {
        // Use a hash of the token to avoid storing full JWT
        var tokenHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(token)));
        return $"{TokenBlacklistPrefix}{tokenHash}";
    }

    private static string GetUserCacheKey(Guid userId)
    {
        return $"{UserBlacklistPrefix}{userId}";
    }
}
