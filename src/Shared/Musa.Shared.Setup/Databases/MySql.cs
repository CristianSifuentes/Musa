using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Musa.Shared.Databases.MySql;


namespace Musa.Shared.Setup.Databases;

public static class MySql
{
    public static IServiceCollection AddMySql<T>(this IServiceCollection serviceCollection, string databaseName)
        where T : DbContext
    {
        // Misma caché que SqlServer: sin ella, cada DbContext llama a Consul y a Vault.
        string clave = typeof(T).FullName!;
        Func<IServiceProvider, Task<string>> cadena = serviceProvider => serviceProvider
            .GetRequiredKeyedService<CadenaDeConexionEnCache>(clave).Obtener(() => GetConnectionString(serviceProvider, databaseName));
        return serviceCollection
            .AddKeyedSingleton<CadenaDeConexionEnCache>(clave)
            .AddMySqlDbContext<T>(cadena)
            .AddMysqlHealthCheck(cadena);
    }

    private static async Task<string> GetConnectionString(IServiceProvider serviceProvider, string databaseName)
    {
        ISecretManager secretManager = serviceProvider.GetRequiredService<ISecretManager>();
        IServiceDiscovery serviceDiscovery = serviceProvider.GetRequiredService<IServiceDiscovery>();

        DiscoveryData mysqlData = await serviceDiscovery.GetDiscoveryData(DiscoveryServices.MySql);
        MySqlCredentials credentials = await secretManager.Get<MySqlCredentials>("mysql");
        // Modo SSL desde la configuración (Database:MySql:SslMode): Preferred si no se indica, Required en la nube. En el
        // desarrollo local (localhost) va Disabled: con MySQL lento, el handshake TLS de MySql.Data agota un temporizador cuya
        // excepción salta en otro hilo y tumba el proceso entero, fuera de cualquier try/catch (29/12/2026).
        string sslMode = serviceProvider.GetService<IConfiguration>()?["Database:MySql:SslMode"] ?? "Preferred";

        return
            $"Server={mysqlData.Server};Port={mysqlData.Port};Database={databaseName};Uid={credentials.username};password={credentials.password};SslMode={sslMode};";
    }


    private record MySqlCredentials
    {
        public string username { get; init; } = null!;
        public string password { get; init; } = null!;
    }
}