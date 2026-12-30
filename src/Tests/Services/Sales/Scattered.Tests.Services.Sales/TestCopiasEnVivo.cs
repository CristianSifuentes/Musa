using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Scattered.Tests.Services.Sales;

/// <summary>Copias locales de Sales (D4, paso 6.1) contra el sistema levantado: un cambio en su dueño llega por eventos.</summary>
[Trait("Category", "Integration")]
public class TestCopiasEnVivo
{
    private static HttpClient Cliente(int puerto) => new(new HttpClientHandler
        { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator })
        { BaseAddress = new Uri($"https://localhost:{puerto}") };

    private static readonly HttpClient Catalog = Cliente(60330), Customers = Cliente(60340), Sales = Cliente(60350);

    private static async Task<JsonElement?> Esperar(string ruta, Func<JsonElement, bool> listo)
    {
        for (int i = 0; i < 15; i++, await Task.Delay(1000))
        {
            HttpResponseMessage r = await Sales.GetAsync(ruta);
            if (r.StatusCode == HttpStatusCode.OK && await r.Content.ReadFromJsonAsync<JsonElement>() is var d && listo(d)) return d;
        }
        return null;
    }

    [Fact]
    public async Task R_copias_locales_un_producto_y_su_retiro_llegan_a_la_copia_de_Sales()
    {
        var r = await Catalog.PostAsJsonAsync("/api/catalog/products", new
            { productCode = $"S-{Guid.NewGuid():N}"[..20], name = "Copia", categoryId = 1, price = 30m, stock = 1 });
        int id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("productId").GetInt32();
        Assert.NotNull(await Esperar($"/api/sales/copies/products/{id}", d => d.GetProperty("price").GetDecimal() == 30m));

        await Catalog.PostAsync($"/api/catalog/products/{id}/retire", null);
        Assert.NotNull(await Esperar($"/api/sales/copies/products/{id}", d => !d.GetProperty("isActive").GetBoolean()));
    }

    [Fact]
    public async Task R_copias_locales_un_cliente_nuevo_llega_a_la_copia_de_Sales()
    {
        var r = await Customers.PostAsJsonAsync("/api/customers/customers", new
            { firstName = "Copia", lastName = "Prueba", email = $"copia.{Guid.NewGuid():N}@musa.test", countryId = 1, city = "Lima", customerTypeId = 1 });
        int id = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("customerId").GetInt32();
        Assert.NotNull(await Esperar($"/api/sales/copies/customers/{id}", _ => true));
    }

    [Fact]
    public async Task A_idempotency_key_repetida_devuelve_el_mismo_pedido()
    {
        // Un producto propio: reservar cambia el stock, y el de los productos de SQLDeep es historia (datos.sh).
        var r = await Catalog.PostAsJsonAsync("/api/catalog/products", new
            { productCode = $"I-{Guid.NewGuid():N}"[..20], name = "Idempotencia", categoryId = 1, price = 10m, stock = 2 });
        int producto = (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("productId").GetInt32();
        Assert.NotNull(await Esperar($"/api/sales/copies/products/{producto}", _ => true));
        object pedido = new { customerId = 1, delivery = new { street = "Av. Arte 1", city = "Lima", country = "Perú" },
            lines = new[] { new { productId = producto, quantity = 1 } } };
        string clave = $"prueba-{Guid.NewGuid():N}";
        HttpResponseMessage Enviar() => Sales.Send(new HttpRequestMessage(HttpMethod.Post, "/api/sales/orders")
            { Content = JsonContent.Create(pedido), Headers = { { "Idempotency-Key", clave } } });

        HttpResponseMessage primero = Enviar(), segundo = Enviar();
        Assert.Equal(HttpStatusCode.Created, primero.StatusCode);
        Assert.Equal(HttpStatusCode.OK, segundo.StatusCode);
        int Id(HttpResponseMessage r) => r.Content.ReadFromJsonAsync<JsonElement>().Result.GetProperty("orderId").GetInt32();
        Assert.Equal(Id(primero), Id(segundo));
    }
}
