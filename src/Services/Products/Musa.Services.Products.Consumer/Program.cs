using Musa.Shared.Setup.Services;
using Musa.Services.Products.BusinessLogic.DataAccess;
using Musa.Services.Products.Consumer.Handlers;

WebApplication app = DefaultMusaWebApplication.Create(args, builder =>
{
    builder.Services.AddMusaMongoDbConnectionProvider(builder.Configuration)
        .AddScoped<IProductsReadStore, ProductsReadStore>();
    builder.Services.AddServiceBusIntegrationPublisher(builder.Configuration);
    builder.Services.AddHandlersInAssembly<ProductUpdatedHandler>();
    builder.Services.AddServiceBusDomainConsumer(builder.Configuration);
    builder.Services.AddMongoInbox(builder.Configuration);   // paso 3.3: una reentrega no repite el efecto
});


DefaultMusaWebApplication.Run(app);