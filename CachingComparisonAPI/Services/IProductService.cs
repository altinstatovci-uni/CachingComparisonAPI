using CachingComparisonAPI.DTOs;

namespace CachingComparisonAPI.Services;

/// <summary>
/// Defines the business-logic contract for product operations.
/// Working through this interface rather than the concrete class
/// keeps controllers slim and enables straightforward mocking in tests.
/// </summary>
public interface IProductService
{
    /// <summary>Returns all products (served from Redis cache when available).</summary>
    Task<IEnumerable<ProductDto>> GetAllProductsAsync();

    /// <summary>Returns a single product by Id (served from Redis cache when available).</summary>
    Task<ProductDto?> GetProductByIdAsync(int id);

    /// <summary>Returns all products in the specified category.</summary>
    Task<IEnumerable<ProductDto>> GetProductsByCategoryAsync(string category);

    /// <summary>Creates a product and invalidates the stale "all products" cache entry.</summary>
    Task<ProductDto> CreateProductAsync(CreateProductDto dto);

    /// <summary>Updates a product and invalidates its individual and list cache entries.</summary>
    Task<ProductDto?> UpdateProductAsync(int id, UpdateProductDto dto);

    /// <summary>Deletes a product and invalidates its individual and list cache entries.</summary>
    Task<bool> DeleteProductAsync(int id);
}
