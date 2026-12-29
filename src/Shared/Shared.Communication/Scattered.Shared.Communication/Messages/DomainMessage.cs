namespace Scattered.Shared.Communication.Messages;

public record DomainMessage : IMessage
{
    public string MessageIdentifier { get; }
    public string Name { get; }

    /// <summary>Sobre v2 (opcional): la versión del contenido (<see cref="ContractVersionAttribute"/>). Sin valor = 1.</summary>
    public int? Version { get; init; }

    public DomainMessage(string messageIdentifier, string name)
    {
        MessageIdentifier = messageIdentifier;
        Name = name;
    }
}

public record DomainMessage<T> : DomainMessage
{
    public T Content { get; }
    public Metadata Metadata { get; }

    public DomainMessage(string messageIdentifier, string name, T content, Metadata metadata)
        : base(messageIdentifier, name)
    {
        Content = content;
        Metadata = metadata;
    }
}