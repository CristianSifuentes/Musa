using System.Runtime.CompilerServices;
using System.Text.Json;
using Musa.API.Public;
using Musa.API.Public.Tienda;
using Xunit;

namespace Musa.Tests.API.Public;

/// <summary>La puerta de la tienda y su colección, en puro. Con el gateway levantado, tools/verificacion/puerta.sh.</summary>
public class TestTienda
{
    private const string Operador = "codigo-largo-operador", Comprador = "codigo-largo-comprador";

    [Fact]
    public void R_puerta_de_la_tienda_cada_codigo_abre_lo_suyo()
    {
        var accesos = new Accesos(Operador, Comprador);
        Assert.Equal(Acceso.Operador, accesos.DeCodigo(Operador));
        Assert.Equal(Acceso.Comprador, accesos.DeCodigo(Comprador));
        Assert.Equal(Acceso.Ninguno, accesos.DeCodigo("otro-codigo-cualquiera"));
        Assert.Equal(Acceso.Operador, accesos.DePase(accesos.Pase(Acceso.Operador)));
        Assert.Equal(Acceso.Comprador, accesos.DePase(accesos.Pase(Acceso.Comprador)));
        Assert.Equal(Acceso.Ninguno, accesos.DePase(null));
        Assert.Null(accesos.Pase(Acceso.Ninguno));
    }

    [Theory]
    [InlineData(Operador, null)]
    [InlineData(Operador, "corto")]
    [InlineData(null, Comprador)]
    [InlineData(Operador, Operador)]
    [InlineData(Operador, "  codigo-largo-operador ")]   // iguales salvo por espacios al copiar
    public void R_puerta_de_la_tienda_si_falta_un_codigo_o_son_iguales_esta_cerrada(string? operador, string? comprador)
    {
        var accesos = new Accesos(operador, comprador);
        Assert.False(accesos.TiendaAbierta);
        Assert.NotEqual(Acceso.Comprador, accesos.DeCodigo(comprador));
        Assert.NotEqual(Acceso.Comprador, accesos.DePase(accesos.Pase(Acceso.Comprador)));
    }

    [Theory]
    [InlineData("/api/shop/products", true)]
    [InlineData("/API/Shop/orders", true)]
    [InlineData("/api/shopx", false)]
    [InlineData("/api/catalog/products", false)]
    [InlineData("/api/customers/customers", false)]
    [InlineData("/api/organization/countries", false)]
    [InlineData("/api/sales/orders/201", false)]
    [InlineData("/health", false)]
    [InlineData("/", false)]
    public void R_puerta_de_la_tienda_un_comprador_solo_llega_a_api_shop(string ruta, bool llega)
    {
        Assert.Equal(llega, PuertaExterior.Permitida(Acceso.Comprador, ruta));
        Assert.False(PuertaExterior.Permitida(Acceso.Ninguno, ruta));
    }

    [Fact]
    public void R_coleccion_solo_ensena_las_piezas_de_la_lista_y_en_su_orden()
    {
        var coleccion = new Coleccion(["ESC-101", "PINT-101", "CER-101"], []);
        var piezas = coleccion.Elegir(
        [
            new(1, "PINT-001", "Original de SQLDeep", 1, 2299.99m, 399, true),
            new(900, "PINT-101", "Lluvia", 1, 1450, 1, true),
            new(901, "ESC-101", "Ave", 2, 890, 0, true),        // agotada: se enseña, sin unidades
            new(902, "CER-101", "Barro", 5, 260, 1, false),     // retirada en Musa Web
        ], [new(1, "Pintura"), new(2, "Escultura")]);
        Assert.Equal([new Pieza("ESC-101", "Ave", "Escultura", 890, 0), new Pieza("PINT-101", "Lluvia", "Pintura", 1450, 1)], piezas);
        Assert.False(coleccion.Contiene("PINT-001"));
        Assert.Empty(new Coleccion([], []).Elegir([new(1, "PINT-001", "x", 1, 1, 1, true)], []));   // sin lista no se vende nada
    }

    [Fact]
    public void R_coleccion_solo_se_envia_a_los_paises_de_la_lista_que_siguen_activos()
    {
        var coleccion = new Coleccion([], ["MX", "PE", "BR"]);
        var envios = coleccion.Envios([new(3, "PE", "Perú", true), new(5, "MX", "México", true), new(6, "BR", "Brasil", false), new(1001, "QZ", "Prueba", true)]);
        Assert.Equal([new PaisDeEnvio(5, "México"), new PaisDeEnvio(3, "Perú")], envios);
    }

    [Fact]
    public void R_coleccion_la_lista_del_gateway_es_la_de_las_piezas_creadas()
    {
        string raiz = Raiz();
        static JsonElement Json(string archivo) => JsonDocument.Parse(File.ReadAllText(archivo)).RootElement;
        var permitidas = Json(Path.Combine(raiz, "src/Api/Public/Musa.API.Public/appsettings.json")).GetProperty("Shop").GetProperty("Collection")
            .EnumerateArray().Select(c => c.GetString());
        var creadas = Json(Path.Combine(raiz, "tools/tienda/coleccion.json")).GetProperty("products").EnumerateArray().Select(p => p.GetProperty("code").GetString());
        Assert.Equal(creadas, permitidas);
    }

    [Theory]
    [InlineData("main-G7DQRPKO.js", true)]
    [InlineData("styles-DCFXSQYO.css", true)]
    [InlineData("PINT-101.webp", false)]   // una foto que se cambia tiene que verse
    [InlineData("theme-init.js", false)]
    [InlineData("index.html", false)]
    public void Solo_se_guarda_un_ano_lo_que_lleva_huella(string archivo, bool guarda) => Assert.Equal(guarda, MusaWeb.TieneHuella(archivo));

    private static string Raiz([CallerFilePath] string aqui = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(aqui)!, "../../../.."));
}
