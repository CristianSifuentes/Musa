using System.Reflection;

namespace Scattered.Shared.Communication.Messages;

/// <summary>
/// La versión del contrato de un mensaje (anexo de contratos, reglas de versión; D10). Va en el tipo del contenido:
/// <c>[ContractVersion(2)] public record OrderCreated(...)</c>. Sin el atributo, el mensaje es versión 1.
/// Agregar un campo opcional NO cambia la versión; cualquier otro cambio crea una versión nueva.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
public sealed class ContractVersionAttribute(int version) : Attribute
{
    public int Version { get; } = version >= 1 ? version : throw new ArgumentOutOfRangeException(nameof(version));

    /// <summary>La versión declarada por un tipo de contenido, o 1 si no declara ninguna.</summary>
    public static int Of(Type contentType) => contentType.GetCustomAttribute<ContractVersionAttribute>()?.Version ?? 1;
}
