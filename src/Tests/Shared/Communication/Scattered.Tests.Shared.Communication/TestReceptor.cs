using System.Text;
using Moq;
using RabbitMQ.Client;
using Scattered.Shared.Communication.Consumer.Handler;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.RabbitMQ.Consumer;
using Scattered.Shared.Serialization;
using Xunit;

namespace Scattered.Tests.Shared.Communication;

/// <summary>
/// Paso 3.5 · Receptor de RabbitMQ: reintentos antes de la cola de muertos (spec §7) y mensajes ilegibles (veneno), con un
/// canal simulado. La primera espera se acorta a 1 ms para no tardar 15 s.
/// </summary>
public class TestReceptor
{
    public record Aviso(string Texto);

    private readonly Mock<IModel> _canal = new();
    private readonly Mock<IHandleMessage> _tuberia = new();
    private readonly Serializer _serializador = new();

    private RabbitMQMessageReceiver Receptor() =>
        new(_canal.Object, _serializador, _tuberia.Object, primeraEspera: TimeSpan.FromMilliseconds(1));

    private void Entregar(string? tipo, byte[] cuerpo)
    {
        var propiedades = new Mock<IBasicProperties>();
        propiedades.SetupGet(p => p.Type).Returns(tipo!);
        Receptor().HandleBasicDeliver("c", 42, false, "order.exchange", "order", propiedades.Object, cuerpo);
    }

    private byte[] MensajeValido() => _serializador.SerializeObjectToByteArray(
        new IntegrationMessage<Aviso>("m-1", nameof(Aviso), new Aviso("hola"), new Metadata("c", DateTime.UtcNow)));

    private static string TipoValido => typeof(IntegrationMessage<Aviso>).AssemblyQualifiedName!;

    [Fact]
    public void A_version_desconocida_un_tipo_que_no_existe_va_a_la_cola_de_muertos_sin_reintentos()
    {
        Entregar("Tipo.Que.No.Existe, Nada", Encoding.UTF8.GetBytes("{}"));

        _canal.Verify(c => c.BasicReject(42, false), Times.Once);
        _canal.Verify(c => c.BasicAck(It.IsAny<ulong>(), It.IsAny<bool>()), Times.Never);
        _tuberia.Verify(t => t.Handle(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void A_version_desconocida_un_json_roto_va_a_la_cola_de_muertos_sin_reintentos()
    {
        Entregar(TipoValido, Encoding.UTF8.GetBytes("{esto no es json"));

        _canal.Verify(c => c.BasicReject(42, false), Times.Once);
        _tuberia.Verify(t => t.Handle(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void R_reintentos_un_handler_que_siempre_falla_se_intenta_5_veces_y_va_a_la_cola_de_muertos()
    {
        _tuberia.Setup(t => t.Handle(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("falla simulada"));

        Entregar(TipoValido, MensajeValido());

        _tuberia.Verify(t => t.Handle(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Exactly(RabbitMQMessageReceiver.Intentos));
        _canal.Verify(c => c.BasicReject(42, false), Times.Once);
        _canal.Verify(c => c.BasicAck(It.IsAny<ulong>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void R_reintentos_si_un_reintento_funciona_se_confirma_y_no_va_a_la_cola_de_muertos()
    {
        int llamadas = 0;
        _tuberia.Setup(t => t.Handle(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()))
            .Returns(() => ++llamadas < 3 ? throw new InvalidOperationException("falla pasajera") : Task.CompletedTask);

        Entregar(TipoValido, MensajeValido());

        Assert.Equal(3, llamadas);
        _canal.Verify(c => c.BasicAck(42, false), Times.Once);
        _canal.Verify(c => c.BasicReject(It.IsAny<ulong>(), It.IsAny<bool>()), Times.Never);
    }
}
