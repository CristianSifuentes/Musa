using Musa.Services.Catalog.Api.Read;

// El lado de lectura del catálogo (D55): enseña fichas desde MongoDB y las mantiene con los avisos de Catalog.Api.Write, en
// este mismo proceso. Aquí no se vende ni se edita: un dato de esta vista puede ir atrasado (D58).
WebApplication app = DefaultMusaWebApplication.Create(args, builder =>
{
    builder.Services.AddMusaMongoDbConnectionProvider(builder.Configuration, "mongodb-catalog-read");
    builder.Services.AddSingleton<VistaDelCatalogo>();
    builder.Services.AddHandlersInAssembly<AlCambiarUnProducto>();
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
});

app.MapGet("/api/catalog/products", async (bool? includeInactive, VistaDelCatalogo vista, CancellationToken ct) =>
    await vista.Todas(includeInactive == true, ct) is { } fichas
        ? Results.Ok(fichas)
        : Results.Problem(statusCode: 503, title: "La vista del catálogo no está completa."));

app.MapGet("/api/catalog/products/{id:int}", async (int id, VistaDelCatalogo vista, CancellationToken ct) =>
    await vista.Una(id, ct) is { } ficha ? Results.Ok(ficha) : Results.Problem(statusCode: 404, title: $"No existe el producto {id}"));

// Para el operador (tools/operacion/vista-catalogo.sh): la vista empieza a responder cuando tiene tantas fichas como Write.
app.MapPost("/api/catalog/read-model/complete", async (long total, VistaDelCatalogo vista, CancellationToken ct) =>
{
    long hay = await vista.Cuantas(ct);
    if (total < 1 || hay < total) return Results.Problem(statusCode: 409, title: $"Hay {hay} de {total} fichas.");
    await vista.MarcarCompleta(ct);
    return Results.Ok(new { total = hay });
});

DefaultMusaWebApplication.Run(app);
