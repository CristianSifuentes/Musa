using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Musa.Shared.Communication.Messages;
using Musa.Shared.Serialization;
using Xunit;

namespace Musa.Tests.Contracts;

/// <summary>
/// Paso 3.2 · Pruebas de contrato (reglas de versión del anexo de contratos, D10). Cada archivo de <c>Ejemplos/</c> es un
/// mensaje REAL capturado de RabbitMQ: su cuerpo y su cabecera <c>Type</c>, que los consumers usan para saber a qué clase
/// deserializar. Si alguien cambia un contrato sin versionarlo, estas pruebas fallan en el CI antes de llegar a RabbitMQ:
///   - renombrar la clase o su namespace  → la cabecera Type ya no resuelve;
///   - quitar o renombrar un campo         → un campo grabado desaparece al leer y volver a escribir;
///   - cambiar el tipo de un campo         → el ejemplo ya no se deserializa, o cambia su valor.
/// Agregar un campo opcional sí está permitido (regla 1): los ejemplos viejos lo traen vacío y siguen pasando.
/// Un contrato nuevo se protege agregando su ejemplo capturado a Ejemplos/.
/// </summary>
public class TestContratos
{
    private static readonly string Carpeta = Path.Combine(AppContext.BaseDirectory, "Ejemplos");

    public record Ejemplo(string Contrato, string Origen, string Type, string Nota, JObject Cuerpo);

    public static IEnumerable<object[]> Ejemplos() =>
        Directory.GetFiles(Carpeta, "*.json").OrderBy(f => f).Select(f => new object[] { Path.GetFileNameWithoutExtension(f) });

    private static Ejemplo Leer(string nombre)
    {
        JObject archivo = JObject.Parse(File.ReadAllText(Path.Combine(Carpeta, nombre + ".json")));
        return new Ejemplo((string)archivo["contrato"]!, (string)archivo["origen"]!, (string)archivo["type"]!,
            (string)archivo["nota"]!, (JObject)archivo["cuerpo"]!);
    }

    [Fact]
    public void R_contratos_hay_ejemplos_grabados()
    {
        // Sin ejemplos, las pruebas de abajo no prueban nada (el error que el 29/12/2026 dio 89/89 con la base caída).
        Assert.True(Ejemplos().Count() >= 7, $"Se esperaban al menos 7 ejemplos en {Carpeta}");
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void R_contratos_la_cabecera_type_resuelve_a_una_clase(string nombre)
    {
        Ejemplo ejemplo = Leer(nombre);

        Type? tipo = Musa.Shared.Serialization.NombresDeTipo.Resolver(ejemplo.Type);

        Assert.True(tipo is not null, $"{nombre}: la cabecera Type ya no resuelve: «{ejemplo.Type}». ¿Se renombró la clase o su namespace?");
        Assert.True(typeof(IMessage).IsAssignableFrom(tipo), $"{nombre}: {tipo} no es un mensaje");
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void R_contratos_el_ejemplo_se_lee_con_el_tipo_actual(string nombre)
    {
        Ejemplo ejemplo = Leer(nombre);
        Type tipo = Musa.Shared.Serialization.NombresDeTipo.ResolverOLanzar(ejemplo.Type);

        object? leido = new Serializer().DeserializeObject(Encoding.UTF8.GetBytes(ejemplo.Cuerpo.ToString()), tipo);

        IMessage mensaje = Assert.IsAssignableFrom<IMessage>(leido);
        Assert.Equal((string)ejemplo.Cuerpo["MessageIdentifier"]!, mensaje switch
        {
            IntegrationMessage i => i.MessageIdentifier,
            DomainMessage d => d.MessageIdentifier,
            _ => null
        });
        Assert.NotNull(tipo.GetProperty("Content")!.GetValue(leido));
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void R_contratos_ningun_campo_grabado_se_pierde(string nombre)
    {
        Ejemplo ejemplo = Leer(nombre);
        Type tipo = Musa.Shared.Serialization.NombresDeTipo.ResolverOLanzar(ejemplo.Type);
        object leido = new Serializer().DeserializeObject(Encoding.UTF8.GetBytes(ejemplo.Cuerpo.ToString()), tipo)!;

        JObject reescrito = JObject.FromObject(leido);
        var faltan = Rutas(ejemplo.Cuerpo).Except(Rutas(reescrito)).ToList();

        Assert.True(faltan.Count == 0,
            $"{nombre}: estos campos grabados ya no existen en el contrato: {string.Join(", ", faltan)}. " +
            "Quitar o renombrar un campo exige una versión nueva (D10).");
    }

    /// <summary>Todas las rutas de campos de un JSON (los elementos de un arreglo se resumen como <c>[]</c>).</summary>
    private static HashSet<string> Rutas(JToken token, string prefijo = "")
    {
        var rutas = new HashSet<string>();
        switch (token)
        {
            case JObject objeto:
                foreach (JProperty p in objeto.Properties())
                {
                    string ruta = prefijo.Length == 0 ? p.Name : $"{prefijo}.{p.Name}";
                    rutas.Add(ruta);
                    rutas.UnionWith(Rutas(p.Value, ruta));
                }
                break;
            case JArray arreglo:
                foreach (JToken elemento in arreglo) rutas.UnionWith(Rutas(elemento, prefijo + "[]"));
                break;
        }
        return rutas;
    }
}
