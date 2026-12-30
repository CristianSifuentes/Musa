using Scattered.Shared.Communication.Messages;

namespace Scattered.Shared.Communication.Publisher;

/// <summary>Publicar en un exchange elegido por llamada (un proceso con dos contextos, D20).</summary>
public interface IExchangePublisher<in TMessage>
{
    Task PublishTo(string exchange, TMessage message, string? routingKey = null, CancellationToken cancellationToken = default);
}

public interface IExternalMessagePublisher<in TMessage>
    where TMessage : IMessage
{
    Task Publish(TMessage message, string? routingKey = null, CancellationToken cancellationToken = default);
    Task PublishMany(IEnumerable<TMessage> messages, string? routingKey = null, CancellationToken cancellationToken = default);
}