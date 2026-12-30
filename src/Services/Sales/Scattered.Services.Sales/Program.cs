using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Scattered.Services.Sales;
using Scattered.Services.Sales.Copias;

// Sales (paso 6, D23): nace al lado de Orders (expandir), sobre musa_sales. 6.1: las copias locales (D4) y su consumer,
// dentro del mismo proceso (memoria del Mac), con inbox en musa_sales (D6).
WebApplication app = DefaultScatteredWebApplication.Create(args, builder =>
{
    builder.Services.AddSqlServer<SalesDb>("musa_sales", "sqlserver-sales");
    builder.Services.AddHealthChecks().AddCheck<BaseDeVentas>("musa_sales");
    builder.Services.AddHandlersInAssembly<CopiaDeProductos>();
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
    builder.Services.AddSqlServerInbox<SalesDb>();
});

// Lectura de las copias: para operar y para las pruebas (qué sabe Sales de los demás).
app.MapGet("/api/sales/copies", async (SalesDb db) => new
{
    Customers = await db.Customers.CountAsync(), Branches = await db.Branches.CountAsync(),
    Employees = await db.Employees.CountAsync(), Products = await db.Products.CountAsync()
});
app.MapGet("/api/sales/copies/customers/{id:int}", async (int id, SalesDb db) =>
    await db.Customers.FindAsync(id) is { } c ? Results.Ok(c) : Results.NotFound());
app.MapGet("/api/sales/copies/products/{id:int}", async (int id, SalesDb db) =>
    await db.Products.FindAsync(id) is { } p ? Results.Ok(p) : Results.NotFound());

DefaultScatteredWebApplication.Run(app);

sealed class BaseDeVentas(SalesDb db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("musa_sales no responde");
}
