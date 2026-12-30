using System.Text;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.Publisher;
using Scattered.Shared.Serialization;
using Microsoft.Extensions.Options; 
using RabbitMQ.Client;

namespace Scattered.Shared.Communication.RabbitMQ.Publisher;

public class RabbitMQMessagePublisher<TMessage> : IExternalMessagePublisher<TMessage>, IExchangePublisher<TMessage>
    where TMessage : IMessage
{
    private readonly ISerializer _serializer;
    private readonly RabbitMQSettings _settings;
    private readonly ConnectionFactory _connectionFactory;

    /// <summary>
    /// Cuánto se espera la confirmación de RabbitMQ (paso 3.4). Antes se publicaba sin confirmación: si el broker aceptaba la
    /// conexión pero perdía el mensaje, nadie se enteraba, y el outbox lo habría marcado como publicado sin serlo.
    /// </summary>
    private static readonly TimeSpan Confirmacion = TimeSpan.FromSeconds(5);

    public RabbitMQMessagePublisher(ISerializer serializer, IOptions<RabbitMQSettings> settings)
    {
        _settings = settings.Value;
        _serializer = serializer;
        _connectionFactory = new ConnectionFactory()
        {
            HostName = _settings.Hostname,
            Password = _settings.Credentials!.password,
            UserName = _settings.Credentials.username
        };
    }

    public Task Publish(TMessage message, string? routingKey = null, CancellationToken cancellationToken = default)
    {
        using IConnection connection = _connectionFactory.CreateConnection();
        using IModel model = connection.CreateModel();
        model.ConfirmSelect();

        PublishSingle(message, model, routingKey);
        model.WaitForConfirmsOrDie(Confirmacion);   // publisher confirms: sin confirmación del broker no hay «publicado»

        return Task.CompletedTask;
    }

    public Task PublishTo(string exchange, TMessage message, string? routingKey = null, CancellationToken cancellationToken = default)
    {
        using IConnection connection = _connectionFactory.CreateConnection();
        using IModel model = connection.CreateModel();
        model.ConfirmSelect();
        PublishSingle(message, model, routingKey, exchange);
        model.WaitForConfirmsOrDie(Confirmacion);
        return Task.CompletedTask;
    }

    public Task PublishMany(IEnumerable<TMessage> messages, string? routingKey = null, CancellationToken cancellationToken = default)
    {
        using IConnection connection = _connectionFactory.CreateConnection();
        using IModel model = connection.CreateModel();
        model.ConfirmSelect();
        foreach (TMessage message in messages)
        {
            PublishSingle(message, model, routingKey);
        }
        model.WaitForConfirmsOrDie(Confirmacion);

        return Task.CompletedTask;
    }


   
    private void PublishSingle(TMessage message, IModel model, string? routingKey, string? exchange = null)
    {
        var properties = model.CreateBasicProperties();
        properties.Persistent = true; 
        properties.Type = RemoveVersion(message.GetType());

        model.BasicPublish(exchange: exchange ?? GetCorrectExchange(),
            routingKey: routingKey ?? "",
            basicProperties: properties,
            body: _serializer.SerializeObjectToByteArray(message));
    }

    private string GetCorrectExchange()
    {
        return (typeof(TMessage) == typeof(IntegrationMessage) 
            ? _settings.Publisher?.IntegrationExchange 
            : _settings.Publisher?.DomainExchange) 
               ?? throw  new ArgumentException("please configure the Exchanges on the appsettings");
    }

    /// <summary>
    /// there is a limit of 255 characters on the type in RabbitMQ.
    /// in top of that the version will cause issues if it gets updated and the payload contains the old and so on.  
    /// </summary>
    private string RemoveVersion(Type type)
    {
        return RemoveVersionFromQualifiedName(type.AssemblyQualifiedName ?? "", 0);
    }

    private string RemoveVersionFromQualifiedName(string assemblyQualifiedName, int indexStart)
    {
        var stringBuilder = new StringBuilder();
        var indexOfGenericClose = assemblyQualifiedName.IndexOf("]]", indexStart + 1, StringComparison.Ordinal);
        var indexOfVersion = assemblyQualifiedName.IndexOf(", Version", indexStart + 1, StringComparison.Ordinal);

        if (indexOfVersion < 0)
            return assemblyQualifiedName;

        stringBuilder.Append(assemblyQualifiedName.Substring(indexStart, indexOfVersion - indexStart));

        if (indexOfGenericClose > 0)
            stringBuilder.Append(RemoveVersionFromQualifiedName(assemblyQualifiedName, indexOfGenericClose));

        return stringBuilder.ToString();
    }
}