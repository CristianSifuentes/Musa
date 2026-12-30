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
    public bool IsActive { get; set; } = true;   // D28: retirar en vez de borrar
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

public record CustomerTypeInput(string Name, string? Description);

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

/// <summary>Regla R-datos-de-tipo: nombre obligatorio y los largos de la base.</summary>
public static class ReglasDeTipos
{
    public static Dictionary<string, string[]> Validar(CustomerTypeInput t)
    {
        var e = new Dictionary<string, string[]>();
        Forma.Texto(e, "Name", t.Name, 30);
        Forma.Texto(e, "Description", t.Description, 255, obligatorio: false);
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

        // D30: paginada en el servidor. Filtros opcionales, que se suman; orden fijo por id para no repetir ni saltar filas.
        app.MapGet("/api/customers/customers", async (int? page, int? pageSize, string? search, bool? isActive, int? customerTypeId,
            int? countryId, CustomersDb db, CancellationToken ct) =>
        {
            Paginado pagina = Paginado.De(page, pageSize);
            var errores = pagina.Validar();
            string? texto = search?.Trim();
            if (texto is { Length: > 120 }) errores["Search"] = ["La búsqueda tiene como máximo 120 caracteres."];
            if (errores.Count > 0) return Results.ValidationProblem(errores);

            IQueryable<Customer> q = db.Customers.AsNoTracking();
            if (!string.IsNullOrEmpty(texto)) q = q.Where(c => (c.FirstName + " " + c.LastName).Contains(texto) || c.Email.Contains(texto));
            if (isActive is not null) q = q.Where(c => c.IsActive == isActive);
            if (customerTypeId is not null) q = q.Where(c => c.CustomerTypeId == customerTypeId);
            if (countryId is not null) q = q.Where(c => c.CountryId == countryId);
            int total = await q.CountAsync(ct);
            return Results.Ok(new Pagina<Customer>(
                await q.OrderBy(c => c.CustomerId).Skip(pagina.Saltar).Take(pagina.PageSize).ToListAsync(ct), total, pagina.Page, pagina.PageSize));
        });

        app.MapPost("/api/customers/customer-types", async (CustomerTypeInput i, CustomersDb db, ISerializer s) =>
        {
            var errores = ReglasDeTipos.Validar(i);
            if (errores.Count > 0) return Results.ValidationProblem(errores);
            return await db.EnTransaccion(async () =>
            {
                var t = new CustomerType { Name = i.Name.Trim(), Description = i.Description?.Trim() };
                db.CustomerTypes.Add(t);
                await db.SaveChangesAsync();
                db.Anunciar(new CustomerTypeCreated(t.CustomerTypeId, t.Name, t.Description), s);
                await db.SaveChangesAsync();
                return Results.Created($"/api/customers/customer-types/{t.CustomerTypeId}", t);
            }, "el tipo de cliente");
        });

        app.MapPut("/api/customers/customer-types/{id:int}", async (int id, CustomerTypeInput i, CustomersDb db, ISerializer s) =>
        {
            var errores = ReglasDeTipos.Validar(i);
            if (errores.Count > 0) return Results.ValidationProblem(errores);
            return await db.EnTransaccion(async () =>
            {
                if (await db.CustomerTypes.SingleOrDefaultAsync(x => x.CustomerTypeId == id) is not { } t) return ContextoConOutbox.NoExiste("el tipo de cliente", id);
                (t.Name, t.Description) = (i.Name.Trim(), i.Description?.Trim());
                db.Anunciar(new CustomerTypeUpdated(t.CustomerTypeId, t.Name, t.Description), s);
                await db.SaveChangesAsync();
                return Results.Ok(t);
            }, "el tipo de cliente");
        });

        app.MapPost("/api/customers/customer-types/{id:int}/retire", (int id, CustomersDb db, ISerializer s) => ActivarTipo(id, false, db, s));
        app.MapPost("/api/customers/customer-types/{id:int}/reactivate", (int id, CustomersDb db, ISerializer s) => ActivarTipo(id, true, db, s));

        app.MapPost("/api/customers/customers", async (CustomerInput input, CustomersDb db, ISerializer s) =>
        {
            var errores = await ValidarReferencias(input, null, null, db);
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
            var antes = await db.Customers.Where(x => x.CustomerId == id).Select(x => new { x.CountryId, x.CustomerTypeId }).SingleOrDefaultAsync();
            var errores = await ValidarReferencias(input, antes?.CountryId, antes?.CustomerTypeId, db);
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

    /// <summary>D28: retirar o reactivar un tipo. Repetirlo no hace nada ni anuncia nada (idempotente).</summary>
    private static Task<IResult> ActivarTipo(int id, bool activo, CustomersDb db, ISerializer s) =>
        db.EnTransaccion(async () =>
        {
            if (await db.CustomerTypes.SingleOrDefaultAsync(x => x.CustomerTypeId == id) is not { } t) return ContextoConOutbox.NoExiste("el tipo de cliente", id);
            if (t.IsActive == activo) return Results.Ok(t);
            t.IsActive = activo;
            if (activo) db.Anunciar(new CustomerTypeReactivated(id), s); else db.Anunciar(new CustomerTypeRetired(id), s);
            await db.SaveChangesAsync();
            return Results.Ok(t);
        }, "el tipo de cliente");

    /// <summary>
    /// Regla R-pais-conocido: el país del cliente existe en la copia local de Organization (D4), sin preguntarle. Y
    /// R-maestro-retirado: ni el país ni el tipo están retirados, salvo que el cliente ya los tuviera.
    /// </summary>
    private static async Task<Dictionary<string, string[]>> ValidarReferencias(CustomerInput input, int? paisAnterior, int? tipoAnterior, CustomersDb db)
    {
        var errores = ReglasDeClientes.Validar(input);
        if (!errores.ContainsKey("CustomerTypeId"))   // si el tipo no existe, lo dice la FK (400)
            Forma.NoRetirado(errores, "CustomerTypeId", "El tipo de cliente", input.CustomerTypeId, tipoAnterior,
                await db.CustomerTypes.Where(t => t.CustomerTypeId == input.CustomerTypeId).Select(t => (bool?)t.IsActive).SingleOrDefaultAsync());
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
