using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Musa.Services.Catalog.Data;
using Musa.Services.Catalog.Domain;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Catalog;

/// <summary>
/// Las escrituras de Catalog (paso 4.2). Cada una: valida con el dominio (400), aplica el cambio y guarda en el outbox el
/// evento que lo anuncia, en UNA transacción. Con reintentos de SQL Server (EnableRetryOnFailure) una transacción manual va
/// dentro de la execution strategy de EF: si se reintenta, se reintenta entera.
/// </summary>
public static class Escrituras
{
    public static void MapEscrituras(this WebApplication app)
    {
        app.MapPost("/api/catalog/products", (NewProduct nuevo, CatalogDb db, ISerializer s) => CrearProducto(nuevo, db, s));
        app.MapPut("/api/catalog/products/{id:int}", (int id, ProductDetails d, CatalogDb db, ISerializer s) => EditarDetalles(id, d, db, s));
        app.MapPut("/api/catalog/products/{id:int}/price", (int id, NewPrice p, CatalogDb db, ISerializer s) => CambiarPrecio(id, p, db, s));
        app.MapPut("/api/catalog/products/{id:int}/stock", (int id, StockAdjustment a, CatalogDb db, ISerializer s) => AjustarStock(id, a, db, s));
        app.MapPost("/api/catalog/products/{id:int}/retire", (int id, CatalogDb db, ISerializer s) => Retirar(id, db, s));
        app.MapPost("/api/catalog/products/{id:int}/reactivate", (int id, CatalogDb db, ISerializer s) => Reactivar(id, db, s));
        app.MapPost("/api/catalog/categories", (NewCategory c, CatalogDb db, ISerializer s) => CrearCategoria(c, db, s));
        app.MapPut("/api/catalog/categories/{id:int}", (int id, NewCategory c, CatalogDb db, ISerializer s) => EditarCategoria(id, c, db, s));
        app.MapPost("/api/catalog/categories/{id:int}/retire", (int id, CatalogDb db, ISerializer s) => ActivarCategoria(id, false, db, s));
        app.MapPost("/api/catalog/categories/{id:int}/reactivate", (int id, CatalogDb db, ISerializer s) => ActivarCategoria(id, true, db, s));
    }

    private static async Task<IResult> CrearProducto(NewProduct n, CatalogDb db, ISerializer s)
    {
        var errores = Reglas.Validar(n);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        return await EnTransaccion(db, async () =>
        {
            if (await CategoriaRetirada(n.CategoryId, null, db) is { } retirada) return retirada;
            var producto = new Product { ProductCode = n.ProductCode.Trim(), Name = n.Name.Trim(), CategoryId = n.CategoryId,
                Price = n.Price, Stock = n.Stock, Description = n.Description, IsActive = true };
            db.Products.Add(producto);
            await db.SaveChangesAsync();   // SQL Server asigna el ProductId…
            db.Outbox.Add(Mensaje(new ProductCreated(producto.ProductId, producto.ProductCode, producto.Name,
                producto.CategoryId, producto.Price, producto.Stock, producto.Description, true), s));   // …que el evento necesita
            await db.SaveChangesAsync();
            return Results.Created($"/api/catalog/products/{producto.ProductId}", producto);
        });
    }

    private static async Task<IResult> EditarDetalles(int id, ProductDetails d, CatalogDb db, ISerializer s)
    {
        var errores = Reglas.Detalles(d);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        return await ConProducto(id, db, async p =>
        {
            if (await CategoriaRetirada(d.CategoryId, p.CategoryId, db) is { } retirada) return retirada;
            (p.ProductCode, p.Name, p.CategoryId, p.Description) = (d.ProductCode.Trim(), d.Name.Trim(), d.CategoryId, d.Description);
            db.Outbox.Add(Mensaje(new ProductUpdated(p.ProductId, p.ProductCode, p.Name, p.CategoryId, p.Description), s));
            await db.SaveChangesAsync();
            return Results.Ok(p);
        });
    }

    private static async Task<IResult> CambiarPrecio(int id, NewPrice n, CatalogDb db, ISerializer s)
    {
        var errores = Reglas.Validar(n);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        return await ConProducto(id, db, async p =>
        {
            decimal anterior = p.Price;
            p.Price = n.Price;
            db.Outbox.Add(Mensaje(new PriceChanged(p.ProductId, anterior, n.Price), s));
            await db.SaveChangesAsync();
            return Results.Ok(p);
        });
    }

