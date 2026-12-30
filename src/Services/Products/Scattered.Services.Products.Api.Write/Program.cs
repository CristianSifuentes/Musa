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

// La tabla Outbox: si la base es anterior al paso 3.4, se crea aquí (idempotente). Con reintentos: si MySQL tarda en
// responder al arrancar (Docker recién levantado, VM apretada), el servicio espera en lugar de caerse.
for (int intento = 1; ; intento++)
{
    try
    {
        using IServiceScope scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ProductsWriteStore>().EnsureOutboxTable();
        break;
    }
    catch (Exception ex) when (intento < 10)
    {
        Console.Error.WriteLine($"[outbox] MySQL no respondió al crear la tabla Outbox (intento {intento} de 10): {ex.GetBaseException().Message}");
        await Task.Delay(TimeSpan.FromSeconds(3));
    }
}

DefaultScatteredWebApplication.Run(app);
