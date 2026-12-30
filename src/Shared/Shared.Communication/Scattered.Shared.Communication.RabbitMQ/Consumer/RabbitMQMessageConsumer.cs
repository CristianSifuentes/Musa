using Scattered.Shared.Communication.Consumer;
using Scattered.Shared.Communication.Consumer.Handler;
using Scattered.Shared.Communication.Messages;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using ISerializer = Scattered.Shared.Serialization.ISerializer;

namespace Scattered.Shared.Communication.RabbitMQ.Consumer;

public class RabbitMQMessageConsumer<TMessage> : IMessageConsumer<TMessage>
{
    private readonly ISerializer _serializer;
    private readonly RabbitMQSettings _settings;
    private readonly ConnectionFactory _connectionFactory;
    private readonly IHandleMessage _handleMessage;


    public RabbitMQMessageConsumer(ISerializer serializer, IOptions<RabbitMQSettings> settings, IHandleMessage handleMessage)
    {
        _settings = settings.Value;
        _serializer = serializer;
        _handleMessage = handleMessage;
        _connectionFactory = new ConnectionFactory()
        {
            HostName = _settings.Hostname,
            Password = _settings.Credentials!.password,
            UserName = _settings.Credentials.username,
            // Sin recuperación automática: recuperaba la conexión y el MISMO canal con etiquetas de entrega nuevas, y el ack de
            // un mensaje en curso usaba la vieja (406 «unknown delivery tag»): el broker cerraba el canal para siempre y la cola
            // se quedaba sin consumer (sales-copies, hallazgo de la estación 8). Ahora un canal cerrado termina Consume y
            // ConsumerHostedService abre conexión y canal nuevos tras 5 s.
            AutomaticRecoveryEnabled = false
        };
    }

    public Task StartAsync(CancellationToken cancelToken = default)
    {
        return Task.Run(async () => await Consume(cancelToken), cancelToken);
    }

    /// <summary>
    /// Abre UNA conexión y UN canal, consume de la cola y se queda escuchando hasta que lo cancelen; entonces los cierra.
    ///
    /// Antes volvía en cuanto llamaba a BasicConsume (Task.CompletedTask) sin cerrar nada, y ConsumerHostedService, que lo
    /// llama en un bucle «mientras no me cancelen», abría otra conexión en cada vuelta, a toda velocidad: un consumer llegó a
    /// 827 conexiones abiertas en RabbitMQ y los consumers morían con OutOfMemoryException. Esperar la cancelación aquí cierra
    /// el bucle (#5 del original) y los using ya no molestan al BasicAck (#6): el canal vive mientras dura el consumo.
    /// </summary>
    private async Task Consume(CancellationToken cancelToken)
    {
        using IConnection connection = _connectionFactory.CreateConnection();
        using IModel channel = connection.CreateModel();
        RabbitMQMessageReceiver receiver = new RabbitMQMessageReceiver(channel, _serializer, _handleMessage);
        string queue = GetCorrectQueue();

        var cerrado = new TaskCompletionSource<ShutdownEventArgs>(TaskCreationOptions.RunContinuationsAsynchronously);
        channel.ModelShutdown += (_, motivo) => cerrado.TrySetResult(motivo);
        connection.ConnectionShutdown += (_, motivo) => cerrado.TrySetResult(motivo);

        channel.BasicConsume(queue, false, receiver);
        Task cancelado = Task.Delay(Timeout.Infinite, cancelToken);
        if (await Task.WhenAny(cancelado, cerrado.Task) == cancelado)
            return;   // cancelado: al salir, los using cierran el canal y la conexión

        ShutdownEventArgs m = await cerrado.Task;
        Console.Error.WriteLine($"[mensajería] la cola {queue} perdió su canal ({m.ReplyCode} {m.ReplyText}); se abre uno nuevo");
        throw new IOException($"Canal de {queue} cerrado: {m.ReplyCode} {m.ReplyText}");   // ConsumerHostedService reconecta
    }

    private string GetCorrectQueue()
    {
        return (typeof(TMessage) == typeof(IntegrationMessage)
                   ? _settings.Consumer?.IntegrationQueue
                   : _settings.Consumer?.DomainQueue)
               ?? throw new ArgumentException("please configure the queues on the appsettings");
    }
}