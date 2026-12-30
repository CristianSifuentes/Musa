using Musa.API.Public;
using Xunit;

namespace Musa.Tests.API.Public;

/// <summary>R-puerta-exterior (D34): la decisión, pura. El recorrido completo está en tools/verificacion/puerta.sh.</summary>
public class TestPuertaExterior
{
    [Theory]
    [InlineData("localhost", false, false)]
    [InlineData("LOCALHOST", false, false)]
    [InlineData("127.0.0.1", false, false)]
    [InlineData("::1", false, false)]
    [InlineData("[::1]", false, false)]
    [InlineData("musa.ejemplo.ts.net", false, true)]
    [InlineData("localhost.ejemplo.com", false, true)]
    [InlineData("192.168.1.20", false, true)]
    [InlineData("", false, true)]
    [InlineData(null, false, true)]
    [InlineData("localhost", true, true)]   // un intermediario la reenvió: diga lo que diga el nombre, viene de fuera
    public void R_puerta_exterior_todo_lo_que_no_es_localhost_viene_de_fuera(string? host, bool reenviada, bool exterior) =>
        Assert.Equal(exterior, PuertaExterior.EsExterior(host, reenviada));

    [Theory]
    [InlineData("/api/catalog/products", true)]
    [InlineData("/api/catalog/products/40/stock", true)]
    [InlineData("/API/Catalog/Categories", true)]
    [InlineData("/api/customers/customers", true)]
    [InlineData("/api/organization/countries", true)]
    [InlineData("/api/sales/orders/201/pay", true)]
    [InlineData("/health", true)]
    [InlineData("/health/otra", false)]
    [InlineData("/health-ui", false)]
    [InlineData("/healthchecks-api", false)]
    [InlineData("/swagger/index.html", false)]
    [InlineData("/Swagger/index.html", false)]
    [InlineData("/order-ms/swagger/index.html", false)]
    [InlineData("/product-ms/health", false)]
    [InlineData("/subscribe", false)]
    [InlineData("/api/catalog/reservations", false)]
    [InlineData("/api/catalog/productsx", false)]
    [InlineData("/api/sales/copies", false)]
    [InlineData("/api/nueva", false)]
    [InlineData("//api/sales/orders", false)]
    [InlineData("/", false)]
    public void R_puerta_exterior_solo_abre_lo_permitido(string ruta, bool abierta) =>
        Assert.Equal(abierta, PuertaExterior.ApiAbierta(ruta));
}
