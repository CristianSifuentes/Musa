using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Scattered.Shared.Communication.Outbox;
using Scattered.Shared.Databases.MongoDb;

namespace Scattered.Shared.Setup.Services;

/// <summary>
/// El outbox de un servicio con event sourcing en Mongo (D21, paso 3.4b): los mensajes pendientes viven DENTRO de los
/// documentos de los eventos (campo «Outbox»), escritos en la misma operación atómica que el evento. Este almacén se los
/// entrega al relevo y los marca. Se lee como BsonDocument para no deserializar el contenido polimórfico de los eventos.
/// Un solo MongoClient para todo el proceso.
/// </summary>
public sealed class MongoEventStoreOutbox : IOutboxStore
{
    private readonly Lazy<Task<IMongoCollection<BsonDocument>>> _eventos;

    public MongoEventStoreOutbox(IServiceScopeFactory scopes)
    {
        _eventos = new Lazy<Task<IMongoCollection<BsonDocument>>>(async () =>
        {
            using IServiceScope scope = scopes.CreateScope();
            var conexion = scope.ServiceProvider.GetRequiredService<IMongoDbConnectionProvider>();
            var configuracion = scope.ServiceProvider.GetRequiredService<IOptions<MongoEventStoreConfiguration>>().Value;
            IMongoCollection<BsonDocument> eventos = new MongoClient(conexion.GetMongoUrl())
                .GetDatabase(configuracion.DatabaseName).GetCollection<BsonDocument>(configuracion.CollectionName);
            // Índice parcial: solo los eventos que llevan mensaje, para encontrar rápido los pendientes.
            await eventos.Indexes.CreateOneAsync(new CreateIndexModel<BsonDocument>(
                Builders<BsonDocument>.IndexKeys.Ascending("Outbox.PublishedUtc").Ascending("_id"),
                new CreateIndexOptions<BsonDocument>
                {
                    Name = "outbox_pendientes",
                    PartialFilterExpression = Builders<BsonDocument>.Filter.Exists("Outbox")
                }));
            return eventos;
        });
    }

    public async Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default)
    {
        IMongoCollection<BsonDocument> eventos = await _eventos.Value;
        var pendientes = Builders<BsonDocument>.Filter.Exists("Outbox")
                         & Builders<BsonDocument>.Filter.Eq("Outbox.PublishedUtc", BsonNull.Value);
        List<BsonDocument> documentos = await eventos.Find(pendientes)
            .Sort(Builders<BsonDocument>.Sort.Ascending("_id"))   // orden de llegada
            .Project(Builders<BsonDocument>.Projection.Include("Outbox"))
            .Limit(max).ToListAsync(cancellationToken);
        return documentos.Select(d => d["Outbox"].AsBsonDocument).Select(o => new OutboxMessage
        {
            Id = o["_id"].AsString,   // Mongo guarda la propiedad Id como _id, también en un subdocumento
            MessageType = o["MessageType"].AsString,
            Payload = o["Payload"].AsString,
            RoutingKey = o.GetValue("RoutingKey", BsonNull.Value).IsBsonNull ? null : o["RoutingKey"].AsString,
            CreatedUtc = o["CreatedUtc"].ToUniversalTime(),
            Attempts = o.GetValue("Attempts", 0).ToInt32()
        }).ToList();
    }

    public async Task MarkPublished(string id, CancellationToken cancellationToken = default)
    {
        IMongoCollection<BsonDocument> eventos = await _eventos.Value;
        await eventos.UpdateOneAsync(Builders<BsonDocument>.Filter.Eq("Outbox._id", id),
            Builders<BsonDocument>.Update.Set("Outbox.PublishedUtc", DateTime.UtcNow), cancellationToken: cancellationToken);
    }

    public async Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default)
    {
        IMongoCollection<BsonDocument> eventos = await _eventos.Value;
        await eventos.UpdateOneAsync(Builders<BsonDocument>.Filter.Eq("Outbox._id", id),
            Builders<BsonDocument>.Update.Inc("Outbox.Attempts", 1), cancellationToken: cancellationToken);
    }
}

public static class OutboxEntryMapping
{
    /// <summary>Un mensaje del outbox, en la forma en que viaja dentro del documento de un evento (D21).</summary>
    public static Scattered.Shared.EventSourcing.OutboxEntry ToEventStoreEntry(this OutboxMessage mensaje) => new()
    {
        Id = mensaje.Id, MessageType = mensaje.MessageType, Payload = mensaje.Payload, RoutingKey = mensaje.RoutingKey,
        CreatedUtc = mensaje.CreatedUtc, PublishedUtc = null, Attempts = 0
    };
}
