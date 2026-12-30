using Moq;
using Musa.Shared.Communication.Consumer.Handler;
using Musa.Shared.Communication.Messages;
using Musa.Shared.Communication.RabbitMQ.Consumer;
using Musa.Shared.Serialization;
using Newtonsoft.Json;
using RabbitMQ.Client;
using Xunit;

namespace Musa.Tests.Shared.Communication;

/// <summary>
/// El proyecto se llamó Scattered hasta el 30/12/2026: un mensaje que ya estaba en una cola, un outbox o un event store
/// trae el nombre de tipo de entonces. Tiene que seguir leyéndose (NombresDeTipo, BinderCompatible).
/// </summary>
public class TestNombresViejos
{
    public record Aviso(string Texto);
    public interface IContenido { }
    public record Nota(string Texto) : IContenido;
    public record Caja(IContenido Contenido);

    private static string Viejo(Type t) => t.AssemblyQualifiedName!.Replace("Musa.", "Scattered.");

    [Fact]
    public void Un_nombre_de_tipo_de_antes_del_cambio_se_resuelve_al_tipo_actual()
    {
        Type actual = typeof(IntegrationMessage<Aviso>);
        Assert.Contains("Scattered.Shared.Communication", Viejo(actual));
        Assert.Null(Type.GetType(Viejo(actual), throwOnError: false));
        Assert.Equal(actual, NombresDeTipo.Resolver(Viejo(actual)));
    }

    [Fact]
    public void El_receptor_procesa_y_confirma_un_mensaje_con_la_cabecera_Type_de_antes_del_cambio()
    {
        var canal = new Mock<IModel>(); var tuberia = new Mock<IHandleMessage>(); var serializador = new Serializer();
        byte[] cuerpo = serializador.SerializeObjectToByteArray(
            new IntegrationMessage<Aviso>("m-1", nameof(Aviso), new Aviso("hola"), new Metadata("c", DateTime.UtcNow)));
        var propiedades = new Mock<IBasicProperties>();
        propiedades.SetupGet(p => p.Type).Returns(Viejo(typeof(IntegrationMessage<Aviso>)));

        new RabbitMQMessageReceiver(canal.Object, serializador, tuberia.Object, TimeSpan.FromMilliseconds(1))
            .HandleBasicDeliver("c", 7, false, "x", "y", propiedades.Object, cuerpo);

        tuberia.Verify(t => t.Handle(It.IsAny<IMessage>(), It.IsAny<CancellationToken>()), Times.Once);
        canal.Verify(c => c.BasicAck(7, false), Times.Once);
        canal.Verify(c => c.BasicReject(It.IsAny<ulong>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Un_dollar_type_de_antes_del_cambio_se_deserializa()
    {
        var ajustes = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.Auto, SerializationBinder = new BinderCompatible() };
        string json = JsonConvert.SerializeObject(new Caja(new Nota("hola")), ajustes);
        string viejo = json.Replace("Musa.", "Scattered.");
        Assert.Contains("Scattered.", viejo);

        Caja leida = JsonConvert.DeserializeObject<Caja>(viejo, ajustes)!;

        Assert.Equal("hola", Assert.IsType<Nota>(leida.Contenido).Texto);
    }
}
