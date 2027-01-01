using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Musa.API.Public.Tienda;
using Musa.Shared.Discovery;
using Xunit;

namespace Musa.Tests.API.Public;

/// <summary>R-compra-de-invitado y R-seguimiento-propio, con los servicios de Musa simulados. En vivo, tools/tienda/compras.py.</summary>
public class TestCompra
{
    private const string Clave = "clave-de-prueba";
    private static readonly Coleccion Tienda = new(["PINT-101", "ILUS-101"], ["MX"]);
    private static readonly Seguimiento Firmas = new(new string('k', 32));
    private static readonly Compra Buena = new("Ana", "Ruiz", "ana@ejemplo.com", "Av. Arte 1", "Puebla", 5, [new("PINT-101", 1)], 1450);

    // ───── reglas puras
    public static TheoryData<string, Compra> Malas => new()
    {
        { "Email", Buena with { Email = "ana@ejemplo" } }, { "Email", Buena with { Email = "ana ruiz@ejemplo.com" } }, { "FirstName", Buena with { FirstName = " " } },
        { "Street", Buena with { Street = new string('x', 201) } }, { "City", Buena with { City = null } }, { "CountryId", Buena with { CountryId = 0 } },
        { "Lines", Buena with { Lines = null } }, { "Lines", Buena with { Lines = [] } }, { "Lines", Buena with { Lines = [new("PINT-001", 1)] } },
        { "Lines", Buena with { Lines = [new("PINT-101", 0)] } }, { "Lines", Buena with { Lines = [new("PINT-101", 11)] } },
        { "Lines", Buena with { Lines = [new("PINT-101", 1), new("pint-101", 1)] } },
    };

    [Theory, MemberData(nameof(Malas))]
    public void R_compra_de_invitado_un_dato_malo_se_dice_en_su_campo(string campo, Compra compra) =>
        Assert.Equal([campo], ReglasDeCompra.Validar(Clave, compra, Tienda).Keys);

    [Fact]
    public void R_compra_de_invitado_la_clave_va_unida_a_lo_que_se_compra()
    {
        Assert.Empty(ReglasDeCompra.Validar(Clave, Buena, Tienda));
        Assert.Contains("Idempotency-Key", ReglasDeCompra.Validar(null, Buena, Tienda).Keys);
        string clave = ReglasDeCompra.Clave(Clave, Buena);
        Assert.Equal(clave, ReglasDeCompra.Clave(Clave, Buena with { Lines = [new("PINT-101", 1)] }));   // lo mismo, otra vez
        Assert.NotEqual(clave, ReglasDeCompra.Clave(Clave, Buena with { ExpectedTotal = 1 }));
        Assert.NotEqual(clave, ReglasDeCompra.Clave("otra-clave-distinta", Buena));
        Assert.True(clave.Length <= 100);   // el tope de Sales
    }

    [Fact]
    public void R_seguimiento_propio_la_firma_es_de_ese_pedido_y_de_esa_clave()
    {
        string firma = Firmas.Firmar(16931);
        Assert.True(Firmas.EsSuya(16931, firma));
        foreach (string? otra in new[] { null, "", "x", firma[..31], firma.ToUpperInvariant(), Firmas.Firmar(16932) }) Assert.False(Firmas.EsSuya(16931, otra));
        Assert.False(Firmas.EsSuya(16932, firma));
        Assert.False(new Seguimiento(new string('z', 32)).EsSuya(16931, firma));
        var sinClave = new Seguimiento("corta");
        Assert.False(sinClave.EsSuya(16931, firma));
        Assert.Throws<InvalidOperationException>(() => sinClave.Firmar(16931));
    }

    // ───── la compra, con Musa simulada
    [Fact]
    public async Task R_compra_de_invitado_si_ventas_aun_no_conoce_al_cliente_insiste_con_la_misma_clave()
    {
        var musa = new MusaSimulada { ("POST /api/sales/orders", 404, """{"code":"unknown_reference"}"""), ("POST /api/sales/orders", 404, """{"code":"unknown_reference"}"""), ("POST /api/sales/orders", 201, Pedido()) };
        var (estado, cuerpo) = await Comprar(musa, Buena);
        Assert.Equal(200, estado);
        Assert.Equal(Firmas.Firmar(16931), cuerpo.GetProperty("signature").GetString());
        Assert.Equal(3, musa.Claves.Count);
        Assert.Single(musa.Claves.Distinct());
    }

