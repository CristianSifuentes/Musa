using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Customers;
using Musa.Contracts.Organization;

namespace Musa.Services.Customers.Customers;

/// <summary>musa_customers (D3): tipos de cliente y clientes. CountryId apunta a Organization: sin FK entre bases (D3).</summary>
public class CustomersDb(DbContextOptions<CustomersDb> options) : ContextoConOutbox(options)
{
    public DbSet<CustomerType> CustomerTypes => Set<CustomerType>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CountryCopy> Countries => Set<CountryCopy>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<CustomerType>(e => { e.ToTable("CustomerTypes"); e.HasKey(t => t.CustomerTypeId); });
        modelBuilder.Entity<Customer>(e => { e.ToTable("Customers"); e.HasKey(c => c.CustomerId); });
        modelBuilder.Entity<CountryCopy>(e => { e.ToTable("CountriesCopy"); e.HasKey(c => c.CountryId); e.Property(c => c.CountryId).ValueGeneratedNever(); });
    }
}

/// <summary>Copia local de los países de Organization (D4, paso 6.1), alimentada por musa.organization.</summary>
public class CountryCopy
{
    public int CountryId { get; set; }
    public string CountryCode { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

/// <summary>Mantiene la copia de países. Se crea una vez (registro de handlers): abre un scope por mensaje.</summary>
public class CopiaDePaises(IServiceScopeFactory scopes) :
    IIntegrationMessageHandler<CountryCreated>, IIntegrationMessageHandler<CountryUpdated>,
    IIntegrationMessageHandler<CountryRetired>, IIntegrationMessageHandler<CountryReactivated>
{
    public Task Handle(IntegrationMessage<CountryCreated> m, CancellationToken ct = default) =>
        Guardar(m.Content.CountryId, m.Content.CountryCode, m.Content.Name, ct);
    public Task Handle(IntegrationMessage<CountryUpdated> m, CancellationToken ct = default) =>
        Guardar(m.Content.CountryId, m.Content.CountryCode, m.Content.Name, ct);

    public Task Handle(IntegrationMessage<CountryRetired> m, CancellationToken ct = default) => Activar(m.Content.CountryId, false, ct);
    public Task Handle(IntegrationMessage<CountryReactivated> m, CancellationToken ct = default) => Activar(m.Content.CountryId, true, ct);

    /// <summary>Si la copia aún no tiene el país (su CountryCreated no llegó), es un error visible: reintentos y cola de muertos.</summary>
    private async Task Activar(int id, bool activo, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        CustomersDb db = scope.ServiceProvider.GetRequiredService<CustomersDb>();
        CountryCopy pais = await db.Countries.FindAsync([id], ct)
                           ?? throw new InvalidOperationException($"La copia no tiene el país {id}: falta su CountryCreated");
        pais.IsActive = activo;
        await db.SaveChangesAsync(ct);
    }

    private async Task Guardar(int id, string codigo, string nombre, CancellationToken ct)
    {
        using IServiceScope scope = scopes.CreateScope();
        CustomersDb db = scope.ServiceProvider.GetRequiredService<CustomersDb>();
        CountryCopy? pais = await db.Countries.FindAsync([id], ct);
        if (pais is null) db.Countries.Add(pais = new CountryCopy { CountryId = id });
        (pais.CountryCode, pais.Name) = (codigo, nombre);
        await db.SaveChangesAsync(ct);
    }
}

public class CustomerType
{
    public int CustomerTypeId { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}

public class Customer
{
    public int CustomerId { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Phone { get; set; }
    public int CountryId { get; set; }
    public string City { get; set; } = null!;
    public int CustomerTypeId { get; set; }
    public DateOnly RegisteredOn { get; set; }
    public bool IsActive { get; set; }
}

public record CustomerInput(string FirstName, string LastName, string Email, string? Phone, int CountryId, string City,
    int CustomerTypeId, bool IsActive = true);

/// <summary>Reglas puras de Customers (spec §4: emails únicos; nombres y ciudad obligatorios). Nunca se borra (spec §10).</summary>
public static class ReglasDeClientes
{
    public static Dictionary<string, string[]> Validar(CustomerInput c)
    {
        var e = new Dictionary<string, string[]>();
        Forma.Texto(e, "FirstName", c.FirstName, 60);
        Forma.Texto(e, "LastName", c.LastName, 60);
        Forma.Email(e, c.Email);
        Forma.Texto(e, "Phone", c.Phone, 20, obligatorio: false);
        Forma.Texto(e, "City", c.City, 60);
        Forma.Id(e, "CountryId", c.CountryId);
        Forma.Id(e, "CustomerTypeId", c.CustomerTypeId);
        return e;
    }
}

public static class CustomersEndpoints
{
    public static void MapCustomers(this WebApplication app)
    {
        app.MapGet("/api/customers/customers/{id:int}", async (int id, CustomersDb db) =>
            await db.Customers.AsNoTracking().SingleOrDefaultAsync(c => c.CustomerId == id) is { } c
                ? Results.Ok(c) : ContextoConOutbox.NoExiste("el cliente", id));

        app.MapGet("/api/customers/customer-types", async (CustomersDb db) =>
            await db.CustomerTypes.AsNoTracking().OrderBy(t => t.CustomerTypeId).ToListAsync());

        app.MapPost("/api/customers/customers", async (CustomerInput input, CustomersDb db, ISerializer s) =>
        {
            var errores = await ValidarConPais(input, null, db);
            if (errores.Count > 0) return Results.ValidationProblem(errores);
            return await db.EnTransaccion(async () =>
            {
                var c = new Customer { RegisteredOn = DateOnly.FromDateTime(DateTime.UtcNow) };
                Copiar(input, c);
                db.Customers.Add(c);
                await db.SaveChangesAsync();
                db.Anunciar(new CustomerRegistered(c.CustomerId, c.FirstName, c.LastName, c.Email, c.Phone, c.CountryId, c.City,
                    c.CustomerTypeId, c.RegisteredOn, c.IsActive), s);
                await db.SaveChangesAsync();
                return Results.Created($"/api/customers/customers/{c.CustomerId}", c);
            }, "el email");
        });

        app.MapPut("/api/customers/customers/{id:int}", async (int id, CustomerInput input, CustomersDb db, ISerializer s) =>
        {
            int? paisAnterior = await db.Customers.Where(x => x.CustomerId == id).Select(x => (int?)x.CountryId).SingleOrDefaultAsync();
            var errores = await ValidarConPais(input, paisAnterior, db);
            if (errores.Count > 0) return Results.ValidationProblem(errores);
            return await db.EnTransaccion(async () =>
            {
                if (await db.Customers.SingleOrDefaultAsync(x => x.CustomerId == id) is not { } c) return ContextoConOutbox.NoExiste("el cliente", id);
                Copiar(input, c);
                db.Anunciar(new CustomerUpdated(c.CustomerId, c.FirstName, c.LastName, c.Email, c.Phone, c.CountryId, c.City,
                    c.CustomerTypeId, c.RegisteredOn, c.IsActive), s);
                await db.SaveChangesAsync();
                return Results.Ok(c);
            }, "el email");
        });
    }

    /// <summary>Regla R-pais-conocido: el país del cliente existe en la copia local de Organization (D4), sin preguntarle.</summary>
    private static async Task<Dictionary<string, string[]>> ValidarConPais(CustomerInput input, int? paisAnterior, CustomersDb db)
    {
        var errores = ReglasDeClientes.Validar(input);
        if (errores.ContainsKey("CountryId")) return errores;
        CountryCopy? pais = await db.Countries.FindAsync(input.CountryId);
        if (pais is null) errores["CountryId"] = [$"Organization no conoce el país {input.CountryId}."];
        Forma.NoRetirado(errores, "CountryId", "El país", input.CountryId, paisAnterior, pais?.IsActive);   // R-maestro-retirado
        return errores;
    }

    private static void Copiar(CustomerInput i, Customer c)
    {
        (c.FirstName, c.LastName, c.Email, c.Phone) = (i.FirstName.Trim(), i.LastName.Trim(), i.Email.Trim(), i.Phone?.Trim());
        (c.CountryId, c.City, c.CustomerTypeId, c.IsActive) = (i.CountryId, i.City.Trim(), i.CustomerTypeId, i.IsActive);
    }
}
