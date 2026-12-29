using Consul;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Scattered.Shared.Discovery;

public static class DiscoveryDependencyInjection
{
    public static IServiceCollection AddDiscovery(this IServiceCollection services, IConfiguration configuration)
    {
        return services.AddSingleton<IConsulClient, ConsulClient>(provider => new ConsulClient(consulConfig =>
            {
                var address = configuration["Discovery:Address"]
                    ?? throw new InvalidOperationException("Falta la clave Discovery:Address (la dirección de Consul) en la configuración.");
                consulConfig.Address = new Uri(address);
            }))
            .AddSingleton<IServiceDiscovery, ConsulServiceDiscovery>();
    }
}