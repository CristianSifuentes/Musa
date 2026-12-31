using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Musa.Tests.Services.Sales;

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

    private static async Task<int> Crear(HttpClient http, string ruta, object cuerpo, string id)
    {
        var r = await http.PostAsJsonAsync(ruta, cuerpo);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty(id).GetInt32();
    }

    private static object Producto(int categoria, string nombre = "E2E-Producto") =>
        new { productCode = $"E2E-{Guid.NewGuid():N}"[..20], name = nombre, categoryId = categoria, price = 10m, stock = 3 };

    private static HttpResponseMessage Pedir(int producto) => Sales.Send(new HttpRequestMessage(HttpMethod.Post, "/api/sales/orders")
    {
        Content = JsonContent.Create(new { customerId = 1, delivery = new { street = "Av. Arte 1", city = "Lima", country = "Perú" },
            lines = new[] { new { productId = producto, quantity = 1 } } }),
        Headers = { { "Idempotency-Key", $"e2e-{Guid.NewGuid():N}" } }
    });

    [Fact]
    public async Task R_maestro_retirado_una_categoria_se_edita_se_retira_y_se_reactiva()
    {
        const string ruta = "/api/catalog/categories";
        int categoria = await Crear(Catalog, ruta, new { name = "E2E-Categoría" }, "categoryId");
        Assert.Equal(HttpStatusCode.OK, (await Catalog.PutAsJsonAsync($"{ruta}/{categoria}", new { name = "E2E-Editada", description = "x" })).StatusCode);
        int producto = await Crear(Catalog, "/api/catalog/products", Producto(categoria), "productId");

        for (int i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.OK, (await Catalog.PostAsync($"{ruta}/{categoria}/retire", null)).StatusCode);
        var rechazado = await Catalog.PostAsJsonAsync("/api/catalog/products", Producto(categoria));
        Assert.Equal(HttpStatusCode.BadRequest, rechazado.StatusCode);
        Assert.True((await rechazado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("CategoryId", out _));
        Assert.Equal(HttpStatusCode.OK, (await Catalog.PutAsJsonAsync($"/api/catalog/products/{producto}", Producto(categoria, "E2E-Otro nombre"))).StatusCode);

        JsonElement lista = await Catalog.GetFromJsonAsync<JsonElement>(ruta);
        JsonElement esta = lista.EnumerateArray().Single(c => c.GetProperty("categoryId").GetInt32() == categoria);
        Assert.Equal(("E2E-Editada", false), (esta.GetProperty("name").GetString(), esta.GetProperty("isActive").GetBoolean()));
        Assert.Equal(HttpStatusCode.OK, (await Catalog.PostAsync($"{ruta}/{categoria}/reactivate", null)).StatusCode);
        await Catalog.PostAsync($"/api/catalog/products/{producto}/retire", null);   // no deja nada de prueba a la venta
        await Catalog.PostAsync($"{ruta}/{categoria}/retire", null);
        Assert.Equal(HttpStatusCode.NotFound, (await Catalog.PostAsync($"{ruta}/999999/retire", null)).StatusCode);
    }

    [Fact]
    public async Task R_reactivado_se_vende_y_el_pedido_aparece_en_la_lista_con_su_motivo_al_cancelarlo()
    {
        int producto = await Crear(Catalog, "/api/catalog/products", Producto(1), "productId");
        await Catalog.PostAsync($"/api/catalog/products/{producto}/retire", null);
        Assert.NotNull(await Esperar($"/api/sales/copies/products/{producto}", d => !d.GetProperty("isActive").GetBoolean()));
        Assert.Equal(HttpStatusCode.BadRequest, Pedir(producto).StatusCode);
        async Task<bool> EnLista(string consulta) => (await Catalog.GetFromJsonAsync<JsonElement>($"/api/catalog/products{consulta}"))
            .EnumerateArray().Any(p => p.GetProperty("productId").GetInt32() == producto);
        Assert.False(await EnLista(""));
        Assert.True(await EnLista("?includeInactive=true"));

        Assert.Equal(HttpStatusCode.OK, (await Catalog.PostAsync($"/api/catalog/products/{producto}/reactivate", null)).StatusCode);
        Assert.NotNull(await Esperar($"/api/sales/copies/products/{producto}", d => d.GetProperty("isActive").GetBoolean()));
        HttpResponseMessage creado = Pedir(producto);
        Assert.Equal(HttpStatusCode.Created, creado.StatusCode);
        int pedido = (await creado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetInt32();

        await Sales.PostAsJsonAsync($"/api/sales/orders/{pedido}/cancel", new { reason = "E2E-Motivo" });
        JsonElement detalle = await Sales.GetFromJsonAsync<JsonElement>($"/api/sales/orders/{pedido}");
        Assert.Equal("E2E-Motivo", detalle.GetProperty("reason").GetString());
        string hoy = DateTime.UtcNow.ToString("yyyy-MM-dd"), ayer = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        Assert.NotNull(await Esperar($"/api/sales/orders?status=Cancelled&customerId=1&from={ayer}&to={hoy}&pageSize=100", d => d.GetProperty("items")
            .EnumerateArray().Any(o => o.GetProperty("orderId").GetInt32() == pedido)));   // la proyección va por eventos
        // El producto es nuevo y solo lo lleva este pedido. Con otro que no existe, sigue saliendo una vez; solo con el que no existe, ninguno.
        async Task<int> Con(string productos) => (await Sales.GetFromJsonAsync<JsonElement>($"/api/sales/orders?{productos}")).GetProperty("total").GetInt32();
        Assert.Equal((1, 1, 0), (await Con($"productId={producto}"), await Con($"productId={producto}&productId=999999"), await Con("productId=999999")));
        await Catalog.PostAsync($"/api/catalog/products/{producto}/retire", null);
    }

    [Fact]
    public async Task R_lista_paginada_las_paginas_de_pedidos_van_de_nuevo_a_viejo_sin_repetir()
    {
        var filas = new List<(DateTime Fecha, int Id)>();
        for (int page = 1; page <= 3; page++)
        {
            JsonElement p = await Sales.GetFromJsonAsync<JsonElement>($"/api/sales/orders?page={page}&pageSize=100&to=2026-12-29");
            filas.AddRange(p.GetProperty("items").EnumerateArray().Select(o => (o.GetProperty("orderDate").GetDateTime(), o.GetProperty("orderId").GetInt32())));
            Assert.True(filas.Count <= p.GetProperty("total").GetInt32());
        }
        Assert.Equal(filas.Distinct().OrderByDescending(f => f.Fecha).ThenByDescending(f => f.Id), filas);
        Assert.Equal(HttpStatusCode.BadRequest, (await Sales.GetAsync("/api/sales/orders?status=Pagado")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Sales.GetAsync("/api/sales/orders?pageSize=101")).StatusCode);
    }
}
