using Microsoft.EntityFrameworkCore;
using Scattered.Services.Sales.Copias;

namespace Scattered.Services.Sales;

/// <summary>musa_sales (D3): por ahora, las copias locales (6.1). El pedido y su proyección llegan en el 6.2.</summary>
public class SalesDb(DbContextOptions<SalesDb> options) : DbContext(options)
{
    public DbSet<CustomerCopy> Customers => Set<CustomerCopy>();
    public DbSet<BranchCopy> Branches => Set<BranchCopy>();
    public DbSet<EmployeeCopy> Employees => Set<EmployeeCopy>();
    public DbSet<ProductCopy> Products => Set<ProductCopy>();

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
    }
}
