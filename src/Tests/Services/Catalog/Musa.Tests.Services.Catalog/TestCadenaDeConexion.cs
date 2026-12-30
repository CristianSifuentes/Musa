using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Musa.Shared.Databases.MongoDb;
using Musa.Shared.Discovery;
using Musa.Shared.Secrets;
using Musa.Shared.Setup.Databases;
using VaultSharp.V1.SecretsEngines;
using Xunit;

namespace Musa.Tests.Services.Catalog;

/// <summary>
/// R-cadena-de-conexion-en-cache (D25, nueva intención «1000 pedidos a la vez»). La carga del 30/12/2026 sobre aeaef6a
/// hizo unas 14 000 peticiones a Vault por corrida —una por DbContext— y algunas se cortaron: lecturas con 500 y compras
/// con 502 (evidencia 20261230-094854, -095328 y -095504). Se prueba el comportamiento a través de AddSqlServer, como lo
/// usa cada servicio, no una clase concreta: así la prueba falla contra el código viejo.
/// </summary>
public class TestCadenaDeConexion
{
    private sealed class DbPrueba(DbContextOptions<DbPrueba> options) : DbContext(options);

    private sealed class SecretosContados : ISecretManager
    {
        public int Lecturas;
        public int FallarLasPrimeras;
        public string Password = "primera";

        public Task<T> Get<T>(string path) where T : new()
        {
            int n = Interlocked.Increment(ref Lecturas);
            if (n <= FallarLasPrimeras) throw new HttpRequestException("Vault cortó la respuesta");
            return Task.FromResult(JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(new { username = "app", password = Password }))!);
        }

        public Task<UsernamePasswordCredentials> GetRabbitMQCredentials(string roleName) => throw new NotSupportedException();
    }

    private sealed class DescubrimientoContado : IServiceDiscovery
    {
        public int Consultas;
        public Task<string> GetFullAddress(string serviceKey, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<DiscoveryData> GetDiscoveryData(string serviceKey, CancellationToken ct = default)
        {
            Interlocked.Increment(ref Consultas);
            return Task.FromResult(new DiscoveryData("localhost", 1433));
        }
    }

    private sealed class Reloj : TimeProvider
    {
        public DateTimeOffset Ahora = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Ahora;
    }

    private static (ServiceProvider, SecretosContados, DescubrimientoContado) Montar(Reloj? reloj = null)
    {
        var secretos = new SecretosContados();
        var descubrimiento = new DescubrimientoContado();
        var services = new ServiceCollection();
        services.AddSingleton<ISecretManager>(secretos);
        services.AddSingleton<IServiceDiscovery>(descubrimiento);
        if (reloj is not null) services.AddSingleton<TimeProvider>(reloj);
        services.AddSqlServer<DbPrueba>("musa_prueba", "sqlserver-prueba");
        return (services.BuildServiceProvider(), secretos, descubrimiento);
    }

    private static string Abrir(ServiceProvider provider)
    {
        using IServiceScope scope = provider.CreateScope();   // un scope por petición o mensaje, como en los servicios
        return scope.ServiceProvider.GetRequiredService<DbPrueba>().Database.GetConnectionString()!;
    }

    [Fact]
    public async Task R_cadena_de_conexion_en_cache_mil_contextos_a_la_vez_no_van_mil_veces_a_Vault_ni_a_Consul()
    {
        var (provider, secretos, descubrimiento) = Montar();

        string[] cadenas = await Task.WhenAll(Enumerable.Range(0, 1000).Select(_ => Task.Run(() => Abrir(provider))));

        Assert.All(cadenas, c => Assert.Contains("Password=primera", c));
        Assert.Equal(1, secretos.Lecturas);
        Assert.Equal(1, descubrimiento.Consultas);
    }

    [Fact]
    public void R_cadena_de_conexion_en_cache_un_fallo_de_Vault_no_se_guarda()
    {
        var (provider, secretos, _) = Montar();
        secretos.FallarLasPrimeras = 1;

        Assert.Throws<HttpRequestException>(() => Abrir(provider));
        Assert.Contains("Password=primera", Abrir(provider));   // la siguiente petición vuelve a intentarlo
    }

    [Fact]
    public void R_cadena_de_conexion_en_cache_una_contrasena_rotada_se_recoge_al_caducar()
    {
        var reloj = new Reloj();
        var (provider, secretos, _) = Montar(reloj);
        Assert.Contains("Password=primera", Abrir(provider));

        secretos.Password = "rotada";
        reloj.Ahora += TimeSpan.FromMinutes(4);
        Assert.Contains("Password=primera", Abrir(provider));   // dentro de la vigencia

        reloj.Ahora += TimeSpan.FromMinutes(2);
        Assert.Contains("Password=rotada", Abrir(provider));    // pasados 5 minutos
    }

    // ── D26: MongoDB. El proveedor es Scoped y el event store de Sales lo usa en cada petición: una lectura de Vault por
    // petición (2 820 por corrida del escenario C1, evidencia 20261230-101339).

    private static (ServiceProvider, SecretosContados, DescubrimientoContado) MontarMongo(Reloj? reloj = null)
    {
        var secretos = new SecretosContados();
        var descubrimiento = new DescubrimientoContado();
        var services = new ServiceCollection();
        services.AddSingleton<ISecretManager>(secretos);
        services.AddSingleton<IServiceDiscovery>(descubrimiento);
        if (reloj is not null) services.AddSingleton<TimeProvider>(reloj);
        services.AddMongoDbConnectionProvider();
        return (services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }), secretos, descubrimiento);
    }

    private static string AbrirMongo(ServiceProvider provider)
    {
        using IServiceScope scope = provider.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IMongoDbConnectionProvider>().GetMongoConnectionString();
    }

    [Fact]
    public async Task R_cadena_de_conexion_en_cache_mongo_mil_scopes_a_la_vez_no_van_mil_veces_a_Vault()
    {
        var (provider, secretos, descubrimiento) = MontarMongo();

        string[] cadenas = await Task.WhenAll(Enumerable.Range(0, 1000).Select(_ => Task.Run(() => AbrirMongo(provider))));

        Assert.All(cadenas, c => Assert.Equal("mongodb://app:primera@localhost:1433", c));
        Assert.Equal(1, secretos.Lecturas);
        Assert.Equal(1, descubrimiento.Consultas);
    }

    [Fact]
    public void R_cadena_de_conexion_en_cache_mongo_un_fallo_de_Vault_no_se_guarda()
    {
        var (provider, secretos, _) = MontarMongo();
        secretos.FallarLasPrimeras = 1;

        Assert.ThrowsAny<Exception>(() => AbrirMongo(provider));
        Assert.Contains(":primera@", AbrirMongo(provider));
    }

    [Fact]
    public void R_cadena_de_conexion_en_cache_mongo_una_contrasena_rotada_se_recoge_al_caducar()
    {
        var reloj = new Reloj();
        var (provider, secretos, _) = MontarMongo(reloj);
        Assert.Contains(":primera@", AbrirMongo(provider));

        secretos.Password = "rotada";
        reloj.Ahora += TimeSpan.FromMinutes(4);
        Assert.Contains(":primera@", AbrirMongo(provider));

        reloj.Ahora += TimeSpan.FromMinutes(2);
        Assert.Contains(":rotada@", AbrirMongo(provider));
    }
}
