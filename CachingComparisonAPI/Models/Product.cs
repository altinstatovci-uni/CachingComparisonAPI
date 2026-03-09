namespace CachingComparisonAPI.Models;

/// <summary>
/// Core entity representing a product in the system.
/// This model is persisted via Entity Framework Core and serves as the
/// primary data unit for all caching benchmarks in this research project.
/// </summary>
public class Product
{
    public int Id { get; set; }

    /// <summary>Product display name (e.g. "Ergonomic Steel Chair").</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Product category used for filtered queries (e.g. "Electronics").</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Unit price in USD.</summary>
    public decimal Price { get; set; }

    /// <summary>Long-form marketing description of the product.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>UTC timestamp when the record was created.</summary>
    public DateTime CreatedAt { get; set; }
}
