using System.Collections.Concurrent;

namespace Scattered.Shared.Communication.Consumer.Inbox;

/// <summary>
/// Inbox (D6, paso 3.3): recuerda qué mensajes ya procesó cada consumer, para que una reentrega de RabbitMQ (que entrega
/// «al menos una vez») no repita el efecto. La clave es el <c>MessageIdentifier</c> del sobre.
///
/// Orden: PRIMERO el efecto del handler, DESPUÉS la marca. Sin transacciones (el Mongo de hoy es un servidor suelto, D21),
/// si el consumer cae entre los dos pasos el efecto puede repetirse UNA vez al reintentar; el orden contrario perdería el
/// mensaje. Por eso el efecto de un handler tiene que ser idempotente (un upsert, no un incremento). La garantía completa
/// llega con SQL Server, donde efecto y marca caben en una transacción.
/// </summary>
public interface IInbox
{
    Task<bool> AlreadyProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default);
    Task MarkProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default);
}

/// <summary>
/// Inbox en memoria del proceso: el que se usa si el servicio no registra otro. Evita duplicados mientras el proceso vive,
/// pero se olvida al reiniciar: sirve para consumers sin efectos que guardar (Subscriptions.Consumer hoy solo escribe
/// en consola). Un consumer que escribe en una base usa el inbox de esa base (AddMongoInbox).
/// </summary>
public sealed class InMemoryInbox : IInbox
{
    private readonly ConcurrentDictionary<string, DateTime> _vistos = new();

    public Task<bool> AlreadyProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default) =>
        Task.FromResult(_vistos.ContainsKey(Clave(consumer, messageIdentifier)));

    public Task MarkProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default)
    {
        _vistos[Clave(consumer, messageIdentifier)] = DateTime.UtcNow;
        return Task.CompletedTask;
    }

    private static string Clave(string consumer, string messageIdentifier) => $"{consumer}:{messageIdentifier}";
}
