using Bogus;
using CachingComparisonAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace CachingComparisonAPI.Data;

/// <summary>
/// Idempotent database seeder that populates the Products table with realistic
/// fake data using the Bogus library.
///
/// Research rationale:
/// 10,000 records create a meaningful dataset large enough to produce measurable
/// latency differences between a cached response (sub-millisecond Redis retrieval)
/// and an uncached response (full table scan + serialization), making benchmarking
/// results statistically significant.
/// </summary>
public static class ProductSeeder
{
    /// <summary>
    /// Total number of fake products to seed.
    /// Increase this value to stress-test cache memory limits.
    /// </summary>
    private const int SeedCount = 10_000;

    /// <summary>
    /// How many records to insert per SaveChanges call.
    /// Balances memory usage against database round-trip overhead.
    /// </summary>
    private const int BatchSize = 500;

    private static readonly string[] Categories =
    [
        "Electronics", "Clothing", "Books", "Home & Garden", "Sports",
        "Toys", "Food & Beverage", "Automotive", "Health & Beauty", "Office Supplies"
    ];

    /// <summary>
    /// Ensures the database is created and seeds it if no products exist.
    /// Safe to call on every startup — skips seeding when data already present.
    /// </summary>
    public static async Task SeedAsync(AppDbContext context, ILogger logger)
    {
        // Ensure schema is created (idempotent with SQLite / EnsureCreated)
        await context.Database.EnsureCreatedAsync();

        if (await context.Products.AnyAsync())
        {
            logger.LogInformation("Database already contains products — seeding skipped.");
            return;
        }

        logger.LogInformation("Seeding database with {Count} products (batch size: {BatchSize})…",
            SeedCount, BatchSize);

        // Bogus Faker generates realistic, locale-aware fake data.
        // A fixed Seed (42) makes generation deterministic across runs,
        // which is important for reproducible benchmark comparisons.
        var faker = new Faker<Product>()
            .UseSeed(42)
            .RuleFor(p => p.Name, f => f.Commerce.ProductName())
            .RuleFor(p => p.Category, f => f.PickRandom(Categories))
            .RuleFor(p => p.Price, f => f.Finance.Amount(1.00m, 9999.99m))
            .RuleFor(p => p.Description, f => f.Commerce.ProductDescription())
            .RuleFor(p => p.CreatedAt, f => f.Date.Past(3, DateTime.UtcNow));

        var products = faker.Generate(SeedCount);

        // Insert in batches to avoid excessive memory allocation from a single
        // large change-tracker graph while still being faster than row-by-row inserts.
        for (int i = 0; i < products.Count; i += BatchSize)
        {
            var batch = products.Skip(i).Take(BatchSize);
            await context.Products.AddRangeAsync(batch);
            await context.SaveChangesAsync();
        }

        logger.LogInformation("Seeding complete — {Count} products inserted.", SeedCount);
    }
}
