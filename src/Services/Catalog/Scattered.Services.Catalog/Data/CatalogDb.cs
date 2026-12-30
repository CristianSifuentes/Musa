using Microsoft.EntityFrameworkCore;

namespace Scattered.Services.Catalog.Data;

/// <summary>
/// La base del contexto Catalog (musa_catalog, D3): las tablas en inglés de D19, con los datos e IDs de SQLDeep. El esquema
/// lo crea tools/sqlserver/contextos/catalog/01_esquema.sql; este DbContext solo lo usa (no hace migraciones).
/// </summary>
public class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(e => { e.ToTable("Categories"); e.HasKey(c => c.CategoryId); });
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("Products");
            e.HasKey(p => p.ProductId);
            e.Property(p => p.Price).HasPrecision(10, 2);
        });
    }
}

public class Category
{
    public int CategoryId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}

public class Product
{
    public int ProductId { get; set; }
    public string ProductCode { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int CategoryId { get; set; }
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}
