using Musa.Shared.Databases.MongoDb;
using Microsoft.Extensions.Configuration;

namespace Musa.Shared.Setup.Databases;

public static class MongoDb
{
    public static IServiceCollection AddMusaMongoDbConnectionProvider(this IServiceCollection serviceCollection,
        IConfiguration configuration, string name = "mongodb")
    {
        return serviceCollection
            .AddMongoDbConnectionProvider()
            .AddMongoDbDatabaseConfiguration(configuration)
            .AddMongoHealthCheck(name);
    }
}