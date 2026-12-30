using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Contracts.Catalog;
using Scattered.Services.Catalog.Data;
using Scattered.Services.Catalog.Domain;
using Scattered.Shared.Communication.Outbox;

namespace Scattered.Services.Catalog;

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
        app.MapPost("/api/catalog/categories", (NewCategory c, CatalogDb db, ISerializer s) => CrearCategoria(c, db, s));
    }

    private static async Task<IResult> CrearProducto(NewProduct n, CatalogDb db, ISerializer s)
    {
        var errores = Reglas.Validar(n);
        if (errores.Count > 0) return Results.ValidationProblem(errores);
        return await EnTransaccion(db, async () =>
        {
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
        await ConProducto(id, db, async p =>
        {
            var errores = Reglas.Validar(a, p.Stock);
            if (errores.Count > 0) return Results.ValidationProblem(errores);
            int anterior = p.Stock;
            p.Stock += a.Delta;
            db.Outbox.Add(Mensaje(new StockChanged(p.ProductId, anterior, p.Stock, "Adjustment", null), s));
            await db.SaveChangesAsync();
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
        OutboxMessage.Integration(evento, $"{typeof(T).Name}.v{ContractVersionAttribute.Of(typeof(T))}", s);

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
