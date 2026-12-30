using Scattered.Services.Sales.Domain;
using Xunit;

namespace Scattered.Tests.Services.Sales;

/// <summary>Reglas del pedido de Sales (spec §4, D8, D13, D15, D16) en el dominio puro: sin base, sin RabbitMQ, sin HTTP.</summary>
public class TestPedido
{
    private static readonly Entrega Lima = new("Av. Arte 1", "Lima", "Perú");
    private static NuevoPedido EnLinea(params (int p, int q)[] l) =>
        new(1, null, null, Lima, l.Select(x => new LineaPedida(x.p, x.q)).ToList(), null);
    private static NuevoPedido Mostrador() => new(1, 3, 7, null, [new LineaPedida(1, 1)], null);

    [Fact]
    public void R_mostrador_o_en_linea_los_dos_casos_validos() =>
        Assert.All(new[] { EnLinea((1, 1)), Mostrador(), Mostrador() with { Delivery = Lima } }, p => Assert.Empty(ReglasDePedido.Validar(p)));

    [Fact]
    public void R_mostrador_o_en_linea_sucursal_sin_empleado_o_empleado_sin_sucursal_se_rechaza()
    {
        Assert.Contains("BranchId", ReglasDePedido.Validar(Mostrador() with { EmployeeId = null }).Keys);
        Assert.Contains("BranchId", ReglasDePedido.Validar(Mostrador() with { BranchId = null, Delivery = Lima }).Keys);
    }

    [Fact]
    public void R_mostrador_o_en_linea_en_linea_exige_direccion_completa()
    {
        Assert.Contains("Delivery", ReglasDePedido.Validar(EnLinea((1, 1)) with { Delivery = null }).Keys);
        Assert.Contains("Delivery", ReglasDePedido.Validar(EnLinea((1, 1)) with { Delivery = Lima with { City = " " } }).Keys);
        Assert.Contains("Delivery", ReglasDePedido.Validar(Mostrador() with { Delivery = Lima with { Country = "" } }).Keys);
    }

    [Fact]
    public void R_mostrador_o_en_linea_las_lineas_no_vacias_positivas_y_sin_repetir()
    {
        Assert.Contains("Lines", ReglasDePedido.Validar(EnLinea()).Keys);
        Assert.Contains("Lines.Quantity", ReglasDePedido.Validar(EnLinea((1, 0))).Keys);
        Assert.Contains("Lines.ProductId", ReglasDePedido.Validar(EnLinea((1, 1), (1, 2))).Keys);
    }

    [Fact]
    public void R_total_suma_lineas_el_total_lo_calcula_el_dominio()
    {
        var lineas = new List<Linea> { new(598, 1, 2, 2299.99m), new(599, 2, 1, 0m), new(600, 3, 3, 10.50m) };
        Order pedido = Order.Crear(201, EnLinea((1, 2), (2, 1), (3, 3)), lineas, DateTime.UtcNow);
        Assert.Equal(2 * 2299.99m + 3 * 10.50m, pedido.Total);   // con una línea de precio 0 (caso límite)
        Assert.Equal(Estado.Created, pedido.Status);
    }

    [Theory]
    [InlineData("Pago con 4111 1111 1111 1111", "Pago con [tarjeta eliminada]")]
    [InlineData("tarjeta 5500-0000-0000-0004 vence 12/30", "tarjeta [tarjeta eliminada] vence 12/30")]
    [InlineData("4111111111111111", "[tarjeta eliminada]")]
    public void A_tarjeta_en_notas_una_tarjeta_valida_se_elimina(string notas, string esperado) =>
        Assert.Equal(esperado, Tarjetas.Limpiar(notas));

    [Theory]
    [InlineData("Llamar al 999 888 777 antes de entregar")]   // un teléfono no es una tarjeta
    [InlineData("Pedido 1234567890123")]                       // 13 dígitos que NO pasan Luhn
    [InlineData(null)]
    public void A_tarjeta_en_notas_lo_que_no_es_tarjeta_no_se_toca(string? notas) =>
        Assert.Equal(notas, Tarjetas.Limpiar(notas));

    [Fact]
    public void A_tarjeta_en_notas_el_pedido_nace_sin_la_tarjeta()
    {
        Order pedido = Order.Crear(201, EnLinea((1, 1)) with { Notes = "visa 4111 1111 1111 1111" }, [new(598, 1, 1, 1m)], DateTime.UtcNow);
        Assert.DoesNotContain("4111", pedido.Notes);
    }

    [Fact]
    public void A_idempotency_key_24h_la_clave_vale_24_horas_y_despues_crea_un_pedido_nuevo()
    {
        var creada = new DateTime(2026, 12, 29, 23, 0, 0, DateTimeKind.Utc);
        Assert.True(ReglasDePedido.ClaveVigente(creada, creada.AddHours(23).AddMinutes(59)));
        Assert.False(ReglasDePedido.ClaveVigente(creada, creada.AddHours(24)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(201)]
    [InlineData(int.MaxValue)]
    public void R_id_de_pedido_el_entero_y_el_guid_van_y_vuelven(int orderId) =>
        Assert.Equal(orderId, IdDePedido.AEntero(IdDePedido.AGuid(orderId)));

    [Fact]
    public void R_id_de_pedido_un_guid_de_Orders_no_se_confunde_con_uno_de_Sales() =>
        Assert.Throws<ArgumentException>(() => IdDePedido.AEntero(Guid.NewGuid()));
}
