using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Musa.Services.Sales;
using Musa.Services.Sales.Domain;
using Musa.Shared.Discovery;
using Xunit;

namespace Musa.Tests.Services.Sales;

/// <summary>
/// R-reserva-liberada-al-rendirse (D27, nueva intención «1000 pedidos a la vez», sección 9). En la primera corrida del
/// escenario C1 tras reiniciar, Catalog tardó más de lo que Sales espera: 11 compras recibieron 503, pero Catalog sí había
/// reservado, y esas unidades quedaron retenidas 15 minutos (evidencia 20261230-101959). Con un Catalog simulado: si Sales
/// se rinde sin saber si reservó, pide liberar; si Catalog dijo que no (409), no hay nada que liberar.
/// </summary>
public class TestReservaAlRendirse
{
    private sealed class CatalogSimulado(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> reservar) : HttpMessageHandler
    {
        public readonly ConcurrentQueue<string> Llamadas = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Llamadas.Enqueue($"{request.Method} {request.RequestUri!.AbsolutePath}");
            return request.Method == HttpMethod.Delete ? new HttpResponseMessage(HttpStatusCode.NoContent) : await reservar(request, ct);
        }
    }

    private sealed class Fabrica(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class Descubrimiento : IServiceDiscovery
    {
        public Task<string> GetFullAddress(string serviceKey, CancellationToken ct = default) => Task.FromResult("http://catalog");
        public Task<DiscoveryData> GetDiscoveryData(string serviceKey, CancellationToken ct = default) => Task.FromResult(new DiscoveryData("catalog", 80));
    }

    private static async Task<(ClienteDeCatalogo.Resultado, string[])> Reservar(CatalogSimulado catalogo)
    {
        var cliente = new ClienteDeCatalogo(new Fabrica(catalogo), new Descubrimiento(), NullLogger<ClienteDeCatalogo>.Instance);
        var resultado = await cliente.Reservar(4242, [new LineaPedida(7, 1)], CancellationToken.None);
        return (resultado, catalogo.Llamadas.ToArray());
    }

    [Fact]
    public async Task R_reserva_liberada_al_rendirse_si_Catalog_no_responde_a_tiempo_se_pide_liberar()
    {
        var catalogo = new CatalogSimulado(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return null!; });

        var (resultado, llamadas) = await Reservar(catalogo);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resultado.Estado);
        Assert.Equal(3, llamadas.Count(l => l == "POST /api/catalog/reservations"));
        Assert.Equal("DELETE /api/catalog/reservations/4242", llamadas[^1]);
    }

    [Fact]
    public async Task R_reserva_liberada_al_rendirse_si_Catalog_responde_5xx_se_pide_liberar()
    {
        var catalogo = new CatalogSimulado((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        var (resultado, llamadas) = await Reservar(catalogo);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resultado.Estado);
        Assert.Equal("DELETE /api/catalog/reservations/4242", llamadas[^1]);
    }

    [Fact]
    public async Task R_reserva_liberada_al_rendirse_con_409_no_se_libera_nada()
    {
        var catalogo = new CatalogSimulado((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Conflict)
            { Content = JsonContent.Create(new { title = "Sin stock" }) }));

        var (resultado, llamadas) = await Reservar(catalogo);

        Assert.Equal(HttpStatusCode.Conflict, resultado.Estado);
        Assert.DoesNotContain(llamadas, l => l.StartsWith("DELETE"));
    }
}
