using Musa.API.Public;
using Xunit;

namespace Musa.Tests.API.Public;

/// <summary>R-codigo-de-acceso (D35), en puro. El recorrido con el gateway levantado está en tools/verificacion/puerta.sh.</summary>
public class TestCodigoDeAcceso
{
    private const string Bueno = "codigo-largo-de-prueba";

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("                    ")]
    [InlineData("corto")]
    public void R_codigo_de_acceso_sin_un_codigo_bueno_la_puerta_esta_cerrada(string? codigo)
    {
        var acceso = new CodigoDeAcceso(codigo);
        Assert.False(acceso.Configurado);
        Assert.False(acceso.EsCorrecto(codigo));   // ni acertándolo
        Assert.False(acceso.PaseValido(acceso.Pase));
    }

    [Theory]
    [InlineData(Bueno, true)]
    [InlineData("  codigo-largo-de-prueba ", true)]   // al copiarlo se cuelan espacios
    [InlineData("codigo-largo-de-pruebA", false)]
    [InlineData("codigo-largo-de-prueb", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void R_codigo_de_acceso_solo_vale_el_exacto(string? intento, bool vale) =>
        Assert.Equal(vale, new CodigoDeAcceso(Bueno).EsCorrecto(intento));

    [Fact]
    public void R_codigo_de_acceso_el_pase_no_revela_el_codigo_y_deja_de_valer_si_cambia()
    {
        var acceso = new CodigoDeAcceso(Bueno);
        Assert.True(acceso.PaseValido(acceso.Pase));
        Assert.DoesNotContain(Bueno, acceso.Pase);
        Assert.False(acceso.PaseValido(Bueno));
        Assert.False(acceso.PaseValido(null));
        Assert.False(new CodigoDeAcceso("otro-codigo-igual-de-largo").PaseValido(acceso.Pase));
    }
}
