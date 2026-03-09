using System.Diagnostics;
using CachingComparisonAPI.Data;
using CachingComparisonAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace CachingComparisonAPI.Repositories;

/// <summary>
/// Entity Framework Core implementation of IProductRepository.
///
/// Performance instrumentation:
/// Each read operation is wrapped with a Stopwatch and its elapsed time is
/// logged. When analysing benchmark data, these log lines reveal the
/// "cold" (cache-miss) database cost vs. the "hot" (cache-hit) Redis cost,
/// which is the central comparison of this research project.
/// </summary>
public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProductRepository> _logger;

    public ProductRepository(AppDbContext context, ILogger<ProductRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Product>> GetAllAsync()
    {
        var sw = Stopwatch.StartNew();
        // AsNoTracking skips change-tracking overhead — safe for read-only projections.
        var products = await _context.Products.AsNoTracking().ToListAsync();
        sw.Stop();

        _logger.LogInformation(
            "[DB] GetAllAsync — {Count} rows in {ElapsedMs}ms",
            products.Count, sw.ElapsedMilliseconds);

        return products;
    }

    /// <inheritdoc/>
    public async Task<Product?> GetByIdAsync(int id)
    {
        var sw = Stopwatch.StartNew();
        var product = await _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
        sw.Stop();

        _logger.LogInformation(
            "[DB] GetByIdAsync(id={Id}) — {Result} in {ElapsedMs}ms",
            id, product is null ? "NOT FOUND" : "found", sw.ElapsedMilliseconds);

        return product;
    }

    /// <inheritdoc/>
    public async Task<IEnumerable<Product>> GetByCategoryAsync(string category)
    {
        var sw = Stopwatch.StartNew();
        var products = await _context.Products
            .AsNoTracking()
            .Where(p => p.Category == category)
            .ToListAsync();
        sw.Stop();

        _logger.LogInformation(
            "[DB] GetByCategoryAsync(category={Category}) — {Count} rows in {ElapsedMs}ms",
            category, products.Count, sw.ElapsedMilliseconds);

        return products;
    }

    /// <inheritdoc/>
    public async Task<Product> CreateAsync(Product product)
    {
        product.CreatedAt = DateTime.UtcNow;
        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        return product;
    }

    /// <inheritdoc/>
    public async Task<Product?> UpdateAsync(int id, Product updated)
    {
        var existing = await _context.Products.FindAsync(id);
        if (existing is null) return null;

        existing.Name = updated.Name;
        existing.Category = updated.Category;
        existing.Price = updated.Price;
        existing.Description = updated.Description;

        await _context.SaveChangesAsync();
        return existing;
    }

    /// <inheritdoc/>
    public async Task<bool> DeleteAsync(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null) return false;

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
        return true;
    }
}
