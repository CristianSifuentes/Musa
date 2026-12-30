namespace Scattered.Shared.EventSourcing;

/// <summary>
/// El mensaje que anuncia un evento, guardado DENTRO del documento del evento (D21, paso 3.4b). El Mongo de hoy no tiene
/// transacciones, pero escribe un documento de forma atómica: el evento y su mensaje se guardan juntos o ninguno. El
/// relevo del outbox publica los que tienen PublishedUtc vacío. Los eventos anteriores al paso 3.4b no tienen Outbox (ya
/// se publicaron en su momento) y el relevo los ignora.
/// Es la misma forma que OutboxMessage de Shared.Communication; aquí se repite para no acoplar el event store a la mensajería.
/// </summary>
public sealed class OutboxEntry
{
    public string Id { get; set; } = null!;
    public string MessageType { get; set; } = null!;
    public string Payload { get; set; } = null!;
    public string? RoutingKey { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? PublishedUtc { get; set; }
    public int Attempts { get; set; }
}
