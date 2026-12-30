using Scattered.Services.Sales.Domain;
using Xunit;

namespace Scattered.Tests.Services.Sales;

/// <summary>El ciclo del pedido (D14, spec §4): una prueba por transición, válida e inválida (estación 6, sección 5).</summary>
public class TestEstados
{
    private static readonly DateTime Ahora = new(2026, 12, 29, 23, 0, 0, DateTimeKind.Utc);

    private static Order Pedido(params string[] hasta)
    {
        Order o = Order.Crear(201, new NuevoPedido(1, null, null, new Entrega("C", "Lima", "Perú"), [new LineaPedida(1, 1)], null),
            [new Linea(598, 1, 1, 10m)], Ahora);
        foreach (string e in hasta)
            Assert.Null(e switch
            {
                Estado.Paid => o.Pagar(Ahora), Estado.Dispatched => o.Despachar("GUIA-1", Ahora), Estado.Completed => o.Completar(Ahora),
                Estado.Cancelled => o.Cancelar(null, Ahora), _ => o.Fallar("x", Ahora)
            });
        return o;
    }

    [Fact]
    public void R_estados_en_orden_el_camino_feliz_Created_Paid_Dispatched_Completed()
    {
        Order o = Pedido(Estado.Paid, Estado.Dispatched, Estado.Completed);
        Assert.Equal(Estado.Completed, o.Status);
        Assert.Equal("GUIA-1", o.TrackingNumber);
    }

    [Fact]
    public void R_estados_en_orden_no_se_salta_ningun_paso()
    {
        Assert.Equal(409, Pedido().Despachar("G", Ahora)!.Value.Estado);              // despachar sin pagar
        Assert.Equal(409, Pedido().Completar(Ahora)!.Value.Estado);                    // completar sin despachar
        Assert.Equal(409, Pedido(Estado.Paid).Completar(Ahora)!.Value.Estado);
        Assert.Equal(409, Pedido(Estado.Paid).Pagar(Ahora)!.Value.Estado);            // pagar dos veces
    }

    [Theory]
    [InlineData(Estado.Completed)]
    [InlineData(Estado.Cancelled)]
    [InlineData(Estado.Failed)]
    public void R_estados_en_orden_los_estados_finales_no_cambian(string final)
    {
        Order o = final == Estado.Completed ? Pedido(Estado.Paid, Estado.Dispatched, Estado.Completed) : Pedido(final);
        Assert.Equal(409, o.Pagar(Ahora)!.Value.Estado);
        Assert.Equal(409, o.Cancelar(null, Ahora)!.Value.Estado);
        Assert.Equal(final, o.Status);
    }

    [Fact]
    public void R_cancelar_antes_de_despacho_desde_Created_o_Paid_si()
    {
        Assert.Null(Pedido().Cancelar("cambió de idea", Ahora));
        Order pagado = Pedido(Estado.Paid);
        Assert.Null(pagado.Cancelar(null, Ahora));
        Assert.Equal("Cancelado por el operador", pagado.Reason);
    }

    [Fact]
    public void R_cancelar_antes_de_despacho_un_despachado_no_se_cancela() =>
        Assert.Equal(409, Pedido(Estado.Paid, Estado.Dispatched).Cancelar(null, Ahora)!.Value.Estado);

    [Fact]
    public void R_cancelar_antes_de_despacho_el_motivo_tampoco_guarda_tarjetas()
    {
        Order o = Pedido();
        o.Cancelar("la tarjeta 4111 1111 1111 1111 fue rechazada", Ahora);
        Assert.DoesNotContain("4111", o.Reason);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("123456789012345678901234567890123456789012345678901")]   // 51 caracteres
    public void R_despachar_con_guia_sin_guia_valida_es_400_y_no_cambia_el_estado(string? guia)
    {
        Order o = Pedido(Estado.Paid);
        Assert.Equal(400, o.Despachar(guia, Ahora)!.Value.Estado);
        Assert.Equal(Estado.Paid, o.Status);
    }
}
