using System.Linq.Expressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using VaultGuard.Domain.Entities;

namespace VaultGuard.Infrastructure.Repositories;

/// <summary>
/// Cached decorator for UserRepository to reduce database queries.
/// </summary>
public class CachedUserRepository : IUserRepository
{
    private readonly IUserRepository _innerRepository;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedUserRepository> _logger;
    private readonly MemoryCacheEntryOptions _cacheOptions;

    private const string UserByIdKeyPrefix = "user_id_";
    private const string UserByEmailKeyPrefix = "user_email_";

    public CachedUserRepository(
        IUserRepository innerRepository,
        IMemoryCache cache,
        ILogger<CachedUserRepository> logger)
    {
        _innerRepository = innerRepository;
        _cache = cache;
        _logger = logger;

        // Configure cache expiration
        _cacheOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromMinutes(5))
            .SetSlidingExpiration(TimeSpan.FromMinutes(2))
            .SetSize(1); // Each entry counts as 1 towards the size limit
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"{UserByIdKeyPrefix}{id}";

        if (_cache.TryGetValue(cacheKey, out User? cachedUser))
        {
            _logger.LogDebug("Cache hit for User ID: {UserId}", id);
            return cachedUser;
        }

        _logger.LogDebug("Cache miss for User ID: {UserId}", id);
        var user = await _innerRepository.GetByIdAsync(id, cancellationToken);

        if (user != null)
        {
            _cache.Set(cacheKey, user, _cacheOptions);
        }

        return user;
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.ToUpperInvariant();
        var cacheKey = $"{UserByEmailKeyPrefix}{normalizedEmail}";

        if (_cache.TryGetValue(cacheKey, out User? cachedUser))
        {
            _logger.LogDebug("Cache hit for User Email: {Email}", email);
            return cachedUser;
        }

        _logger.LogDebug("Cache miss for User Email: {Email}", email);
        var user = await _innerRepository.GetByEmailAsync(email, cancellationToken);

        if (user != null)
        {
            _cache.Set(cacheKey, user, _cacheOptions);
            // Also cache by ID for consistency
            _cache.Set($"{UserByIdKeyPrefix}{user.Id}", user, _cacheOptions);
        }

        return user;
    }

    public async Task<User?> GetWithVaultAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Don't cache vault data as it's frequently updated
        return await _innerRepository.GetWithVaultAsync(userId, cancellationToken);
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        // Don't cache existence checks - lightweight query
        return await _innerRepository.EmailExistsAsync(email, cancellationToken);
    }

    public async Task<User?> GetByPasswordResetTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        // Don't cache token lookups - security-sensitive
        return await _innerRepository.GetByPasswordResetTokenAsync(token, cancellationToken);
    }

    public async Task<User?> GetByEmailVerificationTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        // Don't cache token lookups - security-sensitive
        return await _innerRepository.GetByEmailVerificationTokenAsync(token, cancellationToken);
    }

    // IRepository<User> implementation - delegate to inner repository

    public async Task<IEnumerable<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _innerRepository.GetAllAsync(cancellationToken);
    }

    public async Task<IEnumerable<User>> FindAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await _innerRepository.FindAsync(predicate, cancellationToken);
    }

    public async Task<User?> FindOneAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await _innerRepository.FindOneAsync(predicate, cancellationToken);
    }

    public async Task<bool> ExistsAsync(Expression<Func<User, bool>> predicate, CancellationToken cancellationToken = default)
    {
        return await _innerRepository.ExistsAsync(predicate, cancellationToken);
    }

    public async Task<int> CountAsync(Expression<Func<User, bool>>? predicate = null, CancellationToken cancellationToken = default)
    {
        return await _innerRepository.CountAsync(predicate, cancellationToken);
    }

    public async Task<User> AddAsync(User entity, CancellationToken cancellationToken = default)
    {
        var result = await _innerRepository.AddAsync(entity, cancellationToken);
        InvalidateUserCache(entity.Id, entity.Email);
        return result;
    }

    public async Task AddRangeAsync(IEnumerable<User> entities, CancellationToken cancellationToken = default)
    {
        await _innerRepository.AddRangeAsync(entities, cancellationToken);
        foreach (var entity in entities)
        {
            InvalidateUserCache(entity.Id, entity.Email);
        }
    }

    public void Update(User entity)
    {
        _innerRepository.Update(entity);
        InvalidateUserCache(entity.Id, entity.Email);
    }

    public void Remove(User entity)
    {
        _innerRepository.Remove(entity);
        InvalidateUserCache(entity.Id, entity.Email);
    }

    public void RemoveRange(IEnumerable<User> entities)
    {
        _innerRepository.RemoveRange(entities);
        foreach (var entity in entities)
        {
            InvalidateUserCache(entity.Id, entity.Email);
        }
    }

    public void HardDelete(User entity)
    {
        _innerRepository.HardDelete(entity);
        InvalidateUserCache(entity.Id, entity.Email);
    }

    public IQueryable<User> QueryIncludingDeleted()
    {
        return _innerRepository.QueryIncludingDeleted();
    }

    // Remove duplicate methods that were already defined above

    public async Task UpdateAsync(User entity, CancellationToken cancellationToken = default)
    {
        // Note: IRepository uses Update() (synchronous), but keeping this for backward compatibility
        _innerRepository.Update(entity);
        InvalidateUserCache(entity.Id, entity.Email);
    }

    public async Task DeleteAsync(User entity, CancellationToken cancellationToken = default)
    {
        // Note: IRepository uses Remove() (synchronous), but keeping this for backward compatibility
        _innerRepository.Remove(entity);
        InvalidateUserCache(entity.Id, entity.Email);
    }

    public IQueryable<User> Query()
    {
        return _innerRepository.Query();
    }

    private void InvalidateUserCache(Guid userId, string email)
    {
        var normalizedEmail = email.ToUpperInvariant();
        _cache.Remove($"{UserByIdKeyPrefix}{userId}");
        _cache.Remove($"{UserByEmailKeyPrefix}{normalizedEmail}");
        _logger.LogDebug("Invalidated cache for User ID: {UserId}, Email: {Email}", userId, email);
    }
}
