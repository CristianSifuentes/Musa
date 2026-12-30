using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Scattered.Shared.Communication.Consumer.Handler;
using Scattered.Shared.Communication.Consumer.Inbox;
using Scattered.Shared.Communication.Messages;
using Xunit;

namespace Scattered.Tests.Shared.Communication;

/// <summary>
/// Paso 3.3 · Inbox (D6): entregar dos veces el mismo mensaje produce un solo efecto. Primero el efecto, después la
/// marca: si el handler falla, el mensaje NO queda marcado y la reentrega lo vuelve a procesar.
/// </summary>
public class TestInbox
{
    public record Aviso(string Texto);

    private sealed class Contador : IIntegrationMessageHandler<Aviso>
    {
        public int Veces;
        public bool Fallar;
        public Task Handle(IntegrationMessage<Aviso> message, CancellationToken cancelToken = default)
        {
            if (Fallar) throw new InvalidOperationException("falla simulada del efecto");
            Veces++;
            return Task.CompletedTask;
        }
    }

    private sealed class Entorno : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Pruebas";
        public string ApplicationName { get; set; } = "Pruebas.Consumer";
        public string ContentRootPath { get; set; } = "/";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private static (HandleMessage tuberia, Contador contador, InMemoryInbox inbox) Armar(IHostEnvironment? entorno = null)
    {
        var contador = new Contador();
        var inbox = new InMemoryInbox();
        var tuberia = new HandleMessage(new MessageHandlerRegistry(new IMessageHandler[] { contador }), inbox,
            entorno ?? new Entorno(), NullLogger<HandleMessage>.Instance);
        return (tuberia, contador, inbox);
    }

    private static IntegrationMessage<Aviso> Mensaje(string id) =>
        new(id, nameof(Aviso), new Aviso("hola"), new Metadata("c", DateTime.UtcNow));

    [Fact]
    public async Task A_mensaje_repetido_dos_entregas_un_solo_efecto()
    {
        var (tuberia, contador, _) = Armar();
        var mensaje = Mensaje("m-1");

        await tuberia.Handle(mensaje);
        await tuberia.Handle(mensaje);   // la reentrega de RabbitMQ

        Assert.Equal(1, contador.Veces);
    }

    [Fact]
    public async Task R_inbox_mensajes_distintos_se_procesan_todos()
    {
        var (tuberia, contador, _) = Armar();

        await tuberia.Handle(Mensaje("m-1"));
        await tuberia.Handle(Mensaje("m-2"));

        Assert.Equal(2, contador.Veces);
    }

    [Fact]
    public async Task R_inbox_si_el_efecto_falla_el_mensaje_no_queda_marcado()
    {
        var (tuberia, contador, inbox) = Armar();
        var mensaje = Mensaje("m-1");

        contador.Fallar = true;
        await Assert.ThrowsAnyAsync<Exception>(() => tuberia.Handle(mensaje));   // el efecto falla…
        Assert.False(await inbox.AlreadyProcessed("Pruebas.Consumer", "m-1"));

        contador.Fallar = false;
        await tuberia.Handle(mensaje);   // la reentrega SÍ lo procesa
        Assert.Equal(1, contador.Veces);
    }

    [Fact]
    public async Task R_inbox_cada_consumer_tiene_su_propia_memoria()
    {
        var inbox = new InMemoryInbox();
        await inbox.MarkProcessed("Orders.Consumer", "m-1");

        Assert.True(await inbox.AlreadyProcessed("Orders.Consumer", "m-1"));
        Assert.False(await inbox.AlreadyProcessed("Notifications.Consumer", "m-1"));   // otro consumer sí debe procesarlo
    }
}

/// <summary>Paso 3.4b · El consumer continúa la traza del mensaje que recibe.</summary>
public class TestTrazaEnConsumer
{
    public record Aviso(string Texto);

    private sealed class Espia : IIntegrationMessageHandler<Aviso>
    {
        public string? TrazaVista;
        public string? TraceparentQuePublicaria;
        public Task Handle(IntegrationMessage<Aviso> message, CancellationToken cancelToken = default)
        {
            TrazaVista = System.Diagnostics.Activity.Current?.TraceId.ToString();
            TraceparentQuePublicaria = MetadataFactory.ForPublish(null).Traceparent;   // lo que llevaría un mensaje publicado aquí
            return Task.CompletedTask;
        }
    }

    private sealed class Entorno : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Pruebas";
        public string ApplicationName { get; set; } = "Pruebas.Consumer";
        public string ContentRootPath { get; set; } = "/";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    [Fact]
    public async Task R_trazas_el_consumer_continua_la_traza_que_recibe()
    {
        const string traza = "0af7651916cd43dd8448eb211c80319c";
        var espia = new Espia();
        var tuberia = new HandleMessage(new MessageHandlerRegistry(new IMessageHandler[] { espia }), new InMemoryInbox(),
            new Entorno(), NullLogger<HandleMessage>.Instance);
        var mensaje = new IntegrationMessage<Aviso>("m-1", nameof(Aviso), new Aviso("hola"),
            new Metadata("c", DateTime.UtcNow, $"00-{traza}-b7ad6b7169203331-01"));

        await tuberia.Handle(mensaje);

        Assert.Equal(traza, espia.TrazaVista);
        Assert.StartsWith($"00-{traza}-", espia.TraceparentQuePublicaria);   // lo que publique sigue en la misma traza
        Assert.Null(System.Diagnostics.Activity.Current);                    // y la actividad se cerró al terminar
    }
}
