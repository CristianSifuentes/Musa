using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Sales.Copias;

// Copias locales de Sales (D4, paso 6.1): clientes, sucursales, empleados y productos, tal como los anuncian sus dueños.
// Con ellas, Sales acepta un pedido aunque Customers u Organization estén caídos. Solo los campos que Sales usa.

public class CustomerCopy { public int CustomerId { get; set; } public string FirstName { get; set; } = ""; public string LastName { get; set; } = ""; public string Email { get; set; } = ""; public bool IsActive { get; set; } }
public class BranchCopy { public int BranchId { get; set; } public string Name { get; set; } = ""; public bool IsActive { get; set; } }
public class EmployeeCopy { public int EmployeeId { get; set; } public int BranchId { get; set; } public string FirstName { get; set; } = ""; public string LastName { get; set; } = ""; public bool IsActive { get; set; } }
public class ProductCopy { public int ProductId { get; set; } public string ProductCode { get; set; } = ""; public string Name { get; set; } = ""; public decimal Price { get; set; } public bool IsActive { get; set; } }

/// <summary>
/// Los handlers de las copias. El registro de handlers los crea UNA vez: por eso no guardan un DbContext, sino que abren
/// un scope por mensaje. Aplicar el mismo evento dos veces deja la misma fila (además, el inbox lo ignora).
/// </summary>
public abstract class HandlerDeCopia(IServiceScopeFactory scopes)
{
    protected async Task Aplicar(Func<SalesDb, Task> cambio, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        SalesDb db = scope.ServiceProvider.GetRequiredService<SalesDb>();
        await cambio(db);
        await db.SaveChangesAsync(ct);
    }

    protected static async Task<T> Fila<T>(DbSet<T> tabla, int id) where T : class, new()
    {
        T? fila = await tabla.FindAsync(id);
        if (fila is not null) return fila;
        fila = new T();
        tabla.Add(fila);
        return fila;
    }
}

public class CopiaDeClientes(IServiceScopeFactory scopes) : HandlerDeCopia(scopes),
    IIntegrationMessageHandler<CustomerRegistered>, IIntegrationMessageHandler<CustomerUpdated>
{
    public Task Handle(IntegrationMessage<CustomerRegistered> m, CancellationToken ct = default) =>
        Guardar(m.Content.CustomerId, m.Content.FirstName, m.Content.LastName, m.Content.Email, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<CustomerUpdated> m, CancellationToken ct = default) =>
        Guardar(m.Content.CustomerId, m.Content.FirstName, m.Content.LastName, m.Content.Email, m.Content.IsActive, ct);

    private Task Guardar(int id, string nombre, string apellido, string email, bool activo, CancellationToken ct) => Aplicar(async db =>
    {
        CustomerCopy c = await Fila(db.Customers, id);
        (c.CustomerId, c.FirstName, c.LastName, c.Email, c.IsActive) = (id, nombre, apellido, email, activo);
    }, ct);
}

public class CopiaDeOrganizacion(IServiceScopeFactory scopes) : HandlerDeCopia(scopes),
    IIntegrationMessageHandler<BranchOpened>, IIntegrationMessageHandler<BranchUpdated>,
    IIntegrationMessageHandler<EmployeeHired>, IIntegrationMessageHandler<EmployeeUpdated>
{
    public Task Handle(IntegrationMessage<BranchOpened> m, CancellationToken ct = default) => Sucursal(m.Content.BranchId, m.Content.Name, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<BranchUpdated> m, CancellationToken ct = default) => Sucursal(m.Content.BranchId, m.Content.Name, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<EmployeeHired> m, CancellationToken ct = default) =>
        Empleado(m.Content.EmployeeId, m.Content.BranchId, m.Content.FirstName, m.Content.LastName, m.Content.IsActive, ct);
    public Task Handle(IntegrationMessage<EmployeeUpdated> m, CancellationToken ct = default) =>
        Empleado(m.Content.EmployeeId, m.Content.BranchId, m.Content.FirstName, m.Content.LastName, m.Content.IsActive, ct);

    private Task Sucursal(int id, string nombre, bool activa, CancellationToken ct) => Aplicar(async db =>
    {
        BranchCopy b = await Fila(db.Branches, id);
        (b.BranchId, b.Name, b.IsActive) = (id, nombre, activa);
    }, ct);

    private Task Empleado(int id, int sucursal, string nombre, string apellido, bool activo, CancellationToken ct) => Aplicar(async db =>
    {
        EmployeeCopy e = await Fila(db.Employees, id);
        (e.EmployeeId, e.BranchId, e.FirstName, e.LastName, e.IsActive) = (id, sucursal, nombre, apellido, activo);
    }, ct);
}

/// <summary>
/// Productos: ProductCreated trae la foto completa; ProductUpdated solo detalles; PriceChanged solo precio; ProductRetired
/// solo el retiro (anexo: cada dato tiene un solo evento que lo cambia). Un cambio sobre un producto que la copia no tiene
/// es un error visible: se reintenta y termina en la cola de muertos, en vez de inventar datos.
/// </summary>
public class CopiaDeProductos(IServiceScopeFactory scopes) : HandlerDeCopia(scopes),
    IIntegrationMessageHandler<ProductCreated>, IIntegrationMessageHandler<ProductUpdated>,
    IIntegrationMessageHandler<PriceChanged>, IIntegrationMessageHandler<ProductRetired>,
    IIntegrationMessageHandler<ProductReactivated>
{
    public Task Handle(IntegrationMessage<ProductCreated> m, CancellationToken ct = default) => Aplicar(async db =>
    {
        ProductCopy p = await Fila(db.Products, m.Content.ProductId);
        (p.ProductId, p.ProductCode, p.Name, p.Price, p.IsActive) =
            (m.Content.ProductId, m.Content.ProductCode, m.Content.Name, m.Content.Price, m.Content.IsActive);
    }, ct);

    public Task Handle(IntegrationMessage<ProductUpdated> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => (p.ProductCode, p.Name) = (m.Content.ProductCode, m.Content.Name), ct);
    public Task Handle(IntegrationMessage<PriceChanged> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => p.Price = m.Content.NewPrice, ct);
    public Task Handle(IntegrationMessage<ProductRetired> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => p.IsActive = false, ct);
    public Task Handle(IntegrationMessage<ProductReactivated> m, CancellationToken ct = default) => Existente(m.Content.ProductId,
        p => p.IsActive = true, ct);

    private Task Existente(int id, Action<ProductCopy> cambio, CancellationToken ct) => Aplicar(async db =>
        cambio(await db.Products.FindAsync([id], ct)
               ?? throw new InvalidOperationException($"La copia no tiene el producto {id}: falta su ProductCreated")), ct);
}
