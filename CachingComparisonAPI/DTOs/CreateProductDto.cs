using System.ComponentModel.DataAnnotations;

namespace CachingComparisonAPI.DTOs;

/// <summary>
/// DTO for the POST /api/products endpoint.
/// Data annotations enforce API-boundary validation before any
/// database or cache interaction occurs.
/// </summary>
public class CreateProductDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [Range(0.01, 999999.99, ErrorMessage = "Price must be between 0.01 and 999,999.99")]
    public decimal Price { get; set; }

    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;
}
