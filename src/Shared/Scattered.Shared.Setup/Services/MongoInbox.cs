using Microsoft.Extensions.DependencyInjection.Extensions;
using Scattered.Shared.Setup.Databases;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Scattered.Shared.Communication.Consumer.Inbox;
using Scattered.Shared.Databases.MongoDb;

namespace Scattered.Shared.Setup.Services;

/// <summary>
/// Inbox en la base Mongo del servicio (colección <c>Inbox</c>), para los consumers cuyo efecto vive en Mongo: sobrevive a
/// los reinicios. Un documento por mensaje procesado, con _id = «consumer:MessageIdentifier» (único sin índice extra).
/// Vence a los 30 días (índice TTL): una reentrega de RabbitMQ nunca tarda tanto, y la colección no crece sin fin.
/// Un solo MongoClient para todo el proceso: uno por mensaje abriría un pool de conexiones nuevo cada vez.
/// </summary>
public sealed class MongoInbox : IInbox
{
    public const string Coleccion = "Inbox";
    private static readonly TimeSpan Retencion = TimeSpan.FromDays(30);

    private readonly Lazy<Task<IMongoCollection<Registro>>> _coleccion;

    public MongoInbox(IServiceScopeFactory scopes)
    {
        _coleccion = new Lazy<Task<IMongoCollection<Registro>>>(async () =>
        {
            using IServiceScope scope = scopes.CreateScope();   // el proveedor de conexión es scoped (lee Vault y Consul)
            var conexion = scope.ServiceProvider.GetRequiredService<IMongoDbConnectionProvider>();
            var configuracion = scope.ServiceProvider.GetRequiredService<IOptions<DatabaseConfiguration>>().Value;
            IMongoCollection<Registro> coleccion = new MongoClient(conexion.GetMongoUrl())
                .GetDatabase(configuracion.DatabaseName).GetCollection<Registro>(Coleccion);
            await coleccion.Indexes.CreateOneAsync(new CreateIndexModel<Registro>(
                Builders<Registro>.IndexKeys.Ascending(r => r.ProcessedUtc),
                new CreateIndexOptions { Name = "vence", ExpireAfter = Retencion }));
            return coleccion;
        });
    }

    public async Task<bool> AlreadyProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default)
    {
        IMongoCollection<Registro> coleccion = await _coleccion.Value;
        return await coleccion.Find(r => r.Id == Clave(consumer, messageIdentifier)).AnyAsync(cancellationToken);
    }

    public async Task MarkProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default)
    {
        IMongoCollection<Registro> coleccion = await _coleccion.Value;
        var registro = new Registro(Clave(consumer, messageIdentifier), consumer, messageIdentifier, DateTime.UtcNow);
        await coleccion.ReplaceOneAsync(r => r.Id == registro.Id, registro, new ReplaceOptions { IsUpsert = true }, cancellationToken);
    }

    private static string Clave(string consumer, string messageIdentifier) => $"{consumer}:{messageIdentifier}";

    public record Registro([property: BsonId] string Id, string Consumer, string MessageIdentifier, DateTime ProcessedUtc);
}

public static class MongoInboxDependencyInjection
{
    /// <summary>Usa la colección Inbox de la base Mongo del servicio en lugar del inbox en memoria.</summary>
    public static IServiceCollection AddMongoInbox(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScatteredMongoDbConnectionProvider(configuration, "mongodb-inbox");
        services.RemoveAll<IInbox>();
        services.AddSingleton<IInbox, MongoInbox>();
        return services;
    }
}
