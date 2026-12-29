using Scattered.Shared.Setup.Services;
using Scattered.Services.Products.BusinessLogic.DataAccess;
using Scattered.Services.Products.Consumer.Handlers;

WebApplication app = DefaultScatteredWebApplication.Create(args, builder =>
{
    builder.Services.AddScatteredMongoDbConnectionProvider(builder.Configuration)
        .AddScoped<IProductsReadStore, ProductsReadStore>();
    builder.Services.AddServiceBusIntegrationPublisher(builder.Configuration);
    builder.Services.AddHandlersInAssembly<ProductUpdatedHandler>();
    builder.Services.AddServiceBusDomainConsumer(builder.Configuration);
    builder.Services.AddMongoInbox(builder.Configuration);   // paso 3.3: una reentrega no repite el efecto
});


DefaultScatteredWebApplication.Run(app);