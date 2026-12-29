using System.Diagnostics;

namespace Scattered.Shared.Communication.Messages;

/// <summary>Arma la metadata de un mensaje que se publica: la que mandó quien llama, completada con la traza actual.</summary>
public static class MetadataFactory
{
    public static Metadata ForPublish(Metadata? metadata)
    {
        string? traza = metadata?.Traceparent ?? TraceparentActual();
        return metadata is null
            ? new Metadata(Guid.NewGuid().ToString(), DateTime.UtcNow, traza)
            : new Metadata(metadata.CorrelationId, metadata.CreatedUtc, traza);
    }

    /// <summary>El <c>traceparent</c> W3C de la actividad en curso, o null si no hay ninguna.</summary>
    public static string? TraceparentActual() =>
        Activity.Current is { IdFormat: ActivityIdFormat.W3C } actividad ? actividad.Id : null;
}
