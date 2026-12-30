using Musa.Services.Catalog.Domain;
using Xunit;

namespace Musa.Tests.Services.Catalog;

/// <summary>Regla R-codigo-precio-stock (spec §4), en el dominio puro de Catalog: sin base de datos ni red.</summary>
public class TestReglas
{
    private static NewProduct Valido() => new("PINT-999", "Óleo de prueba", 1, 100m, 5, null);

    [Theory]
    [InlineData(255, true)]
    [InlineData(256, false)]
    public void R_motivo_del_ajuste_cabe_en_la_base(int largo, bool valido) =>
        Assert.Equal(valido, !Reglas.Validar(new StockAdjustment(1, new string('x', largo)), stockActual: 0).ContainsKey("Reason"));

    [Theory]
    [InlineData(null, false, false)]   // alta con una categoría retirada
    [InlineData(7, false, false)]      // cambio hacia una retirada
    [InlineData(5, false, true)]       // ya la tenía
    [InlineData(null, true, true)]
    [InlineData(null, null, true)]     // no existe: lo dice la FK
    public void R_maestro_retirado_una_categoria_retirada_no_se_usa_en_algo_nuevo(int? anterior, bool? activa, bool valido) =>
        Assert.Equal(valido, !Reglas.CategoriaUsable(5, anterior, activa).ContainsKey("CategoryId"));

    [Fact]
    public void R_codigo_precio_stock_un_producto_valido_no_tiene_errores() => Assert.Empty(Reglas.Validar(Valido()));

    [Fact]
    public void R_codigo_precio_stock_precio_y_stock_no_pueden_ser_negativos()
    {
        var errores = Reglas.Validar(Valido() with { Price = -0.01m, Stock = -1 });
        Assert.Contains("Price", errores.Keys);
        Assert.Contains("Stock", errores.Keys);
    }

    [Fact]
    public void R_codigo_precio_stock_el_precio_cero_y_el_stock_cero_son_validos() =>
        Assert.Empty(Reglas.Validar(Valido() with { Price = 0m, Stock = 0 }));   // casos límite (estación 6 §4)

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("CODIGO-DE-MAS-DE-20-C")]
    public void R_codigo_precio_stock_el_codigo_es_obligatorio_y_corto(string codigo) =>
        Assert.Contains("ProductCode", Reglas.Validar(Valido() with { ProductCode = codigo }).Keys);

    [Fact]
    public void R_codigo_precio_stock_nombre_y_categoria_son_obligatorios()
    {
        var errores = Reglas.Validar(Valido() with { Name = " ", CategoryId = 0 });
        Assert.Contains("Name", errores.Keys);
        Assert.Contains("CategoryId", errores.Keys);
    }

    [Fact]
    public void R_codigo_precio_stock_un_ajuste_no_deja_el_stock_negativo()
    {
        Assert.Contains("Delta", Reglas.Validar(new StockAdjustment(-6, "rotura"), stockActual: 5).Keys);
        Assert.Empty(Reglas.Validar(new StockAdjustment(-5, "rotura"), stockActual: 5));   // hasta 0 sí
    }

    [Fact]
    public void R_codigo_precio_stock_todo_ajuste_lleva_motivo() =>
        Assert.Contains("Reason", Reglas.Validar(new StockAdjustment(3, ""), stockActual: 5).Keys);
}