    [Fact]
    public async Task R_compra_de_invitado_un_correo_conocido_se_usa_sin_cambiarlo_y_solo_si_es_exacto()
    {
        var musa = new MusaSimulada { ("POST /api/sales/orders", 201, Pedido()) };
        musa.Clientes = """{"items":[{"customerId":8,"email":"mariana@ejemplo.com","isActive":true},{"customerId":9,"email":"ANA@ejemplo.com","isActive":true}]}""";
        Assert.Equal(200, (await Comprar(musa, Buena)).Estado);
        Assert.Contains("\"customerId\":9", musa.UltimoPedido);
        Assert.DoesNotContain(musa.Peticiones, p => p.StartsWith("POST /api/customers"));
    }

    [Fact]
    public async Task R_compra_de_invitado_un_cliente_retirado_no_compra_y_no_se_dice_por_que()
    {
        var musa = new MusaSimulada { Clientes = """{"items":[{"customerId":9,"email":"ana@ejemplo.com","isActive":false}]}""" };
        var (estado, cuerpo) = await Comprar(musa, Buena);
        Assert.Equal(400, estado);
        Assert.True(cuerpo.GetProperty("errors").TryGetProperty("Email", out _));
        Assert.Empty(musa.Claves);
    }

    [Fact]
    public async Task R_compra_de_invitado_si_el_precio_cambio_se_cancela_y_se_dice_el_nuevo()
    {
        var musa = new MusaSimulada { ("POST /api/sales/orders", 201, Pedido(total: 1600)), ("POST /api/sales/orders/16931/cancel", 200, "{}") };
        var (estado, cuerpo) = await Comprar(musa, Buena);
        Assert.Equal((409, "price_changed", 1600m), (estado, cuerpo.GetProperty("code").GetString(), cuerpo.GetProperty("total").GetDecimal()));
        Assert.Contains("POST /api/sales/orders/16931/cancel", musa.Peticiones);
        Assert.False(cuerpo.TryGetProperty("signature", out _));
    }

    [Fact]
    public async Task R_compra_de_invitado_si_se_agota_dice_que_pieza()
    {
        var musa = new MusaSimulada { ("POST /api/sales/orders", 409, """{"code":"out_of_stock"}""") };
        musa.Stock = 0;
        var (estado, cuerpo) = await Comprar(musa, Buena);
        Assert.Equal((409, "sold_out", "PINT-101"), (estado, cuerpo.GetProperty("code").GetString(), cuerpo.GetProperty("codes")[0].GetString()));
    }

    [Fact]
    public async Task R_compra_de_invitado_un_pedido_ya_cancelado_no_se_da_por_bueno()
    {
        var musa = new MusaSimulada { ("POST /api/sales/orders", 200, Pedido(estado: "Cancelled")) };
        Assert.Equal(409, (await Comprar(musa, Buena)).Estado);
    }

    [Fact]
    public async Task R_compra_de_invitado_sin_clave_de_seguimiento_la_tienda_no_vende()
    {
        var musa = new MusaSimulada();
        await Assert.ThrowsAsync<ServicioCaido>(() => Comprar(musa, Buena, new Seguimiento(null)));
        Assert.Empty(musa.Peticiones);
    }

    [Fact]
    public async Task R_seguimiento_propio_sin_la_firma_no_se_pregunta_a_ventas_y_con_ella_no_salen_el_correo_ni_la_calle()
    {
        var musa = new MusaSimulada { Pedido = Pedido() };
        var (ajeno, cuerpoAjeno) = await Responder(Compras(musa).Seguir(16931, Firmas.Firmar(16930), default));
        Assert.Equal(404, ajeno);
        Assert.Empty(musa.Peticiones);
        musa.Pedido = null;
        var (inexistente, cuerpoInexistente) = await Responder(Compras(musa).Seguir(16931, Firmas.Firmar(16931), default));
        Assert.Equal((ajeno, cuerpoAjeno.GetProperty("title").GetString()), (inexistente, cuerpoInexistente.GetProperty("title").GetString()));

        musa.Pedido = Pedido();
        var (estado, cuerpo) = await Responder(Compras(musa).Seguir(16931, Firmas.Firmar(16931), default));
        Assert.Equal((200, "Lluvia", "Puebla"), (estado, cuerpo.GetProperty("lines")[0].GetProperty("name").GetString(), cuerpo.GetProperty("city").GetString()));
        Assert.DoesNotContain("Av. Arte", cuerpo.GetRawText());
        Assert.DoesNotContain("customerId", cuerpo.GetRawText());
    }

