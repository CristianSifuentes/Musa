using Musa.Services.Customers;
using Musa.Services.Customers.Customers;
using Musa.Services.Customers.Organization;
using Xunit;

namespace Musa.Tests.Services.Customers;

/// <summary>Reglas puras de Customers y Organization (spec §4), sin base de datos ni red.</summary>
public class TestReglas
{
    private static CustomerInput Cliente(string email = "ana@musa.test") => new("Ana", "Prueba", email, null, 1, "Lima", 1);
    private static EmployeeInput Empleado(string email = "luis@musa.test") =>
        new("Luis", "Prueba", email, 1, new DateOnly(2026, 12, 1), "Vendedor");
    private static readonly DateOnly Hoy = new(2026, 12, 29);

    [Fact]
    public void R_emails_unicos_un_cliente_valido_no_tiene_errores() => Assert.Empty(ReglasDeClientes.Validar(Cliente()));

    [Fact]
    public void R_emails_unicos_acepta_los_emails_de_SQLDeep_con_acentos() =>
        Assert.Empty(ReglasDeClientes.Validar(Cliente("martín.garcía1@email.com")));

    [Theory]
    [InlineData("")]
    [InlineData("sin-arroba")]
    [InlineData("dos@@musa.test")]
    [InlineData("a@sinpunto")]
    [InlineData("@musa.test")]
    [InlineData("con espacio@musa.test")]
    public void R_emails_unicos_un_email_mal_formado_se_rechaza(string email)
    {
        Assert.Contains("Email", ReglasDeClientes.Validar(Cliente(email)).Keys);
        Assert.Contains("Email", ReglasDeOrganizacion.Validar(Empleado(email), Hoy).Keys);
    }

    [Fact]
    public void R_datos_de_cliente_nombre_ciudad_pais_y_tipo_son_obligatorios()
    {
        var errores = ReglasDeClientes.Validar(new CustomerInput(" ", "", "a@b.co", null, 0, "", 0));
        Assert.Equal(new[] { "City", "CountryId", "CustomerTypeId", "FirstName", "LastName" }, errores.Keys.Order());
    }

    [Theory]
    [InlineData("PE", true)]
    [InlineData("pe", false)]
    [InlineData("PER", false)]
    [InlineData("P1", false)]
    public void R_codigo_de_pais_son_dos_letras_mayusculas(string codigo, bool valido) =>
        Assert.Equal(valido, !ReglasDeOrganizacion.Validar(new CountryInput(codigo, "Perú", "América")).ContainsKey("CountryCode"));

    [Theory]
    [InlineData(null, false, false)]   // alta con un país retirado
    [InlineData(7, false, false)]      // cambio hacia un país retirado
    [InlineData(5, false, true)]       // ya lo tenía: se puede seguir editando lo demás
    [InlineData(null, true, true)]     // país activo
    [InlineData(null, null, true)]     // no existe: lo dice otra regla, no esta
    public void R_maestro_retirado_no_se_acepta_en_altas_ni_al_cambiar_la_referencia(int? anterior, bool? activo, bool valido)
    {
        var errores = new Dictionary<string, string[]>();
        Forma.NoRetirado(errores, "CountryId", "El país", 5, anterior, activo);
        Assert.Equal(valido, !errores.ContainsKey("CountryId"));
    }

    [Fact]
    public void R_datos_de_empleado_la_fecha_de_ingreso_no_es_futura()
    {
        Assert.Empty(ReglasDeOrganizacion.Validar(Empleado() with { HireDate = Hoy }, Hoy));
        Assert.Contains("HireDate", ReglasDeOrganizacion.Validar(Empleado() with { HireDate = Hoy.AddDays(1) }, Hoy).Keys);
    }
}
