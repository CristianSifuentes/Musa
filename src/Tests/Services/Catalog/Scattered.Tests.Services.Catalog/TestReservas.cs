using Scattered.Services.Catalog.Domain;
using Xunit;

namespace Scattered.Tests.Services.Catalog;

/// <summary>Reglas de reserva (paso 4.3) en el dominio puro. La atomicidad y la última unidad se prueban en vivo (flujos.sh).</summary>
public class TestReservas
{
    private static ReservationRequest Pedido(params (int p, int q)[] lineas) =>
        new(7, lineas.Select(l => new ReservationLineRequest(l.p, l.q)).ToList());

    [Fact]
    public void R_reserva_atomica_una_reserva_valida_no_tiene_errores() =>
        Assert.Empty(ReglasDeReserva.Validar(Pedido((1, 2), (2, 1))));

    [Fact]
    public void R_reserva_atomica_sin_lineas_o_cantidad_no_positiva_se_rechaza()
    {
        Assert.Contains("Lines", ReglasDeReserva.Validar(Pedido()).Keys);
        Assert.Contains("Lines.Quantity", ReglasDeReserva.Validar(Pedido((1, 0))).Keys);
    }

    [Fact]
    public void R_reserva_atomica_un_producto_repetido_se_rechaza() =>
        Assert.Contains("Lines.ProductId", ReglasDeReserva.Validar(Pedido((1, 1), (1, 2))).Keys);

    [Fact]
    public void R_reserva_vence_una_pendiente_vence_al_cumplir_su_plazo()
    {
        var vence = new DateTime(2026, 12, 29, 20, 0, 0, DateTimeKind.Utc);
        Assert.False(ReglasDeReserva.Vencida(Estados.Pending, vence, vence.AddSeconds(-1)));
        Assert.True(ReglasDeReserva.Vencida(Estados.Pending, vence, vence));
    }

    [Fact]
    public void R_reserva_vence_una_confirmada_o_liberada_nunca_vence()
    {
        var vence = new DateTime(2026, 12, 29, 20, 0, 0, DateTimeKind.Utc);
        Assert.False(ReglasDeReserva.Vencida(Estados.Confirmed, vence, vence.AddHours(1)));
        Assert.False(ReglasDeReserva.Vencida(Estados.Released, vence, vence.AddHours(1)));
    }

    [Theory]
    [InlineData(Estados.Confirmed, "YaConfirmada")]
    [InlineData(Estados.Released, "Liberada")]
    [InlineData(Estados.Expired, "Rehacer")]
    [InlineData(null, "Rehacer")]
    public void A_reserva_vence_al_confirmar_lo_que_no_estaba_pendiente_se_decide_sin_vender_dos_veces(string? status, string decision) =>
        Assert.Equal(decision, ReglasDeReserva.AlConfirmar(status));
}
