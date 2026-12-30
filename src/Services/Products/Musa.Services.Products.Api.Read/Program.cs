using Musa.Services.Products.BusinessLogic.DataAccess;

WebApplication app = DefaultMusaWebApplication.Create(args, builder =>
{
    builder.Services.AddMusaMongoDbConnectionProvider(builder.Configuration)
        .AddScoped<IProductsReadStore, ProductsReadStore>();
});


app.MapGet("product/{productId}", async (int productId, IProductsReadStore readStore)
    => await readStore.GetFullProduct(productId)); //TODO: result struct gives an error on minimal api?


DefaultMusaWebApplication.Run(app);