    private static async Task<IResult> AjustarStock(int id, StockAdjustment a, CatalogDb db, ISerializer s) =>
        await EnTransaccion(db, async () =>
        {
            Task<Product?> Leer() => db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.ProductId == id);
            if (await Leer() is not { } p) return Results.Problem(statusCode: 404, title: $"No existe el producto {id}");
            var errores = Reglas.Validar(a, p.Stock);
            if (errores.Count > 0) return Results.ValidationProblem(errores);

            // D32: lo leído arriba solo sirve para explicar un error. La suma, y que no quede negativa, las decide la base.
            if (await MovimientoDeStock.Mover(db, db.Database.CurrentTransaction!, id, a.Delta, soloActivos: false) is not { } m)
                return Results.ValidationProblem(Reglas.Validar(a, (await Leer())!.Stock) is { Count: > 0 } ahora
                    ? ahora : new() { ["Delta"] = ["El stock cambió a la vez: vuelve a intentarlo."] });
            db.StockAdjustments.Add(new StockAdjustmentEntry { ProductId = id, Delta = a.Delta, OldStock = m.anterior, NewStock = m.nuevo,
                Reason = a.Reason.Trim(), CreatedUtc = DateTime.UtcNow });   // D33, en la misma transacción que el ajuste
            db.Outbox.Add(Mensaje(new StockChanged(id, m.anterior, m.nuevo, "Adjustment", null), s));
            await db.SaveChangesAsync();
            (p.Stock, p.Price) = (m.nuevo, m.precio);
            return Results.Ok(p);
        });

    private static async Task<IResult> Retirar(int id, CatalogDb db, ISerializer s) =>
        await ConProducto(id, db, async p =>
        {
            if (!p.IsActive) return Results.Ok(p);   // retirar lo retirado no hace nada (idempotente)
            p.IsActive = false;   // nunca se borra (spec §5)
            db.Outbox.Add(Mensaje(new ProductRetired(p.ProductId), s));
            await db.SaveChangesAsync();
            return Results.Ok(p);
        });

    private static async Task<IResult> Reactivar(int id, CatalogDb db, ISerializer s) =>
        await ConProducto(id, db, async p =>
        {
            if (p.IsActive) return Results.Ok(p);   // idempotente, como retirar
            p.IsActive = true;
            db.Outbox.Add(Mensaje(new ProductReactivated(p.ProductId), s));
            await db.SaveChangesAsync();
            return Results.Ok(p);
        });

    /// <summary>R-maestro-retirado: 400 si el producto pasa a usar una categoría retirada.</summary>
    private static async Task<IResult?> CategoriaRetirada(int id, int? anterior, CatalogDb db)
    {
        var e = Reglas.CategoriaUsable(id, anterior,
            await db.Categories.Where(c => c.CategoryId == id).Select(c => (bool?)c.IsActive).SingleOrDefaultAsync());
        return e.Count > 0 ? Results.ValidationProblem(e) : null;
    }

    private static async Task<IResult> EditarCategoria(int id, NewCategory c, CatalogDb db, ISerializer s)
    {
        var errores = Reglas.Validar(c);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        return await ConCategoria(id, db, async categoria =>
        {
            if (categoria.Name != c.Name.Trim()) await Fichas.RenovarVersiones(db, id);   // va dentro de sus fichas (D56)
            (categoria.Name, categoria.Description) = (c.Name.Trim(), c.Description);
            db.Outbox.Add(Mensaje(new CategoryUpdated(id, categoria.Name, categoria.Description), s));
            await db.SaveChangesAsync();
            return Results.Ok(categoria);
        });
    }

    private static Task<IResult> ActivarCategoria(int id, bool activa, CatalogDb db, ISerializer s) =>
        ConCategoria(id, db, async categoria =>
        {
            if (categoria.IsActive == activa) return Results.Ok(categoria);   // repetirlo no hace nada (idempotente)
            categoria.IsActive = activa;
            db.Outbox.Add(activa ? Mensaje(new CategoryReactivated(id), s) : Mensaje(new CategoryRetired(id), s));
            await db.SaveChangesAsync();
            return Results.Ok(categoria);
        });

    private static Task<IResult> ConCategoria(int id, CatalogDb db, Func<Category, Task<IResult>> cambio) =>
        EnTransaccion(db, async () =>
            await db.Categories.SingleOrDefaultAsync(c => c.CategoryId == id) is { } categoria
                ? await cambio(categoria)
                : Results.Problem(statusCode: 404, title: $"No existe la categoría {id}"));

    private static async Task<IResult> CrearCategoria(NewCategory c, CatalogDb db, ISerializer s)
    {
        var errores = Reglas.Validar(c);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        return await EnTransaccion(db, async () =>
        {
            var categoria = new Category { Name = c.Name.Trim(), Description = c.Description };
            db.Categories.Add(categoria);
            await db.SaveChangesAsync();
            db.Outbox.Add(Mensaje(new CategoryCreated(categoria.CategoryId, categoria.Name, categoria.Description), s));
            await db.SaveChangesAsync();
            return Results.Created($"/api/catalog/categories/{categoria.CategoryId}", categoria);
        });
    }

    /// <summary>El mensaje de integración para el outbox, con la clave de enrutado del anexo: «Name.vVersion».</summary>
    public static OutboxMessage Mensaje<T>(T evento, ISerializer s) where T : notnull =>
        OutboxMessage.Integration(evento, Clave<T>(), s);

    public static string Clave<T>() => $"{typeof(T).Name}.v{ContractVersionAttribute.Of(typeof(T))}";

    private static Task<IResult> ConProducto(int id, CatalogDb db, Func<Product, Task<IResult>> cambio) =>
        EnTransaccion(db, async () =>
            await db.Products.SingleOrDefaultAsync(p => p.ProductId == id) is { } producto
                ? await cambio(producto)
                : Results.Problem(statusCode: 404, title: $"No existe el producto {id}"));

    private static async Task<IResult> EnTransaccion(CatalogDb db, Func<Task<IResult>> trabajo)
    {
        try
        {
            return await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                db.ChangeTracker.Clear();   // si la estrategia reintenta, empieza limpio
                await using var transaccion = await db.Database.BeginTransactionAsync();
                IResult resultado = await trabajo();
                await transaccion.CommitAsync();
                return resultado;
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            return Results.Problem(statusCode: 409, title: "Ya existe un producto con ese código (código único).");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return Results.Problem(statusCode: 400, title: "La categoría no existe (o el cambio rompe otra regla de la base).");
        }
    }
}
