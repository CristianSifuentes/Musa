using System.Text.RegularExpressions;
using Newtonsoft.Json.Serialization;

namespace Musa.Shared.Serialization;

/// <summary>
/// El proyecto se llamó Scattered hasta el 30/12/2026. Los mensajes que ya estaban en RabbitMQ, en un outbox o en un event
/// store guardan el nombre de tipo .NET de entonces (cabecera Type, MessageType, «$type» de Newtonsoft):
/// «Scattered.Shared.Communication.Messages.IntegrationMessage`1[[…]], Scattered.Shared.Communication». Aquí se resuelven
/// con el nombre actual, de modo que el cambio de nombre no deja ningún mensaje sin leer. Los mensajes capturados de
/// src/Tests/Contracts conservan a propósito los nombres viejos y lo comprueban en cada build.
/// </summary>
public static class NombresDeTipo
{
    private static readonly Regex Viejo = new(@"\bScattered\.", RegexOptions.Compiled);

    /// <summary>El nombre con los espacios de nombres y ensamblados de antes del cambio pasados a Musa.</summary>
    public static string Migrar(string nombre) => Viejo.Replace(nombre, "Musa.");

    /// <summary>Type.GetType que también acepta los nombres de antes del cambio. Null si no existe con ninguno.</summary>
    public static Type? Resolver(string? nombre)
    {
        if (string.IsNullOrEmpty(nombre)) return null;
        return Type.GetType(nombre, throwOnError: false) ?? Type.GetType(Migrar(nombre), throwOnError: false);
    }

    /// <summary>Como Resolver, pero lanza si el tipo no existe con ninguno de los dos nombres.</summary>
    public static Type ResolverOLanzar(string nombre) =>
        Resolver(nombre) ?? throw new TypeLoadException($"No existe el tipo «{nombre}» (ni como «{Migrar(nombre)}»)");
}

/// <summary>Binder de Newtonsoft para «$type»: primero el nombre tal cual; si no existe, el de después del cambio.</summary>
public class BinderCompatible : DefaultSerializationBinder
{
    public override Type BindToType(string? assemblyName, string typeName)
    {
        try
        {
            return base.BindToType(assemblyName, typeName);
        }
        catch (Exception) when (assemblyName?.StartsWith("Scattered.") == true || typeName.Contains("Scattered."))
        {
            return base.BindToType(assemblyName is null ? null : NombresDeTipo.Migrar(assemblyName), NombresDeTipo.Migrar(typeName));
        }
    }
}
