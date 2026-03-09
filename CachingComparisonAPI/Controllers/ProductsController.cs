using CachingComparisonAPI.DTOs;
using CachingComparisonAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace CachingComparisonAPI.Controllers;

/// <summary>
/// REST controller exposing CRUD operations on Product resources.
///
/// Endpoint summary:
///   GET    /api/products                      Returns all products (Redis cached).
///   GET    /api/products/{id}                 Returns one product by Id (Redis cached).
///   GET    /api/products/category/{category}  Returns products filtered by category.
///   POST   /api/products                      Creates a product; busts the list cache.
///   PUT    /api/products/{id}                 Updates a product; busts item + list cache.
///   DELETE /api/products/{id}                 Deletes a product; busts item + list cache.
///
/// The controller itself is intentionally thin — all caching and business logic
/// lives in ProductService to keep concerns separated and the controller testable.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    // ── GET /api/products ─────────────────────────────────────────────────────

    /// <summary>
    /// Returns all products.
    /// Results are served from Redis on a cache hit (typically sub-millisecond)
    /// or fetched from the database on a miss and then cached for 5 minutes.
    /// </summary>
    /// <returns>A list of all products.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll()
    {
        _logger.LogInformation("→ GET /api/products");
        var products = await _productService.GetAllProductsAsync();
        return Ok(products);
    }

    // ── GET /api/products/{id} ────────────────────────────────────────────────

    /// <summary>
    /// Returns a single product by its Id.
    /// Cached individually under the key "product_{id}" for 5 minutes.
    /// </summary>
    /// <param name="id">The product's primary key.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        _logger.LogInformation("→ GET /api/products/{Id}", id);
        var product = await _productService.GetProductByIdAsync(id);
        return product is null ? NotFound() : Ok(product);
    }

    // ── GET /api/products/category/{category} ─────────────────────────────────

    /// <summary>
    /// Returns all products in a given category.
    /// Not cached — useful as a control group in benchmarking experiments.
    /// </summary>
    /// <param name="category">
    /// Category name (e.g. "Electronics", "Clothing").
    /// URL-encode spaces: "Home%20%26%20Garden".
    /// </param>
    [HttpGet("category/{category}")]
    [ProducesResponseType(typeof(IEnumerable<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetByCategory(string category)
    {
        _logger.LogInformation("→ GET /api/products/category/{Category}", category);
        var products = await _productService.GetProductsByCategoryAsync(category);
        return Ok(products);
    }

    // ── POST /api/products ────────────────────────────────────────────────────

    /// <summary>Creates a new product and returns it with its generated Id.</summary>
    /// <param name="dto">Product creation payload.</param>
    [HttpPost]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var created = await _productService.CreateProductAsync(dto);

        // Returns HTTP 201 with a Location header pointing to the new resource.
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    // ── PUT /api/products/{id} ────────────────────────────────────────────────

    /// <summary>
    /// Fully replaces an existing product's fields.
    /// Invalidates the individual product cache and the full list cache.
    /// </summary>
    /// <param name="id">Id of the product to update.</param>
    /// <param name="dto">Updated product payload.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Update(int id, [FromBody] UpdateProductDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var updated = await _productService.UpdateProductAsync(id, dto);
        return updated is null ? NotFound() : Ok(updated);
    }

    // ── DELETE /api/products/{id} ─────────────────────────────────────────────

    /// <summary>
    /// Deletes a product by Id.
    /// Invalidates the individual product cache and the full list cache.
    /// </summary>
    /// <param name="id">Id of the product to delete.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(int id)
    {
        var deleted = await _productService.DeleteProductAsync(id);
        return deleted ? NoContent() : NotFound();
    }
}
