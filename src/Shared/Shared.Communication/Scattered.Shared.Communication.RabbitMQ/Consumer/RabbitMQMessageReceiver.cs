using Scattered.Shared.Communication.Consumer.Handler;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Serialization;
using RabbitMQ.Client;

namespace Scattered.Shared.Communication.RabbitMQ.Consumer;

public class RabbitMQMessageReceiver : DefaultBasicConsumer
{
    private readonly IModel _channel;
    private readonly ISerializer _serializer;
    private byte[]? MessageBody { get; set; }
    private Type? MessageType { get; set; }
    private ulong DeliveryTag { get; set; }
    private readonly IHandleMessage _handleMessage;

    /// <param name="primeraEspera">Espera antes del segundo intento (luego se duplica). 1 s por defecto; las pruebas la acortan.</param>
    public RabbitMQMessageReceiver(IModel channel, ISerializer serializer, IHandleMessage handleMessage, TimeSpan? primeraEspera = null)
    {
        _primeraEspera = primeraEspera ?? TimeSpan.FromSeconds(1);
        _channel = channel;
        _serializer = serializer;
        _handleMessage = handleMessage;
    }

    /// <summary>
    /// Reintentos antes de la cola de muertos (spec, sección 7; paso 3.5): 5 intentos con espera creciente (1, 2, 4 y 8 s) y
    /// luego BasicReject sin reencolar, que la política DLX de la cola manda a su «.dead-letter». Antes un mensaje que fallaba
    /// volvía a la cola y se reintentaba para siempre, sin espera, bloqueando a los que venían detrás.
    /// </summary>
    public const int Intentos = 5;
    private readonly TimeSpan _primeraEspera;

    public override void HandleBasicDeliver(string consumerTag, ulong deliveryTag, bool redelivered, string exchange,
        string routingKey, IBasicProperties properties, ReadOnlyMemory<byte> body)
    {
        DeliveryTag = deliveryTag; // Used to delete the message from rabbitMQ
        MessageBody = body.ToArray();
        MessageType = string.IsNullOrEmpty(properties.Type) ? null : Type.GetType(properties.Type, throwOnError: false);

        // #5 not ideal solution, but seems that this HandleBasicDeliver needs to be like this as its not async
        var t = Task.Run(() => HandleMessage(properties.Type));
        t.Wait();
    }

    private async Task HandleMessage(string? tipoDeclarado)
    {
        // Un mensaje que no se puede leer (tipo desconocido, otra versión, JSON roto) va DIRECTO a la cola de muertos:
        // reintentar no lo arregla, y bloquearía la cola (mensaje «veneno»).
        IMessage? message = null;
        try
        {
            if (MessageType != null && MessageBody != null)
                message = _serializer.DeserializeObject(MessageBody, MessageType) as IMessage;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[mensajería] no se pudo leer el mensaje ({ex.GetType().Name}: {ex.Message})");
        }
        if (message == null)
        {
            Console.Error.WriteLine($"[mensajería] mensaje ilegible (Type «{tipoDeclarado}»): a la cola de muertos sin reintentos");
            Confirmar(() => _channel.BasicReject(DeliveryTag, requeue: false), "rechazar");
            return;
        }

        TimeSpan espera = _primeraEspera;
        for (int intento = 1; ; intento++)
        {
            try
            {
                await _handleMessage.Handle(message, CancellationToken.None);
            }
            catch (Exception ex)
            {
                Exception causa = ex is System.Reflection.TargetInvocationException { InnerException: { } interna } ? interna : ex;
                if (intento >= Intentos)
                {
                    Console.Error.WriteLine($"[mensajería] {causa.GetType().Name} en el intento {intento} de {Intentos}: a la cola de muertos ({causa.Message})");
                    Confirmar(() => _channel.BasicReject(DeliveryTag, requeue: false), "rechazar");
                    return;
                }
                Console.Error.WriteLine($"[mensajería] {causa.GetType().Name} en el intento {intento} de {Intentos}; reintento en {espera.TotalSeconds:0} s ({causa.Message})");
                await Task.Delay(espera);
                espera *= 2;
                continue;
            }
            // El ack va FUERA del try del handler: si falla, el handler funcionó y no se repite (antes, una falla del ack se
            // tomaba por una del handler y se reintentaba 5 veces sobre un canal ya cerrado).
            Confirmar(() => _channel.BasicAck(DeliveryTag, false), "confirmar");
            return;
        }
    }

    /// <summary>
    /// Ack o reject tolerante a un canal cerrado (broker reiniciado, 406 «unknown delivery tag»): no se puede confirmar en un
    /// canal muerto, y no hace falta. El mensaje sigue sin confirmar en RabbitMQ, que lo vuelve a entregar al consumer que se
    /// reconecte; el inbox evita el doble efecto. El consumer detecta el canal cerrado y abre uno nuevo.
    /// </summary>
    private static void Confirmar(Action accion, string que)
    {
        try { accion(); }
        catch (global::RabbitMQ.Client.Exceptions.OperationInterruptedException ex)
        {
            Console.Error.WriteLine($"[mensajería] no se pudo {que}: el canal se cerró ({ex.Message}). RabbitMQ lo volverá a entregar.");
        }
    }
}