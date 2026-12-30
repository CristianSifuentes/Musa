using Scattered.Shared.Communication.Consumer.Inbox;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Scattered.Shared.Communication.Consumer;
using Scattered.Shared.Communication.Consumer.Handler;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.Publisher;
using Scattered.Shared.Communication.RabbitMQ.Consumer;
using Scattered.Shared.Communication.RabbitMQ.Publisher;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Scattered.Shared.Communication.RabbitMQ;

public static class RabbitMQDependencyInjection
{
    public static void AddRabbitMQ(this IServiceCollection serviceCollection,
        Func<IServiceProvider, Task<RabbitMQCredentials>> rabbitMqCredentialsFactory,
        Func<IServiceProvider, Task<string>> rabbitMqHostName,
        IConfiguration configuration, string name)
    {
        serviceCollection.AddRabbitMQ(configuration);
        serviceCollection.PostConfigure<RabbitMQSettings>(x =>
        {
            ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            x.SetCredentials(rabbitMqCredentialsFactory.Invoke(serviceProvider).Result);
            x.SetHostName(rabbitMqHostName.Invoke(serviceProvider).Result);
        });

        serviceCollection.AddHealthChecks()
            // HealthChecks.Rabbitmq 8: la conexión se entrega por sus opciones (antes, una Func<IServiceProvider, IConnection>).
            .AddRabbitMQ((servicios, opciones) => opciones.Connection = AddRabbitMqHealthCheck(servicios),
                name: name, failureStatus: HealthStatus.Unhealthy);
    }

    private static IConnection AddRabbitMqHealthCheck(IServiceProvider serviceProvider)
    {
        RabbitMQSettings settings = serviceProvider.GetRequiredService<IOptions<RabbitMQSettings>>().Value;
        ConnectionFactory factory = new ConnectionFactory();
        factory.UserName = settings.Credentials?.username;
        factory.Password = settings.Credentials?.password;
        factory.VirtualHost = "/";
        factory.HostName = settings.Hostname;
        factory.Port = AmqpTcpEndpoint.UseDefaultPort;
        return factory.CreateConnection();
    }

    /// <summary>
    /// this method is used when the credentials are inside the configuration. not recommended.
    /// </summary>
    public static void AddRabbitMQ(this IServiceCollection serviceCollection, IConfiguration configuration)
    {
        serviceCollection.Configure<RabbitMQSettings>(configuration.GetSection("Bus:RabbitMQ"));
    }

    public static void AddConsumerHandlers(this IServiceCollection serviceCollection,
        IEnumerable<IMessageHandler> handlers)
    {
        serviceCollection.AddSingleton<IMessageHandlerRegistry>(new MessageHandlerRegistry(handlers));
        serviceCollection.TryAddSingleton<IInbox, InMemoryInbox>();   // por defecto; AddMongoInbox lo reemplaza
        serviceCollection.AddSingleton<IHandleMessage, HandleMessage>();
    }

    /// <summary>
    /// Los handlers registrados, resueltos del contenedor REAL cuando arranca el servicio, dentro de un scope que vive lo que
    /// vive el servicio: el registro los crea una vez (como antes), y algunos handlers de Scattered dependen de servicios
    /// scoped. Deuda conocida: esos servicios scoped viven tanto como el proceso (dependencia cautiva, ya existía).
    /// Los handlers nuevos abren su propio scope por mensaje.
    /// </summary>
    public static void AddConsumerHandlers(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddSingleton<IMessageHandlerRegistry>(sp =>
            new MessageHandlerRegistry(sp.CreateScope().ServiceProvider.GetServices<IMessageHandler>().ToList()));
        serviceCollection.TryAddSingleton<IInbox, InMemoryInbox>();   // por defecto; AddMongoInbox lo reemplaza
        serviceCollection.AddSingleton<IHandleMessage, HandleMessage>();
    }

    public static void AddRabbitMqConsumer<TMessage>(this IServiceCollection serviceCollection)
    {
        serviceCollection.AddConsumer<TMessage>();
        serviceCollection.AddSingleton<IMessageConsumer<TMessage>, RabbitMQMessageConsumer<TMessage>>();
    }

    public static void AddRabbitMQPublisher<TMessage>(this IServiceCollection serviceCollection)
        where TMessage : IMessage
    {
        serviceCollection.AddPublisher<TMessage>();
        serviceCollection.AddSingleton<IExternalMessagePublisher<TMessage>, RabbitMQMessagePublisher<TMessage>>();
    }
}