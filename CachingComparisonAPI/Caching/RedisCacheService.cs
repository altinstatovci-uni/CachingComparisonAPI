using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace CachingComparisonAPI.Caching;

/// <summary>
/// Redis-backed implementation of ICacheService, built on top of
/// ASP.NET Core's IDistributedCache abstraction with StackExchange.Redis
/// as the underlying provider.
///
/// Serialisation strategy:
/// Objects are JSON-serialised (camelCase) before being stored as UTF-8
/// strings in Redis. This makes cache entries human-readable via redis-cli,
/// which is useful during benchmarking and debugging sessions.
///
/// Research context — Server-side caching pattern:
///   Request → API Server → [Redis HIT? return] → [MISS → DB → cache → return]
///   The client is unaware of the cache; every request goes to the server.
///   Compare with client-side caching where the browser/client stores responses
///   and avoids round-trips entirely using HTTP Cache-Control / ETag headers.
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<RedisCacheService> _logger;

    /// <summary>
    /// Default TTL applied when the caller does not specify an expiration.
    /// 5 minutes is a reasonable starting point; adjust during experiments
    /// to observe how TTL length affects cache-hit ratio and data freshness.
    /// </summary>
    public static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(5);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger)
    {
        _cache = cache;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<T?> GetAsync<T>(string key)
    {
        var data = await _cache.GetStringAsync(key);

        if (data is null)
        {
            // Cache MISS — caller should query the database and then call SetAsync
            _logger.LogInformation("[Cache] MISS  key={Key}", key);
            return default;
        }

        // Cache HIT — deserialise and return without touching the database
        _logger.LogInformation("[Cache] HIT   key={Key}", key);
        return JsonSerializer.Deserialize<T>(data, JsonOptions);
    }

    /// <inheritdoc/>
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        var ttl = expiration ?? DefaultExpiration;
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttl
        };

        var serialized = JsonSerializer.Serialize(value, JsonOptions);
        await _cache.SetStringAsync(key, serialized, options);

        _logger.LogInformation("[Cache] SET   key={Key} ttl={Ttl}", key, ttl);
    }

    /// <inheritdoc/>
    public async Task RemoveAsync(string key)
    {
        await _cache.RemoveAsync(key);
        _logger.LogInformation("[Cache] DEL   key={Key}", key);
    }

    /// <inheritdoc/>
    public async Task RemoveByPrefixAsync(string prefix)
    {
        // IDistributedCache does not expose a SCAN/pattern-delete API.
        // For this research project the prefix IS the full key for the known
        // aggregate entries. In a production system with dynamic pagination keys
        // you would use StackExchange.Redis IServer.KeysAsync directly.
        await _cache.RemoveAsync(prefix);
        _logger.LogInformation("[Cache] DEL   prefix={Prefix}", prefix);
    }
}
