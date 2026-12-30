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
}
