using Musa.Services.Catalog.Api.Read;
using Xunit;

namespace Musa.Tests.Services.Catalog;

/// <summary>R-vista-por-version (D57): los avisos pueden llegar en desorden, repetidos o a la vez; gana la versión mayor.</summary>
public class TestVista
{
    private static Ficha Con(long version, int stock) => new(7, "PINT-101", "Lluvia", 1, "Pinturas", 1450, stock, null, true, version);

    [Fact]
    public async Task R_vista_por_version_un_aviso_viejo_no_pisa_a_uno_nuevo()
    {
        var fichas = new EnMemoria();
        Assert.True(await Actualizar.Aplicar(fichas, Con(12, stock: 0)));   // la segunda venta llega primero
        Assert.False(await Actualizar.Aplicar(fichas, Con(11, stock: 1)));
        Assert.Equal(0, fichas.Hay!.Stock);
    }

    [Fact]
    public async Task R_vista_por_version_repetir_un_aviso_no_cambia_nada()
    {
        var fichas = new EnMemoria();
        await Actualizar.Aplicar(fichas, Con(12, stock: 3));
        Assert.False(await Actualizar.Aplicar(fichas, Con(12, stock: 3)));
        Assert.Equal(Con(12, stock: 3), fichas.Hay);
    }

    [Fact]
    public async Task R_vista_por_version_si_otro_la_agrega_en_medio_gana_la_mayor()
    {
        var fichas = new EnMemoria { AlAgregar = f => f.Hay = Con(11, stock: 1) };
        Assert.True(await Actualizar.Aplicar(fichas, Con(12, stock: 0)));
        Assert.Equal(12, fichas.Hay!.Version);
    }

    private class EnMemoria : IFichas
    {
        public Ficha? Hay;
        public Action<EnMemoria>? AlAgregar;

        public Task<bool> CambiarSiEsMenor(Ficha ficha, CancellationToken ct)
        {
            if (Hay is null || Hay.Version >= ficha.Version) return Task.FromResult(false);
            Hay = ficha;
            return Task.FromResult(true);
        }

        public Task<bool> Agregar(Ficha ficha, CancellationToken ct)
        {
            AlAgregar?.Invoke(this);
            if (Hay is not null) return Task.FromResult(false);
            Hay = ficha;
            return Task.FromResult(true);
        }
    }
}
