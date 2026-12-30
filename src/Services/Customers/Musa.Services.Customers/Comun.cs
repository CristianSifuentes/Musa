using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Musa.Shared.Communication.Outbox;

namespace Musa.Services.Customers;

/// <summary>
/// La base de un contexto con outbox (D6). Este proceso aloja dos contextos (D20), cada uno con SU base, SU usuario y SU
/// outbox; lo único que comparten es el proceso. Nada de un contexto usa el DbContext del otro.
/// </summary>
public abstract class ContextoConOutbox(DbContextOptions options) : DbContext(options), IOutboxStore
{
    public DbSet<OutboxMessage> Outbox => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<OutboxMessage>(e => { e.ToTable("Outbox"); e.HasKey(m => m.Id); });

    public async Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken cancellationToken = default) =>
        await Outbox.AsNoTracking().Where(m => m.PublishedUtc == null).OrderBy(m => m.CreatedUtc).Take(max).ToListAsync(cancellationToken);

    public Task MarkPublished(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.PublishedUtc, DateTime.UtcNow), cancellationToken);

    public Task MarkFailedAttempt(string id, CancellationToken cancellationToken = default) =>
        Outbox.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, m => m.Attempts + 1), cancellationToken);

    /// <summary>Anota en el outbox el evento de integración, con la clave del anexo «Name.vVersion».</summary>
    public void Anunciar<T>(T evento, ISerializer serializer) where T : notnull =>
        Outbox.Add(OutboxMessage.Integration(evento, $"{typeof(T).Name}.v{ContractVersionAttribute.Of(typeof(T))}", serializer));

    /// <summary>
    /// Una escritura: el cambio y su evento en UNA transacción, dentro de la execution strategy (reintentos de SQL Server).
    /// Errores de la base a ProblemDetails: único repetido → 409; referencia inexistente → 400.
    /// </summary>
    public async Task<IResult> EnTransaccion(Func<Task<IResult>> trabajo, string queEsUnico)
    {
        try
        {
            return await Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                ChangeTracker.Clear();
                await using var transaccion = await Database.BeginTransactionAsync();
                IResult resultado = await trabajo();
                await transaccion.CommitAsync();
                return resultado;
            });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            return Results.Problem(statusCode: 409, title: $"Ya existe: {queEsUnico} es único.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return Results.Problem(statusCode: 400, title: "Una referencia no existe (tipo, país o sucursal).");
        }
    }

    public static IResult NoExiste(string que, int id) => Results.Problem(statusCode: 404, title: $"No existe {que} {id}");
}

/// <summary>Validaciones de forma comunes (puras). Devuelven errores por campo, como ValidationProblem.</summary>
public static class Forma
{
    public static void Texto(Dictionary<string, string[]> e, string campo, string? valor, int largo, bool obligatorio = true)
    {
        if (string.IsNullOrWhiteSpace(valor)) { if (obligatorio) e[campo] = [$"{campo} es obligatorio."]; }
        else if (valor.Trim().Length > largo) e[campo] = [$"{campo} tiene como máximo {largo} caracteres."];
    }

    /// <summary>Regla R-emails-unicos (forma): un email con usuario, @ y dominio con punto. Único lo garantiza la base.</summary>
    public static void Email(Dictionary<string, string[]> e, string? email)
    {
        Texto(e, "Email", email, 120);
        if (e.ContainsKey("Email")) return;
        string v = email!.Trim();
        int arroba = v.IndexOf('@');
        if (arroba <= 0 || arroba != v.LastIndexOf('@') || !v[(arroba + 1)..].Contains('.') || v.EndsWith('.') || v.Contains(' '))
            e["Email"] = ["El email no es válido."];
    }

    /// <summary>
    /// Regla R-maestro-retirado (D28): lo retirado no se acepta en un alta ni al cambiar la referencia. Lo que ya lo usaba
    /// (<paramref name="anterior"/> igual a <paramref name="id"/>) sigue siendo válido. No opina de lo que no existe.
    /// </summary>
    public static void NoRetirado(Dictionary<string, string[]> e, string campo, string que, int id, int? anterior, bool? activo)
    {
        if (activo == false && anterior != id) e[campo] = [$"{que} {id} está retirado: no se puede usar en algo nuevo."];
    }

    public static void Id(Dictionary<string, string[]> e, string campo, int valor)
    {
        if (valor <= 0) e[campo] = [$"{campo} es obligatorio."];
    }
}
