using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Musa.Contracts.Catalog;
using Musa.Shared.Databases.MongoDb;

namespace Musa.Services.Catalog.Api.Read;

/// <summary>Un producto tal como se enseña: un solo documento, con el nombre de su categoría ya incluido (D56).</summary>
public record Ficha([property: BsonId] int ProductId, string ProductCode, string Name, int CategoryId, string CategoryName,
    [property: BsonRepresentation(BsonType.Decimal128)] decimal Price, int Stock, string? Description, bool IsActive, long Version)
{
    public static Ficha De(ProductSnapshot p) => new(p.ProductId, p.ProductCode, p.Name, p.CategoryId, p.CategoryName, p.Price, p.Stock,
        p.Description, p.IsActive, p.Version);
}

/// <summary>Dónde viven las fichas. Una interfaz para probar la regla de la versión sin MongoDB.</summary>
public interface IFichas
{
    /// <summary>Cambia la ficha si existe con una versión menor. Falso si no existe o si la que hay es igual o más nueva.</summary>
    Task<bool> CambiarSiEsMenor(Ficha ficha, CancellationToken ct);
    /// <summary>Agrega la ficha. Falso si ya existe.</summary>
    Task<bool> Agregar(Ficha ficha, CancellationToken ct);
}

/// <summary>
/// R-vista-por-version (D57): una ficha entra solo si es más nueva que la que hay. Los mensajes pueden llegar repetidos, en
/// desorden o a la vez: gana siempre la versión mayor, así que no hace falta inbox.
/// </summary>
public static class Actualizar
{
    public static async Task<bool> Aplicar(IFichas fichas, Ficha nueva, CancellationToken ct = default) =>
        await fichas.CambiarSiEsMenor(nueva, ct)
        || await fichas.Agregar(nueva, ct)
        || await fichas.CambiarSiEsMenor(nueva, ct);   // otro la agregó en medio, quizá con una versión menor
}

/// <summary>
/// La vista en MongoDB. Se puede borrar: vuelve a llenarse con tools/operacion/vista-catalogo.sh. Hasta que está completa no
/// responde, para no enseñar un catálogo a medias; mientras, la tienda lee de Write (D59).
/// </summary>
public class VistaDelCatalogo(IServiceScopeFactory scopes) : IFichas
{
    private record Estado([property: BsonId] string Id, DateTime DesdeUtc);
    private const string Completa = "completa";

    private readonly Lazy<IMongoDatabase> _base = new(() =>
    {
        using IServiceScope scope = scopes.CreateScope();   // el proveedor de conexión es scoped; el cliente, uno por proceso
        return new MongoClient(scope.ServiceProvider.GetRequiredService<IMongoDbConnectionProvider>().GetMongoUrl())
            .GetDatabase(scope.ServiceProvider.GetRequiredService<IOptions<DatabaseConfiguration>>().Value.DatabaseName);
    });
    private IMongoCollection<Ficha> Fichas => _base.Value.GetCollection<Ficha>("Products");
    private IMongoCollection<Estado> Estados => _base.Value.GetCollection<Estado>("State");

    public async Task<bool> CambiarSiEsMenor(Ficha ficha, CancellationToken ct) =>
        (await Fichas.ReplaceOneAsync(f => f.ProductId == ficha.ProductId && f.Version < ficha.Version, ficha, cancellationToken: ct)).MatchedCount == 1;

    public async Task<bool> Agregar(Ficha ficha, CancellationToken ct)
    {
        try { await Fichas.InsertOneAsync(ficha, cancellationToken: ct); return true; }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey) { return false; }
    }

    /// <summary>Las fichas, o null si la vista no está completa (recién creada, borrada o llenándose).</summary>
    public async Task<List<Ficha>?> Todas(bool incluirRetiradas, CancellationToken ct)
    {
        var completa = Estados.Find(e => e.Id == Completa).AnyAsync(ct);
        var fichas = Fichas.Find(incluirRetiradas ? Builders<Ficha>.Filter.Empty : Builders<Ficha>.Filter.Eq(f => f.IsActive, true))
            .SortBy(f => f.ProductId).ToListAsync(ct);
        await Task.WhenAll(completa, fichas);
        return await completa ? await fichas : null;
    }

    public async Task<Ficha?> Una(int id, CancellationToken ct) => await Fichas.Find(f => f.ProductId == id).SingleOrDefaultAsync(ct);
    public Task<long> Cuantas(CancellationToken ct) => Fichas.CountDocumentsAsync(Builders<Ficha>.Filter.Empty, cancellationToken: ct);
    public Task MarcarCompleta(CancellationToken ct) =>
        Estados.ReplaceOneAsync(e => e.Id == Completa, new Estado(Completa, DateTime.UtcNow), new ReplaceOptions { IsUpsert = true }, ct);
}

public class AlCambiarUnProducto(VistaDelCatalogo vista) : IIntegrationMessageHandler<ProductSnapshot>
{
    public Task Handle(IntegrationMessage<ProductSnapshot> m, CancellationToken ct = default) => Actualizar.Aplicar(vista, Ficha.De(m.Content), ct);
}
