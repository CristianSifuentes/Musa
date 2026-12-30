using Microsoft.EntityFrameworkCore;

namespace Musa.Shared.Setup.Databases;

/// <summary>
/// Un contexto de Musa sobre SQL Server (paso 4): la dirección sale de Consul («SqlServer») y el usuario de SU base de Vault
/// (secret/sqlserver-&lt;contexto&gt;), que levantar.sh carga desde el .env. Cada contexto entra con su propio usuario, que
/// solo tiene permisos en su base (D3, fronteras.sh).
/// </summary>
public static class SqlServer
{
    public static IServiceCollection AddSqlServer<T>(this IServiceCollection services, string databaseName, string secretName)
        where T : DbContext
    {
        // Una caché por contexto: la cadena se resuelve contra Consul y Vault como mucho cada 5 minutos, no en cada DbContext.
        services.AddKeyedSingleton<CadenaDeConexionEnCache>(typeof(T).FullName);
        services.AddDbContext<T>((provider, options) =>
            options.UseSqlServer(provider.GetRequiredKeyedService<CadenaDeConexionEnCache>(typeof(T).FullName)
                    .Obtener(() => GetConnectionString(provider, databaseName, secretName)).GetAwaiter().GetResult(),
                sql => sql.EnableRetryOnFailure(5)));
        return services;
    }

    private static async Task<string> GetConnectionString(IServiceProvider provider, string databaseName, string secretName)
    {
        var secrets = provider.GetRequiredService<ISecretManager>();
        var discovery = provider.GetRequiredService<IServiceDiscovery>();
        DiscoveryData servidor = await discovery.GetDiscoveryData("SqlServer");
        Credenciales credenciales = await secrets.Get<Credenciales>(secretName);
        // TrustServerCertificate solo porque el certificado de desarrollo de SQL Server es autofirmado; en la nube, false.
        return $"Server={servidor.Server},{servidor.Port};Database={databaseName};User Id={credenciales.username};" +
               $"Password={credenciales.password};Encrypt=True;TrustServerCertificate=True;";
    }

    private record Credenciales
    {
        public string username { get; init; } = null!;
        public string password { get; init; } = null!;
    }
}
