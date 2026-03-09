namespace CachingComparisonAPI.Caching;

/// <summary>
/// Abstraction for distributed caching operations.
///
/// Benefits of this interface:
/// 1. Decouples business logic from Redis specifics — a future experiment
///    could swap in an in-memory or Memcached implementation with zero
///    changes to the service layer.
/// 2. Makes unit testing trivial: services can be tested with a mock cache.
/// 3. Encapsulates serialisation, TTL management, and prefix-based removal
///    behind a clean, type-safe API.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Retrieves a strongly-typed value from the cache.
    /// Returns the default value (null for reference types) on a cache miss.
    /// </summary>
    Task<T?> GetAsync<T>(string key);

    /// <summary>
    /// Stores a value in the cache under the given key.
    /// Uses <paramref name="expiration"/> if provided, otherwise falls back
    /// to the service's configured default TTL.
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);

    /// <summary>Removes a single cache entry by its exact key.</summary>
    Task RemoveAsync(string key);

    /// <summary>
    /// Removes all cache entries whose keys start with the given prefix.
    /// Useful for invalidating a group of related entries (e.g. all per-page
    /// variants of a paginated list) with a single call.
    /// </summary>
    Task RemoveByPrefixAsync(string prefix);
}
