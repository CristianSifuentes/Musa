using System.Diagnostics;
using System.Text;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.Publisher.Domain;
using Scattered.Shared.Communication.Publisher.Integration;
using Scattered.Shared.Serialization;
using Xunit;

namespace Scattered.Tests.Shared.Communication;

/// <summary>
/// Paso 3.1 · Sobre de los mensajes v2 (anexo de contratos): solo agrega dos campos opcionales, <c>Version</c> y
/// <c>Metadata.Traceparent</c>, así que es compatible en los dos sentidos.
/// </summary>
public class TestSobreV2
{
    public record ProductoDePrueba(int Id, string Nombre);

    [ContractVersion(2)]
    public record ProductoDePruebaV2(int Id, string Nombre, string Codigo);

    /// <summary>La forma del sobre ANTES de v2, como la conoce un consumer viejo.</summary>
    public record SobreV1<T>(string MessageIdentifier, string Name, T Content, MetadataV1 Metadata);
    public record MetadataV1(string CorrelationId, DateTime CreatedUtc);

    private readonly Serializer _serializador = new();

    [Fact]
    public void R_sobre_v2_sin_atributo_la_version_es_1()
    {
        var mensaje = (IntegrationMessage<ProductoDePrueba>)IntegrationMessageMapper.MapToMessage(
            new ProductoDePrueba(1, "Óleo"), MetadataFactory.ForPublish(null));

        Assert.Equal(1, mensaje.Version);
    }

    [Fact]
    public void R_sobre_v2_la_version_sale_del_atributo_del_contrato()
    {
        var integracion = (IntegrationMessage<ProductoDePruebaV2>)IntegrationMessageMapper.MapToMessage(
            new ProductoDePruebaV2(1, "Óleo", "PINT-001"), MetadataFactory.ForPublish(null));
        var dominio = (DomainMessage<ProductoDePruebaV2>)DomainMessageMapper.MapToMessage(
            new ProductoDePruebaV2(1, "Óleo", "PINT-001"), MetadataFactory.ForPublish(null));

        Assert.Equal(2, integracion.Version);
        Assert.Equal(2, dominio.Version);
    }

    [Fact]
    public void R_sobre_v2_el_traceparent_sale_de_la_traza_actual()
    {
        using var fuente = new ActivitySource("pruebas.sobre");
        using var oyente = new ActivityListener
        {
            ShouldListenTo = s => s.Name == "pruebas.sobre",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(oyente);
        using Activity? actividad = fuente.StartActivity("publicar");

        Metadata metadata = MetadataFactory.ForPublish(null);

        Assert.NotNull(actividad);
        Assert.Equal(actividad!.Id, metadata.Traceparent);
        Assert.Matches("^00-[0-9a-f]{32}-[0-9a-f]{16}-[0-9a-f]{2}$", metadata.Traceparent!);   // formato W3C (las banderas pueden ser 01, 03…)
    }

    [Fact]
    public void R_sobre_v2_sin_traza_el_traceparent_queda_vacio_y_se_respeta_el_que_llega()
    {
        Assert.Null(Activity.Current);
        Assert.Null(MetadataFactory.ForPublish(null).Traceparent);

        var propia = new Metadata("c-1", new DateTime(2026, 12, 29, 0, 0, 0, DateTimeKind.Utc), "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01");
        Metadata resultado = MetadataFactory.ForPublish(propia);
        Assert.Equal(propia.CorrelationId, resultado.CorrelationId);
        Assert.Equal(propia.Traceparent, resultado.Traceparent);
    }

    [Fact]
    public void R_sobre_v2_un_mensaje_v1_se_lee_con_el_sobre_nuevo()
    {
        // Lo que hoy está en las colas: publicado antes del sobre v2, sin Version ni Traceparent.
        var v1 = new SobreV1<ProductoDePrueba>("m-1", nameof(ProductoDePrueba), new ProductoDePrueba(7, "Acuarela"),
            new MetadataV1("c-1", new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
        byte[] bytes = _serializador.SerializeObjectToByteArray(v1);

        var leido = (IntegrationMessage<ProductoDePrueba>)_serializador.DeserializeObject(bytes, typeof(IntegrationMessage<ProductoDePrueba>))!;

        Assert.Equal("m-1", leido.MessageIdentifier);
        Assert.Equal("Acuarela", leido.Content.Nombre);
        Assert.Null(leido.Version);                 // sin valor = versión 1
        Assert.Null(leido.Metadata.Traceparent);
    }

    [Fact]
    public void R_sobre_v2_un_consumer_viejo_lee_el_sobre_nuevo()
    {
        var nuevo = new IntegrationMessage<ProductoDePrueba>("m-2", nameof(ProductoDePrueba), new ProductoDePrueba(8, "Bronce"),
            new Metadata("c-2", DateTime.UtcNow, "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01")) { Version = 1 };
        byte[] bytes = _serializador.SerializeObjectToByteArray(nuevo);
        string json = Encoding.UTF8.GetString(bytes);

        var leido = (SobreV1<ProductoDePrueba>)_serializador.DeserializeObject(bytes, typeof(SobreV1<ProductoDePrueba>))!;

        Assert.Contains("\"Version\":1", json);
        Assert.Contains("\"Traceparent\":\"00-", json);
        Assert.Equal("m-2", leido.MessageIdentifier);   // los campos nuevos se ignoran sin error
        Assert.Equal("Bronce", leido.Content.Nombre);
        Assert.Equal("c-2", leido.Metadata.CorrelationId);
    }
}
