using Microsoft.EntityFrameworkCore;
using Scattered.Services.Sales.Copias;

namespace Scattered.Services.Sales;

/// <summary>musa_sales (D3): copias locales (6.1), claves de idempotencia y la proyección de los pedidos (6.2).</summary>
public class SalesDb(DbContextOptions<SalesDb> options) : DbContext(options)
{
    public DbSet<CustomerCopy> Customers => Set<CustomerCopy>();
    public DbSet<BranchCopy> Branches => Set<BranchCopy>();
    public DbSet<EmployeeCopy> Employees => Set<EmployeeCopy>();
    public DbSet<ProductCopy> Products => Set<ProductCopy>();
    public DbSet<ClaveDeIdempotencia> IdempotencyKeys => Set<ClaveDeIdempotencia>();
    public DbSet<PedidoFila> Orders => Set<PedidoFila>();
    public DbSet<LineaFila> OrderLines => Set<LineaFila>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CustomerCopy>(e => { e.ToTable("CustomersCopy"); e.HasKey(x => x.CustomerId); e.Property(x => x.CustomerId).ValueGeneratedNever(); });
        modelBuilder.Entity<BranchCopy>(e => { e.ToTable("BranchesCopy"); e.HasKey(x => x.BranchId); e.Property(x => x.BranchId).ValueGeneratedNever(); });
        modelBuilder.Entity<EmployeeCopy>(e => { e.ToTable("EmployeesCopy"); e.HasKey(x => x.EmployeeId); e.Property(x => x.EmployeeId).ValueGeneratedNever(); });
        modelBuilder.Entity<ProductCopy>(e =>
        {
            e.ToTable("ProductsCopy"); e.HasKey(x => x.ProductId); e.Property(x => x.ProductId).ValueGeneratedNever();
            e.Property(x => x.Price).HasPrecision(10, 2);
        });
        modelBuilder.Entity<ClaveDeIdempotencia>(e => { e.ToTable("IdempotencyKeys"); e.HasKey(x => x.IdempotencyKey); });
        modelBuilder.Entity<PedidoFila>(e =>
        {
            e.ToTable("Orders"); e.HasKey(x => x.OrderId); e.Property(x => x.OrderId).ValueGeneratedNever();
            e.Property(x => x.Total).HasPrecision(12, 2);
        });
        modelBuilder.Entity<LineaFila>(e =>
        {
            e.ToTable("OrderLines"); e.HasKey(x => x.OrderLineId); e.Property(x => x.OrderLineId).ValueGeneratedNever();
            e.Property(x => x.UnitPrice).HasPrecision(10, 2);
            e.HasOne<PedidoFila>().WithMany().HasForeignKey(x => x.OrderId);   // la FK: el pedido se inserta antes que sus líneas
        });
    }
}

public class ClaveDeIdempotencia
{
    public string IdempotencyKey { get; set; } = "";
    public int OrderId { get; set; }
    public DateTime CreatedUtc { get; set; }
}

/// <summary>dbo.Orders: la proyección con las columnas de SQLDeep (Pedidos) + envío y número de guía.</summary>
public class PedidoFila
{
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public int? BranchId { get; set; }
    public int? EmployeeId { get; set; }
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = "";
    public decimal Total { get; set; }
    public string? Notes { get; set; }
    public string? DeliveryStreet { get; set; }
    public string? DeliveryCity { get; set; }
    public string? DeliveryCountry { get; set; }
    public string? TrackingNumber { get; set; }
}

public class LineaFila
{
    public int OrderLineId { get; set; }
    public int OrderId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
