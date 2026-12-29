using Scattered.Services.Products.BusinessLogic.DataAccess;
using Scattered.Services.Products.BusinessLogic.UseCases;
using Scattered.Shared.Communication.Outbox;

WebApplication app = DefaultScatteredWebApplication.Create(args, builder =>
{
    builder.Services.AddMySql<ProductsWriteStore>("scattered")
        .AddScoped<IProductsWriteStore, ProductsWriteStore>()
        .AddScoped<IUpdateProductDetails, UpdateProductDetails>()
        .AddScoped<ICreateProductDetails, CreateProductDetails>()
        .AddScoped<IStockApi,ProductsDependencyFakeType>() //testing purposes
        .AddScoped<IWarehouseApi, ProductsDependencyFakeType>() //testing purposes
        .AddScoped<IOutboxStore>(sp => sp.GetRequiredService<ProductsWriteStore>())
        .AddOutboxRelay<DomainMessage>()   // paso 3.4: publica lo que quedó en el outbox
        .AddServiceBusDomainPublisher(builder.Configuration);
});

// La tabla Outbox: si la base es anterior al paso 3.4, se crea aquí (idempotente).
using (IServiceScope scope = app.Services.CreateScope())
    await scope.ServiceProvider.GetRequiredService<ProductsWriteStore>().EnsureOutboxTable();

DefaultScatteredWebApplication.Run(app);
