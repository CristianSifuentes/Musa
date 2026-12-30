using Microsoft.Extensions.Diagnostics.HealthChecks;
using Scattered.Services.Customers;
using Scattered.Services.Customers.Customers;
using Scattered.Services.Customers.Organization;
using Scattered.Shared.Communication.Outbox;

// Customers + Organization en UN proceso (paso 5, D20): dos contextos, cada uno con su base, su usuario, su outbox y su
// exchange; comparten solo el proceso (memoria del Mac). Se pueden separar después sin tocar sus contratos.
WebApplication app = DefaultScatteredWebApplication.Create(args, builder =>
{
    builder.Services.AddSqlServer<CustomersDb>("musa_customers", "sqlserver-customers");
    builder.Services.AddSqlServer<OrganizationDb>("musa_organization", "sqlserver-organization");
    builder.Services.AddHealthChecks()
        .AddCheck<BaseViva<CustomersDb>>("musa_customers")
        .AddCheck<BaseViva<OrganizationDb>>("musa_organization");
    builder.Services.AddServiceBusIntegrationPublisher(builder.Configuration);
    builder.Services.AddOutboxRelay<IntegrationMessage, CustomersDb>("musa.customers");
    builder.Services.AddOutboxRelay<IntegrationMessage, OrganizationDb>("musa.organization");
    // Paso 6.1: Customers mantiene su copia de países (D4) desde musa.organization, con inbox en musa_customers.
    builder.Services.AddHandlersInAssembly<CopiaDePaises>();
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
    builder.Services.AddSqlServerInbox<CustomersDb>();
});

app.MapCustomers();
app.MapOrganization();

DefaultScatteredWebApplication.Run(app);

/// <summary>/health incluye las dos bases: si una no responde, el proceso no está sano.</summary>
sealed class BaseViva<T>(T db) : IHealthCheck where T : Microsoft.EntityFrameworkCore.DbContext
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await db.Database.CanConnectAsync(cancellationToken) ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy($"{typeof(T).Name} no responde");
}
