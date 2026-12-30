using Scattered.Services.Orders.Aggregates;
using Scattered.Services.Orders.BusinessLogic;
using Scattered.Services.Orders.BusinessLogic.HealthChecks;
using Scattered.Services.Orders.Data;
using Scattered.Services.Orders.Services;
using Scattered.Shared.Communication.Outbox;
using Scattered.Shared.Setup.Services;

WebApplication app = DefaultScatteredWebApplication.Create(args, webappBuilder =>
{
    MongoMapping.RegisterClasses();
    webappBuilder.Services.AddServiceBusDomainPublisher(webappBuilder.Configuration);
    webappBuilder.Services.AddScatteredMongoDbConnectionProvider(webappBuilder.Configuration);
    webappBuilder.Services.AddEventSourcing(webappBuilder.Configuration);
    webappBuilder.Services.AddScoped<IOrderRepository, OrderRepository>();
    webappBuilder.Services.AddScoped<ICreateOrderService, CreateOrderService>();
    webappBuilder.Services.AddScoped<IGetOrderService, GetOrderService>();
    webappBuilder.Services.AddScoped<IOrderPaidService, OrderPaidService>();
    webappBuilder.Services.AddScoped<IOrderDispatchedService, OrderDispatchedService>();
    webappBuilder.Services.AddScoped<IOrderDeliveredService, OrderDeliveredService>();
    webappBuilder.Services.AddProductService(webappBuilder.Configuration);
    webappBuilder.Services.AddHealthChecks().AddCheck<ProductsHealthCheck>(nameof(ProductsHealthCheck));
    // Outbox (paso 3.4b, D21): el relevo publica los mensajes guardados dentro de los eventos.
    webappBuilder.Services.AddSingleton<IOutboxStore, MongoEventStoreOutbox>();
    webappBuilder.Services.AddOutboxRelay<DomainMessage>();
});


DefaultScatteredWebApplication.Run(app);