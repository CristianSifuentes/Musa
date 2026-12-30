using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;

namespace Musa.Shared.Databases.MongoDb;

public static class MongoDbDependencyInjection
{
    public static IServiceCollection AddMongoDbConnectionProvider(this IServiceCollection serviceCollection)
    {
        // MongoDB.Driver 3 ya no supone un formato para los Guid (GuidRepresentation.Unspecified) y se niega a guardarlos. Los
        // datos que ya existen (los AggregateId del event store de Orders) están en el formato heredado de C# (UUID subtipo 3):
        // se fija ESE formato para seguir leyéndolos y escribirlos igual. Pasar a Standard (subtipo 4) sería una migración aparte.
        BsonSerializer.TryRegisterSerializer(new GuidSerializer(GuidRepresentation.CSharpLegacy));
        var conventionPack = new ConventionPack { new IgnoreExtraElementsConvention(true) };
        ConventionRegistry.Register("IgnoreExtraElements", conventionPack, type => true);
        // MongoDB.Driver 2.19 only (de)serializes allow-listed types stored as object, which is how events are saved in the event store.
        BsonSerializer.TryRegisterSerializer(new ObjectSerializer(type =>
            ObjectSerializer.DefaultAllowedTypes(type) || type.FullName?.StartsWith("Musa.") == true));
        
        serviceCollection.TryAddKeyedSingleton<Musa.Shared.Secrets.CadenaDeConexionEnCache>(MongoDbConnectionProvider.ClaveCache);   // D26
        return serviceCollection.AddScoped<IMongoDbConnectionProvider, MongoDbConnectionProvider>(); 
    }
    
    public static IServiceCollection AddMongoDbDatabaseConfiguration(this IServiceCollection serviceCollection, IConfiguration configuration)
    {
        serviceCollection.Configure<DatabaseConfiguration>(configuration.GetSection("Database:MongoDb"));
        return serviceCollection;
    }


    public static IServiceCollection AddMongoHealthCheck(this IServiceCollection serviceCollection, string name)
    {
        ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
        string mongoConnectionString = serviceProvider.GetRequiredService<IMongoDbConnectionProvider>().GetMongoConnectionString();
        
        // HealthChecks.MongoDb 9 recibe un cliente en lugar de la cadena. Uno solo para todas las comprobaciones (un MongoClient
        // tiene su propio pool de conexiones: crear uno por comprobación las agotaría).
        var cliente = new Lazy<IMongoClient>(() => new MongoClient(mongoConnectionString));
        serviceCollection.AddHealthChecks().AddMongoDb(clientFactory: _ => cliente.Value, name: name, failureStatus: HealthStatus.Unhealthy);
        
        return serviceCollection;
    }
    
}

//nullables are a pain in the ass for the configuration files
public class DatabaseConfiguration
{
    public string DatabaseName { get; set; } = default!;
}

public class MongoEventStoreConfiguration
{
    public string DatabaseName { get; set; } = default!;
    public string CollectionName { get; set; } = default!;
}



