using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Musa.Tests.Services.Catalog;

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

    private static Task<HttpResponseMessage> Ajustar(int id, int delta) =>
        Http.PutAsJsonAsync($"/api/catalog/products/{id}/stock", new { delta, reason = "Prueba" });

    [Fact]
    public async Task R_ajuste_atomico_cien_ajustes_a_la_vez_suman_cien()
    {
        int id = await Producto(stock: 0);
        HttpResponseMessage[] r = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Ajustar(id, 1)));
        Assert.All(r, x => Assert.Equal(HttpStatusCode.OK, x.StatusCode));
        Assert.Equal(100, await Stock(id));
    }

    [Fact]
    public async Task R_ajuste_atomico_ajustar_mientras_se_reserva_no_pierde_ni_inventa_unidades()
    {
        int id = await Producto(stock: 50), primero = OrderIdNuevo();
        var reservas = Enumerable.Range(0, 50).Select(i => Reservar(primero + i, (id, 1))).ToList();
        var ajustes = Enumerable.Range(0, 50).Select(_ => Ajustar(id, 1)).ToList();
        await Task.WhenAll(ajustes);
        int reservadas = (await Task.WhenAll(reservas)).Count(x => x.StatusCode == HttpStatusCode.Created);
        Assert.All(ajustes, x => Assert.Equal(HttpStatusCode.OK, x.Result.StatusCode));
        Assert.Equal(50 + 50 - reservadas, await Stock(id));
        await Task.WhenAll(Enumerable.Range(0, 50).Select(i => Http.DeleteAsync($"/api/catalog/reservations/{primero + i}")));
    }

    [Fact]
    public async Task R_ajuste_atomico_restar_a_la_vez_nunca_deja_el_stock_negativo()
    {
        int id = await Producto(stock: 10);
        HttpResponseMessage[] r = await Task.WhenAll(Enumerable.Range(0, 30).Select(_ => Ajustar(id, -1)));
        Assert.Equal(10, r.Count(x => x.StatusCode == HttpStatusCode.OK));
        Assert.Equal(20, r.Count(x => x.StatusCode == HttpStatusCode.BadRequest));
        Assert.Equal(0, await Stock(id));
    }

    [Fact]
    public async Task R_motivo_del_ajuste_se_guarda_con_el_antes_y_el_despues_y_un_rechazo_no_deja_nada()
    {
        int id = await Producto(stock: 5);
        string ruta = $"/api/catalog/products/{id}/stock-adjustments";
        Assert.Equal(HttpStatusCode.OK, (await Http.PutAsJsonAsync($"/api/catalog/products/{id}/stock", new { delta = -2, reason = " Rotura en el traslado " })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Http.PutAsJsonAsync($"/api/catalog/products/{id}/stock", new { delta = 4, reason = "Inventario" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Http.PutAsJsonAsync($"/api/catalog/products/{id}/stock", new { delta = -99, reason = "No cabe" })).StatusCode);

        HttpResponseMessage r = await Http.GetAsync(ruta);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var filas = (await r.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Select(f => (f.GetProperty("delta").GetInt32(),
            f.GetProperty("oldStock").GetInt32(), f.GetProperty("newStock").GetInt32(), f.GetProperty("reason").GetString())).ToList();
        Assert.Equal([(4, 3, 7, "Inventario"), (-2, 5, 3, "Rotura en el traslado")], filas);   // el más reciente primero
        Assert.Equal(HttpStatusCode.NotFound, (await Http.GetAsync("/api/catalog/products/999999/stock-adjustments")).StatusCode);
    }
}
