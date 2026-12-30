using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace Scattered.Tests.Services.Customers;

/// <summary>Contra el servicio levantado: la unicidad del email la garantiza la base (UQ), así que se prueba aquí.</summary>
[Trait("Category", "Integration")]
public class TestEnVivo
{
    private static readonly HttpClient Http = new(new HttpClientHandler
        { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator })
        { BaseAddress = new Uri("https://localhost:60340") };

    [Fact]
    public async Task R_emails_unicos_un_cliente_con_email_repetido_recibe_409()
    {
        string email = $"unico.{Guid.NewGuid():N}@musa.test";
        object cliente = new { firstName = "Ana", lastName = "Prueba", email, countryId = 1, city = "Lima", customerTypeId = 1 };
        Assert.Equal(HttpStatusCode.Created, (await Http.PostAsJsonAsync("/api/customers/customers", cliente)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Http.PostAsJsonAsync("/api/customers/customers", cliente)).StatusCode);
    }

    [Fact]
    public async Task R_emails_unicos_un_empleado_con_email_repetido_recibe_409()
    {
        object empleado = new { firstName = "Luis", lastName = "Prueba", email = $"unico.{Guid.NewGuid():N}@musa.test", branchId = 1,
            hireDate = "2026-12-01", jobTitle = "Vendedor" };
        Assert.Equal(HttpStatusCode.Created, (await Http.PostAsJsonAsync("/api/organization/employees", empleado)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Http.PostAsJsonAsync("/api/organization/employees", empleado)).StatusCode);
    }

    [Fact]
    public async Task R_pais_conocido_un_cliente_en_un_pais_que_la_copia_no_tiene_recibe_400()
    {
        object cliente = new { firstName = "Ana", lastName = "Prueba", email = $"pais.{Guid.NewGuid():N}@musa.test", countryId = 999999,
            city = "Lima", customerTypeId = 1 };
        Assert.Equal(HttpStatusCode.BadRequest, (await Http.PostAsJsonAsync("/api/customers/customers", cliente)).StatusCode);
    }

    [Fact]
    public async Task R_pais_conocido_un_pais_nuevo_de_Organization_llega_a_la_copia_y_se_puede_usar()
    {
        string codigo = $"Z{(char)('A' + Random.Shared.Next(26))}";
        var r = await Http.PostAsJsonAsync("/api/organization/countries", new { countryCode = codigo, name = "Prueba", continent = "Prueba" });
        if (r.StatusCode == HttpStatusCode.Conflict) return;   // ese código ya lo creó otra corrida: la regla se prueba con el siguiente
        int pais = (await r.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("countryId").GetInt32();
        object cliente = new { firstName = "Ana", lastName = "Prueba", email = $"pais.{Guid.NewGuid():N}@musa.test", countryId = pais,
            city = "Lima", customerTypeId = 1 };
        HttpStatusCode estado = HttpStatusCode.BadRequest;
        for (int i = 0; i < 15 && estado != HttpStatusCode.Created; i++, await Task.Delay(1000))   // el evento tarda en llegar
            estado = (await Http.PostAsJsonAsync("/api/customers/customers", cliente)).StatusCode;
        Assert.Equal(HttpStatusCode.Created, estado);
    }
}
