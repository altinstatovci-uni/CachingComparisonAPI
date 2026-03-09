using CachingComparisonAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace CachingComparisonAPI.Data;

/// <summary>
/// Entity Framework Core DbContext for the CachingComparisonAPI.
///
/// Manages the database connection lifetime and entity configuration.
/// Uses Fluent API in OnModelCreating to keep the Product model free
/// of EF-specific data annotations (clean domain model principle).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(p => p.Category)
                .IsRequired()
                .HasMaxLength(100);

            // Explicit decimal precision prevents EF warnings and controls storage size.
            entity.Property(p => p.Price)
                .HasColumnType("decimal(18,2)");

            entity.Property(p => p.Description)
                .HasMaxLength(2000);

            entity.Property(p => p.CreatedAt)
                .IsRequired();

            // Index on Category dramatically speeds up the category-filter endpoint,
            // making cache-miss vs cache-hit latency differences more pronounced.
            entity.HasIndex(p => p.Category)
                .HasDatabaseName("IX_Products_Category");
        });
    }
}
