using Musa.Shared.Setup.Services;
using Musa.Services.Orders.BusinessLogic;
using Musa.Services.Orders.Consumer.Handler;

WebApplication app = DefaultMusaWebApplication.Create(args, builder =>
{
    builder.Services.AddProductService(builder.Configuration);

    builder.Services.AddHandlersInAssembly<OrderCreatedHandler>();
    builder.Services.AddServiceBusDomainConsumer(builder.Configuration);
    builder.Services.AddServiceBusIntegrationConsumer(builder.Configuration);
    builder.Services.AddMongoInbox(builder.Configuration);   // paso 3.3: una reentrega no repite el efecto
});


DefaultMusaWebApplication.Run(app);