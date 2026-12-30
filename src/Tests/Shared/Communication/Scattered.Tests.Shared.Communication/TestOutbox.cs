using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.Outbox;
using Scattered.Shared.Communication.Publisher;
using Scattered.Shared.Serialization;
using Xunit;

namespace Scattered.Tests.Shared.Communication;

/// <summary>
/// Paso 3.4 · Outbox (D6): el relevo publica lo pendiente en orden y lo marca SOLO si RabbitMQ confirma; si falla, no marca,
/// no salta ningún mensaje y reintenta después. La republicación conserva el MessageIdentifier (lo reconoce el inbox).
/// </summary>
public class TestOutbox
{
    public record ProductoCreado(int Id);

    private sealed class AlmacenFalso : IOutboxStore
    {
        public readonly List<OutboxMessage> Filas = new();
        public Task<IReadOnlyList<OutboxMessage>> Pending(int max, CancellationToken c = default) =>
            Task.FromResult<IReadOnlyList<OutboxMessage>>(Filas.Where(f => f.PublishedUtc == null).OrderBy(f => f.CreatedUtc).Take(max).ToList());
        public Task MarkPublished(string id, CancellationToken c = default) { Filas.Single(f => f.Id == id).PublishedUtc = DateTime.UtcNow; return Task.CompletedTask; }
        public Task MarkFailedAttempt(string id, CancellationToken c = default) { Filas.Single(f => f.Id == id).Attempts++; return Task.CompletedTask; }
    }

    private sealed class PublicadorFalso : IExternalMessagePublisher<DomainMessage>, IExchangePublisher<DomainMessage>
    {
        public readonly List<(DomainMessage Mensaje, string? Clave)> Publicados = new();
        public readonly List<string> Exchanges = new();
        public Task PublishTo(string exchange, DomainMessage message, string? routingKey = null, CancellationToken c = default)
        {
            Exchanges.Add(exchange);
            return Publish(message, routingKey, c);
        }
        public int FallarDesde = int.MaxValue;   // a partir de qué publicación «RabbitMQ no confirma»
        public Task Publish(DomainMessage message, string? routingKey = null, CancellationToken c = default)
        {
            if (Publicados.Count >= FallarDesde) throw new TimeoutException("RabbitMQ no confirmó");
            Publicados.Add((message, routingKey));
            return Task.CompletedTask;
        }
        public Task PublishMany(IEnumerable<DomainMessage> messages, string? routingKey = null, CancellationToken c = default) =>
            throw new NotSupportedException();
    }

    private readonly Serializer _serializador = new();

    private (OutboxRelay<DomainMessage> relevo, AlmacenFalso almacen, PublicadorFalso publicador) Armar()
    {
        var almacen = new AlmacenFalso();
        var servicios = new ServiceCollection().AddSingleton<IOutboxStore>(almacen).BuildServiceProvider();
        var publicador = new PublicadorFalso();
        var relevo = new OutboxRelay<DomainMessage>(servicios.GetRequiredService<IServiceScopeFactory>(), _serializador,
            publicador, NullLogger<OutboxRelay<DomainMessage>>.Instance);
        return (relevo, almacen, publicador);
    }

    private OutboxMessage Fila(int id, int segundos)
    {
        OutboxMessage m = OutboxMessage.Domain(new ProductoCreado(id), "internal", _serializador);
        m.CreatedUtc = new DateTime(2026, 12, 29, 20, 0, segundos, DateTimeKind.Utc);
        return m;
    }

    [Fact]
    public async Task R_outbox_publica_lo_pendiente_en_orden_y_lo_marca()
    {
        var (relevo, almacen, publicador) = Armar();
        almacen.Filas.AddRange(new[] { Fila(2, 20), Fila(1, 10), Fila(3, 30) });

        int n = await relevo.PublicarPendientes(CancellationToken.None);

        Assert.Equal(3, n);
        Assert.Equal(new[] { 1, 2, 3 }, publicador.Publicados.Select(p => ((DomainMessage<ProductoCreado>)p.Mensaje).Content.Id));
        Assert.All(publicador.Publicados, p => Assert.Equal("internal", p.Clave));
        Assert.All(almacen.Filas, f => Assert.NotNull(f.PublishedUtc));
        Assert.Equal(0, await relevo.PublicarPendientes(CancellationToken.None));   // lo publicado no se repite
    }

    [Fact]
    public async Task R_outbox_si_rabbitmq_no_confirma_no_marca_ni_salta_y_reintenta()
    {
        var (relevo, almacen, publicador) = Armar();
        almacen.Filas.AddRange(new[] { Fila(1, 10), Fila(2, 20), Fila(3, 30) });
        publicador.FallarDesde = 1;   // confirma el primero; el segundo falla

        await Assert.ThrowsAsync<TimeoutException>(() => relevo.PublicarPendientes(CancellationToken.None));

        Assert.NotNull(almacen.Filas.Single(f => f.Id == Id(almacen, 1)).PublishedUtc);
        Assert.Null(almacen.Filas.Single(f => f.Id == Id(almacen, 2)).PublishedUtc);   // no se marcó…
        Assert.Equal(1, almacen.Filas.Single(f => f.Id == Id(almacen, 2)).Attempts);
        Assert.Null(almacen.Filas.Single(f => f.Id == Id(almacen, 3)).PublishedUtc);   // …ni se saltó al tercero

        publicador.FallarDesde = int.MaxValue;   // RabbitMQ vuelve
        Assert.Equal(2, await relevo.PublicarPendientes(CancellationToken.None));
        Assert.All(almacen.Filas, f => Assert.NotNull(f.PublishedUtc));
    }

    [Fact]
    public async Task R_outbox_la_republicacion_conserva_el_message_identifier()
    {
        var (relevo, almacen, publicador) = Armar();
        OutboxMessage fila = Fila(7, 10);
        almacen.Filas.Add(fila);

        await relevo.PublicarPendientes(CancellationToken.None);
        fila.PublishedUtc = null;   // como si el relevo hubiera caído entre publicar y marcar
        await relevo.PublicarPendientes(CancellationToken.None);

        Assert.Equal(2, publicador.Publicados.Count);
        Assert.All(publicador.Publicados, p => Assert.Equal(fila.Id, p.Mensaje.MessageIdentifier));   // el inbox lo reconoce
    }

    private static string Id(AlmacenFalso almacen, int productoId) =>
        almacen.Filas.Single(f => f.Payload.Contains($"\"Id\":{productoId}")).Id;

    /// <summary>Un proceso con dos contextos (D20): cada relevo lee SU outbox y publica en SU exchange.</summary>
    [Fact]
    public async Task R_outbox_un_relevo_por_contexto_publica_en_su_propio_exchange()
    {
        var almacen = new AlmacenFalso();
        almacen.Filas.Add(Fila(1, 10));
        var servicios = new ServiceCollection().AddSingleton(almacen).BuildServiceProvider();
        var publicador = new PublicadorFalso();
        var relevo = new OutboxRelay<DomainMessage, AlmacenFalso>(servicios.GetRequiredService<IServiceScopeFactory>(), _serializador,
            publicador, NullLogger.Instance, "musa.organization");

        Assert.Equal(1, await relevo.PublicarPendientes(CancellationToken.None));
        Assert.Equal(new[] { "musa.organization" }, publicador.Exchanges);
        Assert.NotNull(almacen.Filas[0].PublishedUtc);
    }
}
