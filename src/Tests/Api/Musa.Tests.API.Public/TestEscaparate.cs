using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Musa.API.Public.Tienda;
using Musa.Shared.Discovery;
using Xunit;
using static Musa.Shared.Discovery.DiscoveryServices;

namespace Musa.Tests.API.Public;

/// <summary>R-lectura-con-respaldo (D58, D59): mirar lee de Read; si no puede, de Write, sin esperar en cada visita.</summary>
public class TestEscaparate
{
    [Fact]
    public async Task R_lectura_con_respaldo_con_read_sano_no_se_pregunta_a_write()
    {
        var musa = new MusaConDosCatalogos();
        Pieza pieza = Assert.Single(await Escaparate(musa).Piezas(default));
        Assert.Equal(new Pieza("PINT-101", "Lluvia", "Pinturas", 1450, 4), pieza);
        Assert.Equal([Microservices.CatalogRead], musa.Preguntados);
    }

    [Theory]
    [InlineData(503)]   // la vista está vacía o llenándose
    [InlineData(0)]     // el servicio está apagado
    public async Task R_lectura_con_respaldo_si_read_falla_responde_write(int estado)
    {
        var musa = new MusaConDosCatalogos { EstadoDeRead = estado };
        Assert.Equal(new Pieza("PINT-101", "Lluvia", "Pinturas", 1450, 1), Assert.Single(await Escaparate(musa).Piezas(default)));
    }

    [Fact]
    public async Task R_lectura_con_respaldo_tras_un_fallo_descansa_y_vuelve_a_intentar()
    {
        var reloj = new Reloj();
        var pausa = new PausaDeLectura(reloj);
        var musa = new MusaConDosCatalogos { EstadoDeRead = 503 };
        await Escaparate(musa, pausa).Piezas(default);
        await Escaparate(musa, pausa).Piezas(default);
        Assert.Single(musa.Preguntados, s => s == Microservices.CatalogRead);

        reloj.Ahora += PausaDeLectura.Duracion;
        musa.EstadoDeRead = 200;
        Assert.Equal(4, Assert.Single(await Escaparate(musa, pausa).Piezas(default)).Stock);
    }

    private static Escaparate Escaparate(MusaConDosCatalogos musa, PausaDeLectura? pausa = null) =>
        new(new Coleccion(["PINT-101"], ["MX"]), new ServiciosDeMusa(musa, musa), pausa ?? new PausaDeLectura(), NullLogger<Escaparate>.Instance);

    private class Reloj : TimeProvider
    {
        public DateTimeOffset Ahora = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Ahora;
    }

    /// <summary>Read dice 4 unidades y Write 1: así se sabe quién respondió.</summary>
    private class MusaConDosCatalogos : HttpMessageHandler, IHttpClientFactory, IServiceDiscovery
    {
        public int EstadoDeRead = 200;
        public readonly List<string> Preguntados = [];
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);
        public Task<string> GetFullAddress(string serviceKey, CancellationToken cancellationToken = default) { Preguntados.Add(serviceKey); return Task.FromResult($"https://{serviceKey}"); }
        public Task<DiscoveryData> GetDiscoveryData(string serviceKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage p, CancellationToken ct)
        {
            bool read = p.RequestUri!.Host.Equals(Microservices.CatalogRead, StringComparison.OrdinalIgnoreCase);
            if (read && EstadoDeRead == 0) throw new HttpRequestException("apagado");
            string cuerpo = p.RequestUri.AbsolutePath.EndsWith("/categories") ? """[{"categoryId":1,"name":"Pinturas"}]"""
                : $$"""[{"productId":320,"productCode":"PINT-101","name":"Lluvia","categoryId":1,{{(read ? "\"categoryName\":\"Pinturas\"," : "")}}"price":1450,"stock":{{(read ? 4 : 1)}},"isActive":true}]""";
            return Task.FromResult(new HttpResponseMessage(read ? (HttpStatusCode)EstadoDeRead : HttpStatusCode.OK) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") });
        }
    }
}
