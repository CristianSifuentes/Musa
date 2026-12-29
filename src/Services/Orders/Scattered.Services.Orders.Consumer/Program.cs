using Scattered.Shared.Setup.Services;
using Scattered.Services.Orders.BusinessLogic;
using Scattered.Services.Orders.Consumer.Handler;

WebApplication app = DefaultScatteredWebApplication.Create(args, builder =>
{
    builder.Services.AddProductService(builder.Configuration);

    builder.Services.AddHandlersInAssembly<OrderCreatedHandler>();
    builder.Services.AddServiceBusDomainConsumer(builder.Configuration);
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
    builder.Services.AddMongoInbox(builder.Configuration);   // paso 3.3: una reentrega no repite el efecto
});


DefaultScatteredWebApplication.Run(app);