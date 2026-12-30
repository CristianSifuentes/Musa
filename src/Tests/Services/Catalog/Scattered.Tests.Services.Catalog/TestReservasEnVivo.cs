using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Scattered.Tests.Services.Catalog;

/// <summary>
/// Reservas contra Catalog levantado (levantar.sh) y su SQL Server real: la atomicidad y la última unidad las garantiza la
/// base, así que solo se prueban de verdad aquí. Integración: CI no las corre; verificar.sh y quien cambie las reservas sí.
/// </summary>
[Trait("Category", "Integration")]
public class TestReservasEnVivo
{
    private static readonly HttpClient Http = new(new HttpClientHandler
        { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator })
        { BaseAddress = new Uri("https://localhost:60330") };

    private static int OrderIdNuevo() => (int)(DateTime.UtcNow.Ticks % 1_000_000_000) + Random.Shared.Next(1000);

    private static async Task<int> Producto(int stock)
    {
        var r = await Http.PostAsJsonAsync("/api/catalog/products", new
            { productCode = $"T-{Guid.NewGuid():N}"[..20], name = "Prueba de reserva", categoryId = 1, price = 10m, stock });
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("productId").GetInt32();
    }

    private static async Task<int> Stock(int id) =>
        (await Http.GetFromJsonAsync<JsonElement>($"/api/catalog/products/{id}")).GetProperty("stock").GetInt32();

    private static Task<HttpResponseMessage> Reservar(int orderId, params (int p, int q)[] lineas) =>
        Http.PostAsJsonAsync("/api/catalog/reservations",
            new { orderId, lines = lineas.Select(l => new { productId = l.p, quantity = l.q }) });

    [Fact]
    public async Task A_ultima_unidad_dos_compradores_uno_gana_y_el_otro_recibe_409()
    {
        int id = await Producto(stock: 1);
        HttpResponseMessage[] r = await Task.WhenAll(Reservar(OrderIdNuevo(), (id, 1)), Reservar(OrderIdNuevo() + 1, (id, 1)));
        Assert.Equal(new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }, r.Select(x => x.StatusCode).Order());
        Assert.Equal(0, await Stock(id));
    }

    [Fact]
    public async Task R_reserva_atomica_si_una_linea_no_alcanza_no_se_reserva_ninguna()
    {
        int sobra = await Producto(stock: 5), falta = await Producto(stock: 1);
        Assert.Equal(HttpStatusCode.Conflict, (await Reservar(OrderIdNuevo(), (sobra, 2), (falta, 2))).StatusCode);
        Assert.Equal(5, await Stock(sobra));   // la línea que sí alcanzaba tampoco se reservó
        Assert.Equal(1, await Stock(falta));
    }

    [Fact]
    public async Task R_reserva_atomica_idempotente_por_OrderId_y_liberar_devuelve_el_stock()
    {
        int id = await Producto(stock: 3), pedido = OrderIdNuevo();
        Assert.Equal(HttpStatusCode.Created, (await Reservar(pedido, (id, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Reservar(pedido, (id, 2))).StatusCode);   // repetida: no reserva dos veces
        Assert.Equal(1, await Stock(id));
        Assert.Equal(HttpStatusCode.NoContent, (await Http.DeleteAsync($"/api/catalog/reservations/{pedido}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Http.DeleteAsync($"/api/catalog/reservations/{pedido}")).StatusCode);
        Assert.Equal(3, await Stock(id));   // liberar dos veces devuelve el stock una sola vez
    }
}
