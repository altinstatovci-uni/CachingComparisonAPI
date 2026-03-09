using CachingComparisonAPI.Models;

namespace CachingComparisonAPI.Repositories;

/// <summary>
/// Defines data-access operations for the Product entity.
/// The repository pattern isolates EF Core from the service layer,
/// making it straightforward to mock database calls in unit tests
/// and swap the underlying storage technology if needed.
/// </summary>
public interface IProductRepository
{
    /// <summary>Fetches all products from the database.</summary>
    Task<IEnumerable<Product>> GetAllAsync();

    /// <summary>Fetches a single product by primary key; returns null if not found.</summary>
    Task<Product?> GetByIdAsync(int id);

    /// <summary>Fetches all products that belong to a given category.</summary>
    Task<IEnumerable<Product>> GetByCategoryAsync(string category);

    /// <summary>Persists a new product and returns the saved entity (with generated Id).</summary>
    Task<Product> CreateAsync(Product product);

    /// <summary>Updates an existing product; returns the updated entity, or null if not found.</summary>
    Task<Product?> UpdateAsync(int id, Product updated);

    /// <summary>Deletes a product by Id; returns true if deleted, false if not found.</summary>
    Task<bool> DeleteAsync(int id);
}
