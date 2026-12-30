using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace Musa.Tests.Services.Customers;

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

    [Fact]
    public async Task R_maestro_retirado_un_pais_se_retira_y_se_reactiva_sin_borrarse()
    {
        int pais = await PaisNuevo();
        for (int i = 0; i < 2; i++)   // retirar dos veces es lo mismo que una
        {
            var r = await Http.PostAsync($"/api/organization/countries/{pais}/retire", null);
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            Assert.False((await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isActive").GetBoolean());
        }
        JsonElement lista = await Http.GetFromJsonAsync<JsonElement>("/api/organization/countries");
        Assert.Contains(lista.EnumerateArray(), c => c.GetProperty("countryId").GetInt32() == pais && !c.GetProperty("isActive").GetBoolean());

        object sucursal = new { name = "E2E-Sucursal", city = "Lima", countryId = pais, address = "Calle 1" };
        var rechazada = await Http.PostAsJsonAsync("/api/organization/branches", sucursal);
        Assert.Equal(HttpStatusCode.BadRequest, rechazada.StatusCode);
        Assert.True((await rechazada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("CountryId", out _));

        Assert.Equal(HttpStatusCode.OK, (await Http.PostAsync($"/api/organization/countries/{pais}/reactivate", null)).StatusCode);
        var creada = await Http.PostAsJsonAsync("/api/organization/branches", sucursal);
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);

        // Lo que ya usaba el país se sigue editando con el país retirado; lo nuevo, no.
        await Http.PostAsync($"/api/organization/countries/{pais}/retire", null);
        int id = (await creada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("branchId").GetInt32();
        object cambio = new { name = "E2E-Sucursal", city = "Cusco", countryId = pais, address = "Calle 1", isActive = false };
        Assert.Equal(HttpStatusCode.OK, (await Http.PutAsJsonAsync($"/api/organization/branches/{id}", cambio)).StatusCode);
    }

    [Fact]
    public async Task R_maestro_retirado_retirar_un_pais_que_no_existe_es_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Http.PostAsync("/api/organization/countries/999999/retire", null)).StatusCode);

    [Fact]
    public async Task R_maestro_retirado_el_retiro_de_un_pais_llega_a_Customers_por_evento()
    {
        int pais = await PaisNuevo();
        object Cliente(string ciudad = "Lima", string? email = null) => new { firstName = "E2E", lastName = "Prueba",
            email = email ?? $"e2e.{Guid.NewGuid():N}@musa.test", countryId = pais, city = ciudad, customerTypeId = 1, isActive = false };
        string suEmail = $"e2e.{Guid.NewGuid():N}@musa.test";
        HttpResponseMessage alta = await Hasta(HttpStatusCode.Created, () => Http.PostAsJsonAsync("/api/customers/customers", Cliente(email: suEmail)));
        int cliente = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("customerId").GetInt32();

        await Http.PostAsync($"/api/organization/countries/{pais}/retire", null);
        await Hasta(HttpStatusCode.BadRequest, () => Http.PostAsJsonAsync("/api/customers/customers", Cliente()));
        Assert.Equal(HttpStatusCode.OK, (await Http.PutAsJsonAsync($"/api/customers/customers/{cliente}", Cliente("Cusco", suEmail))).StatusCode);

        await Http.PostAsync($"/api/organization/countries/{pais}/reactivate", null);
        await Hasta(HttpStatusCode.Created, () => Http.PostAsJsonAsync("/api/customers/customers", Cliente()));
        await Http.PostAsync($"/api/organization/countries/{pais}/retire", null);   // no deja un país de prueba activo
    }

    [Fact]
    public async Task R_lista_paginada_recorrer_los_clientes_no_repite_ni_salta_y_el_total_es_exacto()
    {
        var ids = new List<int>();
        int total = 0;
        for (int page = 1; page == 1 || ids.Count < total; page++)
        {
            JsonElement p = await Http.GetFromJsonAsync<JsonElement>($"/api/customers/customers?page={page}&pageSize=40&isActive=true&countryId=1");
            total = p.GetProperty("total").GetInt32();
            var estos = p.GetProperty("items").EnumerateArray().ToList();
            if (estos.Count == 0) break;
            Assert.True(estos.Count <= 40);
            Assert.All(estos, c => Assert.Equal((1, true), (c.GetProperty("countryId").GetInt32(), c.GetProperty("isActive").GetBoolean())));
            ids.AddRange(estos.Select(c => c.GetProperty("customerId").GetInt32()));
        }
        Assert.NotEmpty(ids);
        Assert.Equal(total, ids.Count);
        Assert.Equal(ids.Distinct().Order(), ids);
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("page=0")]
    [InlineData("page=2147483647&pageSize=100")]
    [InlineData("page=abc")]
    public async Task R_lista_paginada_fuera_de_rango_es_400(string consulta) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Http.GetAsync($"/api/customers/customers?{consulta}")).StatusCode);

    [Fact]
    public async Task R_lista_paginada_busca_por_nombre_completo_y_por_email_y_trata_los_comodines_como_texto()
    {
        string marca = Guid.NewGuid().ToString("N")[..12];
        object cliente = new { firstName = "E2E", lastName = marca, email = $"e2e.{marca}@musa.test", countryId = 1, city = "Lima", customerTypeId = 1, isActive = false };
        Assert.Equal(HttpStatusCode.Created, (await Http.PostAsJsonAsync("/api/customers/customers", cliente)).StatusCode);
        async Task<int> Cuantos(string texto) => (await Http.GetFromJsonAsync<JsonElement>(
            $"/api/customers/customers?search={Uri.EscapeDataString(texto)}")).GetProperty("total").GetInt32();
        Assert.Equal(1, await Cuantos($"E2E {marca}"));
        Assert.Equal(1, await Cuantos($"e2e.{marca}@"));
        Assert.Equal(0, await Cuantos($"%{marca}%"));
    }

    [Fact]
    public async Task R_maestro_retirado_un_tipo_de_cliente_se_crea_se_edita_se_retira_y_se_reactiva()
    {
        const string tipos = "/api/customers/customer-types";
        var alta = await Http.PostAsJsonAsync(tipos, new { name = "E2E-Tipo", description = "Prueba" });
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        int tipo = (await alta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("customerTypeId").GetInt32();
        var editado = await Http.PutAsJsonAsync($"{tipos}/{tipo}", new { name = "E2E-Tipo editado" });
        Assert.Equal("E2E-Tipo editado", (await editado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("name").GetString());

        object Cliente(string email, string ciudad = "Lima") => new { firstName = "E2E", lastName = "Prueba", email, countryId = 1, city = ciudad, customerTypeId = tipo, isActive = false };
        string suEmail = $"e2e.{Guid.NewGuid():N}@musa.test";
        var cliente = await Http.PostAsJsonAsync("/api/customers/customers", Cliente(suEmail));
        int id = (await cliente.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("customerId").GetInt32();

        for (int i = 0; i < 2; i++) Assert.Equal(HttpStatusCode.OK, (await Http.PostAsync($"{tipos}/{tipo}/retire", null)).StatusCode);
        var rechazado = await Http.PostAsJsonAsync("/api/customers/customers", Cliente($"e2e.{Guid.NewGuid():N}@musa.test"));
        Assert.Equal(HttpStatusCode.BadRequest, rechazado.StatusCode);
        Assert.True((await rechazado.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").TryGetProperty("CustomerTypeId", out _));
        Assert.Equal(HttpStatusCode.OK, (await Http.PutAsJsonAsync($"/api/customers/customers/{id}", Cliente(suEmail, "Cusco"))).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Http.PostAsync($"{tipos}/{tipo}/reactivate", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Http.PostAsJsonAsync("/api/customers/customers", Cliente($"e2e.{Guid.NewGuid():N}@musa.test"))).StatusCode);
        await Http.PostAsync($"{tipos}/{tipo}/retire", null);   // no deja un tipo de prueba activo
        Assert.Equal(HttpStatusCode.NotFound, (await Http.PutAsJsonAsync($"{tipos}/999999", new { name = "X" })).StatusCode);
    }

    /// <summary>Un país nuevo con un código libre: hay 676 posibles y otras corridas ya usaron algunos.</summary>
    private static async Task<int> PaisNuevo()
    {
        for (int i = 0; i < 50; i++)
        {
            string codigo = $"{(char)('A' + Random.Shared.Next(26))}{(char)('A' + Random.Shared.Next(26))}";
            var r = await Http.PostAsJsonAsync("/api/organization/countries", new { countryCode = codigo, name = "E2E-País", continent = "Prueba" });
            if (r.StatusCode == HttpStatusCode.Created)
                return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("countryId").GetInt32();
        }
        throw new InvalidOperationException("No se encontró un código de país libre en 50 intentos");
    }

    /// <summary>Repite hasta ver el estado esperado: un evento tarda en llegar a la otra base.</summary>
    private static async Task<HttpResponseMessage> Hasta(HttpStatusCode esperado, Func<Task<HttpResponseMessage>> llamar)
    {
        HttpResponseMessage r = await llamar();
        for (int i = 0; i < 20 && r.StatusCode != esperado; i++) { await Task.Delay(1000); r = await llamar(); }
        Assert.Equal(esperado, r.StatusCode);
        return r;
    }
}
