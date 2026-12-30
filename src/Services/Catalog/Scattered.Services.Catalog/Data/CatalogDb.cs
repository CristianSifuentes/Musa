using Microsoft.EntityFrameworkCore;
using Scattered.Shared.Communication.Outbox;

namespace Scattered.Services.Catalog.Data;

/// <summary>
/// La base del contexto Catalog (musa_catalog, D3): las tablas en inglés de D19, con los datos e IDs de SQLDeep. El esquema
/// lo crea tools/sqlserver/contextos/catalog/01_esquema.sql; este DbContext solo lo usa (no hace migraciones).
/// </summary>
public class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options), IOutboxStore
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();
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
        modelBuilder.Entity<OutboxMessage>(e => { e.ToTable("Outbox"); e.HasKey(m => m.Id); });
    }

    // IOutboxStore (paso 4.2): lo que usa el relevo para publicar en musa.catalog.
    public async Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default) =>
        await Outbox.AsNoTracking().Where(m => m.PublishedUtc == null).OrderBy(m => m.CreatedUtc).Take(max).ToListAsync(cancellationToken);

    public Task MarkPublished(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.PublishedUtc, DateTime.UtcNow), cancellationToken);

    public Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, m => m.Attempts + 1), cancellationToken);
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
