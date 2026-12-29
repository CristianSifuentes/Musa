namespace Scattered.Shared.Communication.Messages;

public record Metadata
{
    public string CorrelationId { get; }
    public DateTime CreatedUtc { get; }

    /// <summary>
    /// Sobre v2 (opcional): la traza W3C de quien publicó, para seguir una petición de punta a punta aunque cruce RabbitMQ
    /// (D12). Un mensaje viejo no la trae y llega como <c>null</c>; un consumer viejo la ignora.
    /// </summary>
    public string? Traceparent { get; }

    public Metadata(string correlationId, DateTime createdUtc, string? traceparent = null)
    {
        CorrelationId = correlationId;
        CreatedUtc = createdUtc;
        Traceparent = traceparent;
    }
}