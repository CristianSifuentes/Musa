using Musa.Services.Orders.Aggregates;
using Musa.Services.Orders.BusinessLogic;
using Musa.Services.Orders.BusinessLogic.HealthChecks;
using Musa.Services.Orders.Data;
using Musa.Services.Orders.Services;
using Musa.Shared.Communication.Outbox;
using Musa.Shared.Setup.Services;

WebApplication app = DefaultMusaWebApplication.Create(args, webappBuilder =>
{
    MongoMapping.RegisterClasses();
    webappBuilder.Services.AddServiceBusDomainPublisher(webappBuilder.Configuration);
    webappBuilder.Services.AddMusaMongoDbConnectionProvider(webappBuilder.Configuration);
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


DefaultMusaWebApplication.Run(app);