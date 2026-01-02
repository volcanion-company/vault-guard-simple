using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace VaultGuard.Services.Auth;

/// <summary>
/// Interface for storing temporary two-factor authentication tokens.
/// </summary>
public interface ITwoFactorTokenStore
{
    /// <summary>
    /// Stores a 2FA token for a user.
    /// </summary>
    Task StoreTokenAsync(
        Guid userId, 
        string token, 
        DateTime expiry,
        string ipAddress,
        string? userAgent,
        string? deviceIdentifier,
        string? deviceName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves and removes a 2FA token for a user.
    /// </summary>
    Task<TwoFactorTokenData?> RetrieveAndRemoveTokenAsync(
        Guid userId, 
        string token,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a token exists and is valid.
    /// </summary>
    Task<bool> ValidateTokenAsync(
        Guid userId, 
        string token,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Data stored with a 2FA token.
/// </summary>
public record TwoFactorTokenData
{
    public required string Token { get; init; }
    public required DateTime Expiry { get; init; }
    public required string IpAddress { get; init; }
    public string? UserAgent { get; init; }
    public string? DeviceIdentifier { get; init; }
    public string? DeviceName { get; init; }
}

/// <summary>
/// Redis-based implementation of two-factor token store.
/// </summary>
public class RedisTwoFactorTokenStore : ITwoFactorTokenStore
{
    private readonly IDistributedCache _cache;
    private const string KeyPrefix = "2fa_token_";
    private static readonly TimeSpan DefaultExpiry = TimeSpan.FromMinutes(5);

    public RedisTwoFactorTokenStore(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task StoreTokenAsync(
        Guid userId,
        string token,
        DateTime expiry,
        string ipAddress,
        string? userAgent,
        string? deviceIdentifier,
        string? deviceName,
        CancellationToken cancellationToken = default)
    {
        var data = new TwoFactorTokenData
        {
            Token = token,
            Expiry = expiry,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            DeviceIdentifier = deviceIdentifier,
            DeviceName = deviceName
        };

        var cacheKey = GetCacheKey(userId, token);
        var serialized = JsonSerializer.Serialize(data);
        
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpiration = expiry
        };

        await _cache.SetStringAsync(cacheKey, serialized, options, cancellationToken);
    }

    public async Task<TwoFactorTokenData?> RetrieveAndRemoveTokenAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(userId, token);
        var serialized = await _cache.GetStringAsync(cacheKey, cancellationToken);

        if (string.IsNullOrEmpty(serialized))
        {
            return null;
        }

        // Remove token after retrieval (one-time use)
        await _cache.RemoveAsync(cacheKey, cancellationToken);

        var data = JsonSerializer.Deserialize<TwoFactorTokenData>(serialized);
        
        // Check if token has expired
        if (data?.Expiry < DateTime.UtcNow)
        {
            return null;
        }

        return data;
    }

    public async Task<bool> ValidateTokenAsync(
        Guid userId,
        string token,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = GetCacheKey(userId, token);
        var serialized = await _cache.GetStringAsync(cacheKey, cancellationToken);

        if (string.IsNullOrEmpty(serialized))
        {
            return false;
        }

        var data = JsonSerializer.Deserialize<TwoFactorTokenData>(serialized);
        return data?.Expiry >= DateTime.UtcNow;
    }

    private static string GetCacheKey(Guid userId, string token)
    {
        return $"{KeyPrefix}{userId}:{token}";
    }
}
