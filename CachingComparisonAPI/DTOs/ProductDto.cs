namespace CachingComparisonAPI.DTOs;

/// <summary>
/// Data Transfer Object returned to API consumers for product resources.
/// Decouples the HTTP response shape from the internal EF Core entity,
/// allowing the internal model to evolve independently of the public contract.
/// </summary>
public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