    [Fact]
    public async Task R_vender_decide_write_comprar_nunca_pregunta_a_la_vista()
    {
        var musa = new MusaSimulada { ("POST /api/sales/orders", 201, Pedido()) };
        Assert.Equal(200, (await Comprar(musa, Buena)).Estado);
        Assert.Contains(DiscoveryServices.Microservices.Catalog, musa.Servicios);
        Assert.DoesNotContain(DiscoveryServices.Microservices.CatalogRead, musa.Servicios);   // D58: puede ir atrasada
    }

    private static string Pedido(decimal total = 1450, string estado = "Created") => JsonSerializer.Serialize(new
    {
        orderId = 16931, customerId = 9, orderDate = "2026-12-31T00:00:00Z", status = estado, total, notes = (string?)null,
        delivery = new { street = "Av. Arte 1", city = "Puebla", country = "México" }, lines = new[] { new { productId = 320, quantity = 1, unitPrice = total } }
    });

    private static Compras Compras(MusaSimulada musa, Seguimiento? firmas = null) =>
        new(Tienda, new ServiciosDeMusa(musa, musa), firmas ?? Firmas, 1, NullLogger<Compras>.Instance);
    private static Task<(int Estado, JsonElement Cuerpo)> Comprar(MusaSimulada musa, Compra compra, Seguimiento? firmas = null) =>
        Responder(Compras(musa, firmas).Comprar(Clave, compra, default));

    private static async Task<(int, JsonElement)> Responder(Task<IResult> resultado)
    {
        IResult r = await resultado;
        return (((IStatusCodeHttpResult)r).StatusCode!.Value, JsonSerializer.SerializeToElement(((IValueHttpResult)r).Value, JsonSerializerOptions.Web));
    }

    /// <summary>Musa por HTTP: responde lo de siempre a las lecturas y, a cada envío, lo siguiente que se le haya dado.</summary>
    private class MusaSimulada : HttpMessageHandler, IHttpClientFactory, IServiceDiscovery, System.Collections.IEnumerable
    {
        private readonly List<(string Ruta, int Estado, string Cuerpo)> _respuestas = [];
        public readonly List<string> Peticiones = [], Claves = [], Servicios = [];
        public string Clientes = """{"items":[]}""", UltimoPedido = "";
        public string? Pedido;
        public int Stock = 1;

        public void Add((string, int, string) respuesta) => _respuestas.Add(respuesta);
        public System.Collections.IEnumerator GetEnumerator() => _respuestas.GetEnumerator();
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);
        public Task<string> GetFullAddress(string serviceKey, CancellationToken cancellationToken = default) { Servicios.Add(serviceKey); return Task.FromResult("https://musa"); }
        public Task<DiscoveryData> GetDiscoveryData(string serviceKey, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage p, CancellationToken ct)
        {
            string ruta = $"{p.Method} {p.RequestUri!.AbsolutePath}";
            Peticiones.Add(ruta);
            if (ruta == "POST /api/sales/orders") { Claves.Add(p.Headers.GetValues("Idempotency-Key").Single()); UltimoPedido = await p.Content!.ReadAsStringAsync(ct); }
            (int estado, string cuerpo) = ruta switch
            {
                "GET /api/organization/countries" => (200, """[{"countryId":5,"countryCode":"MX","name":"México","isActive":true}]"""),
                "GET /api/catalog/products" => (200, $$"""[{"productId":320,"productCode":"PINT-101","name":"Lluvia","categoryId":1,"price":1450,"stock":{{Stock}},"isActive":true}]"""),
                "GET /api/customers/customers" => (200, Clientes),
                "POST /api/customers/customers" => (201, """{"customerId":7,"email":"ana@ejemplo.com","isActive":true}"""),
                "GET /api/sales/orders/16931" => Pedido is null ? (404, "{}") : (200, Pedido),
                _ => Siguiente(ruta)
            };
            return new HttpResponseMessage((HttpStatusCode)estado) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };
        }

        private (int, string) Siguiente(string ruta)
        {
            int i = _respuestas.FindIndex(r => r.Ruta == ruta);
            Assert.True(i >= 0, $"No se esperaba {ruta}");
            var (_, estado, cuerpo) = _respuestas[i];
            _respuestas.RemoveAt(i);
            return (estado, cuerpo);
        }
    }
}
