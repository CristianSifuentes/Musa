using Musa.Services.Orders.BusinessLogic.Data.External;
using Musa.Services.Orders.BusinessLogic.Services.External;
using Musa.Shared.Setup.Databases;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Musa.Services.Orders.BusinessLogic;

public static class OrdersBusinessLogicDependencyInjection
{
    public static void AddProductService(this IServiceCollection serviceCollection, IConfiguration configuration)
    {
        serviceCollection.AddMusaMongoDbConnectionProvider(configuration, "productStore");
        serviceCollection.AddScoped<IProductRepository, ProductRepository>();
        serviceCollection.AddScoped<IProductNameService, ProductNameService>();
        serviceCollection.AddHttpClient();
        //For now we do not need redis, as is only for local, in prod I recommend redis.
        serviceCollection.AddDistributedMemoryCache();
    }
    
    
}