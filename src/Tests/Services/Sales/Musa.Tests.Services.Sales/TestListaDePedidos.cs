using Musa.Services.Sales;
using Musa.Services.Sales.Domain;
using Xunit;

namespace Musa.Tests.Services.Sales;

/// <summary>Lista de pedidos (D30) y motivo visible: las partes puras, sin base ni red.</summary>
public class TestListaDePedidos
{
    [Theory]
    [InlineData(null, null, null, null)]
    [InlineData("Paid", "2026-12-01", "2026-12-01", null)]   // un solo día es un rango válido
    [InlineData("Pagado", null, null, "Status")]
    [InlineData("paid", null, null, "Status")]
    [InlineData(null, "2026-12-02", "2026-12-01", "From")]
    [InlineData(null, null, "9999-12-31", null)]             // el último día posible no desborda
    public void R_lista_paginada_los_filtros_de_pedidos_se_validan(string? estado, string? desde, string? hasta, string? error)
    {
        var errores = new FiltroDePedidos(estado, desde is null ? null : DateOnly.Parse(desde), hasta is null ? null : DateOnly.Parse(hasta)).Validar();
        Assert.Equal(error is null ? [] : new[] { error }, errores.Keys);
    }

    [Fact]
    public void R_motivo_visible_un_pedido_cancelado_o_fallido_devuelve_su_motivo_y_uno_vivo_no()
    {
        static Order Nuevo() => Order.Crear(1, new NuevoPedido(1, null, null, new Entrega("C", "L", "P"), [new LineaPedida(1, 1)], null),
            [new Linea(1, 1, 1, 10m)], DateTime.UtcNow);
        Order cancelado = Nuevo(), fallido = Nuevo();
        Assert.Null(cancelado.Cancelar("Ya no lo quiere", DateTime.UtcNow));
        Assert.Null(fallido.Fallar("Sin stock", DateTime.UtcNow));
        Assert.Equal("Ya no lo quiere", PedidoRespuesta.De(cancelado).Reason);
        Assert.Equal("Sin stock", PedidoRespuesta.De(fallido).Reason);
        Assert.Null(PedidoRespuesta.De(Nuevo()).Reason);
    }
}
