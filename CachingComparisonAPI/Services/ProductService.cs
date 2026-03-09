using CachingComparisonAPI.Caching;
using CachingComparisonAPI.DTOs;
using CachingComparisonAPI.Models;
using CachingComparisonAPI.Repositories;

namespace CachingComparisonAPI.Services;

/// <summary>
/// Orchestrates product operations, implementing the server-side caching strategy.
///
/// ┌─────────────────────────────────────────────────────────────┐
/// │               Server-side Caching Flow (GET)                │
/// │                                                             │
/// │  Client → API → Check Redis ──HIT──→ Return cached JSON    │
/// │                      │                                      │
/// │                     MISS                                    │
/// │                      ↓                                      │
/// │               Query Database                                │
/// │                      ↓                                      │
/// │               Store in Redis (TTL: 5 min)                   │
/// │                      ↓                                      │
/// │                  Return data                                │
/// └─────────────────────────────────────────────────────────────┘
///
/// Cache invalidation (write operations):
/// Any mutation (create / update / delete) removes the affected cache
/// entries immediately so the next GET request fetches fresh data.
///
/// Cache key schema:
///   "products_all"       — full product list
///   "product_{id}"       — single product by primary key
/// </summary>
public class ProductService : IProductService
{
    // Centralised cache-key constants avoid magic strings spread across the codebase.
    internal const string AllProductsCacheKey = "products_all";
    internal const string ProductCacheKeyPrefix = "product_";

    /// <summary>
    /// How long a cached entry remains valid.
    /// Tuning this value is one of the key variables in the research experiment:
    /// a shorter TTL trades freshness for a higher cache-miss rate.
    /// </summary>
    private static readonly TimeSpan CacheExpiration = TimeSpan.FromMinutes(5);

    private readonly IProductRepository _repository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository repository,
        ICacheService cacheService,
        ILogger<ProductService> logger)
    {
        _repository = repository;
        _cacheService = cacheService;
        _logger = logger;
    }

    // ── Read operations (with caching) ────────────────────────────────────────

    /// <inheritdoc/>
    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        // Step 1 — Check Redis
        var cached = await _cacheService.GetAsync<List<ProductDto>>(AllProductsCacheKey);
        if (cached is not null)
            return cached;

        // Step 2 — Cache miss: query database
        _logger.LogInformation("[Service] Cache miss for '{Key}' — hitting database.", AllProductsCacheKey);

        var products = await _repository.GetAllAsync();
        var dtos = products.Select(MapToDto).ToList();

        // Step 3 — Populate cache for subsequent requests
        await _cacheService.SetAsync(AllProductsCacheKey, dtos, CacheExpiration);

        return dtos;
    }

    /// <inheritdoc/>
    public async Task<ProductDto?> GetProductByIdAsync(int id)
    {
        var key = $"{ProductCacheKeyPrefix}{id}";

        // Step 1 — Check Redis
        var cached = await _cacheService.GetAsync<ProductDto>(key);
        if (cached is not null)
            return cached;

        // Step 2 — Cache miss: query database
        _logger.LogInformation("[Service] Cache miss for '{Key}' — hitting database.", key);

        var product = await _repository.GetByIdAsync(id);
        if (product is null) return null;

        var dto = MapToDto(product);

        // Step 3 — Populate cache
        await _cacheService.SetAsync(key, dto, CacheExpiration);

        return dto;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Category results are not cached in this implementation to keep the
    /// example focused on the two main endpoints under study. Extending this
    /// with "products_category_{category}" keys is straightforward.
    /// </remarks>
    public async Task<IEnumerable<ProductDto>> GetProductsByCategoryAsync(string category)
    {
        var products = await _repository.GetByCategoryAsync(category);
        return products.Select(MapToDto);
    }

    // ── Write operations (with cache invalidation) ────────────────────────────

    /// <inheritdoc/>
    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Category = dto.Category,
            Price = dto.Price,
            Description = dto.Description
        };

        var created = await _repository.CreateAsync(product);

        // A new product means the cached list is now stale — bust it.
        await _cacheService.RemoveAsync(AllProductsCacheKey);
        _logger.LogInformation(
            "[Service] Cache invalidated '{Key}' after product created (id={Id}).",
            AllProductsCacheKey, created.Id);

        return MapToDto(created);
    }

    /// <inheritdoc/>
    public async Task<ProductDto?> UpdateProductAsync(int id, UpdateProductDto dto)
    {
        var product = new Product
        {
            Name = dto.Name,
            Category = dto.Category,
            Price = dto.Price,
            Description = dto.Description
        };

        var updated = await _repository.UpdateAsync(id, product);
        if (updated is null) return null;

        // Invalidate both the specific item and the full list.
        var itemKey = $"{ProductCacheKeyPrefix}{id}";
        await _cacheService.RemoveAsync(itemKey);
        await _cacheService.RemoveAsync(AllProductsCacheKey);

        _logger.LogInformation(
            "[Service] Cache invalidated '{ItemKey}' and '{ListKey}' after product updated (id={Id}).",
            itemKey, AllProductsCacheKey, id);

        return MapToDto(updated);
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteProductAsync(int id)
    {
        var deleted = await _repository.DeleteAsync(id);
        if (!deleted) return false;

        var itemKey = $"{ProductCacheKeyPrefix}{id}";
        await _cacheService.RemoveAsync(itemKey);
        await _cacheService.RemoveAsync(AllProductsCacheKey);

        _logger.LogInformation(
            "[Service] Cache invalidated '{ItemKey}' and '{ListKey}' after product deleted (id={Id}).",
            itemKey, AllProductsCacheKey, id);

        return true;
    }

    // ── Mapping ───────────────────────────────────────────────────────────────

    private static ProductDto MapToDto(Product p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Category = p.Category,
        Price = p.Price,
        Description = p.Description,
        CreatedAt = p.CreatedAt
    };
}
