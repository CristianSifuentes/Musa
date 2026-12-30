using System.Text.RegularExpressions;
using Musa.Shared.EventSourcing;

namespace Musa.Services.Sales.Domain;

// Dominio de Sales (paso 6.2): reglas PURAS, sin base de datos, sin RabbitMQ y sin HTTP (estación 6, sección 1).

public record Entrega(string Street, string City, string Country);
public record LineaPedida(int ProductId, int Quantity);
public record Linea(int OrderLineId, int ProductId, int Quantity, decimal UnitPrice);

/// <summary>Lo que llega para crear un pedido. No trae total ni precios: los pone Sales (D16) con la foto de Catalog.</summary>
public record NuevoPedido(int CustomerId, int? BranchId, int? EmployeeId, Entrega? Delivery, List<LineaPedida> Lines, string? Notes);

/// <summary>Estados de Musa (D14). Cancelled y Failed son finales.</summary>
public static class Estado
{
    public const string Created = "Created", Paid = "Paid", Dispatched = "Dispatched", Completed = "Completed",
        Cancelled = "Cancelled", Failed = "Failed";
}

/// <summary>Los filtros de la lista de pedidos (D30). Los días son UTC, como OrderDate, y los dos extremos entran.</summary>
public record FiltroDePedidos(string? Status, DateOnly? From, DateOnly? To)
{
    public Dictionary<string, string[]> Validar()
    {
        var e = new Dictionary<string, string[]>();
        if (Status is not null && !ReglasDePedido.Transiciones.ContainsKey(Status))
            e["Status"] = [$"El estado es uno de: {string.Join(", ", ReglasDePedido.Transiciones.Keys)}."];
        if (From > To) e["From"] = ["La fecha inicial no puede ser posterior a la final."];
        return e;
    }
}

public static class ReglasDePedido
{
    public const int LargoNotas = 1000;

    /// <summary>
    /// R-mostrador-o-en-linea (D15): sucursal y empleado, los dos o ninguno; sin sucursal (en línea), dirección completa;
    /// una dirección, si viene, completa. Y las líneas: al menos una, cantidad &gt; 0, un producto una sola vez.
    /// </summary>
    public static Dictionary<string, string[]> Validar(NuevoPedido p)
    {
        var e = new Dictionary<string, string[]>();
        if (p.CustomerId <= 0) e["CustomerId"] = ["El cliente es obligatorio."];
        if (p.BranchId.HasValue != p.EmployeeId.HasValue)
            e["BranchId"] = ["Un pedido de mostrador lleva sucursal Y empleado; uno en línea, ninguno de los dos."];
        bool direccionCompleta = p.Delivery is { } d && !string.IsNullOrWhiteSpace(d.Street) && !string.IsNullOrWhiteSpace(d.City)
                                 && !string.IsNullOrWhiteSpace(d.Country);
        if (p.Delivery is not null && !direccionCompleta) e["Delivery"] = ["La dirección de envío va completa: calle, ciudad y país."];
        else if (p.BranchId is null && !direccionCompleta) e["Delivery"] = ["Un pedido en línea lleva la dirección de envío completa."];
        if (p.Lines is null || p.Lines.Count == 0) e["Lines"] = ["Un pedido tiene al menos una línea."];
        else
        {
            if (p.Lines.Any(l => l.Quantity <= 0)) e["Lines.Quantity"] = ["La cantidad de cada línea es mayor que 0."];
            if (p.Lines.GroupBy(l => l.ProductId).Any(g => g.Count() > 1)) e["Lines.ProductId"] = ["Un producto aparece una sola vez por pedido."];
        }
        if (p.Notes is { Length: > LargoNotas }) e["Notes"] = [$"Las notas tienen como máximo {LargoNotas} caracteres."];
        return e;
    }

    /// <summary>R-total-suma-lineas (D16): el total de un pedido nuevo es la suma de sus líneas; nunca lo manda el cliente.</summary>
    public static decimal Total(IEnumerable<Linea> lineas) => lineas.Sum(l => l.Quantity * l.UnitPrice);

    /// <summary>
    /// A-idempotency-key-24h: una clave vale 24 h. Después, la misma clave crea un pedido nuevo.
    /// </summary>
    public static bool ClaveVigente(DateTime creadaUtc, DateTime ahoraUtc) => ahoraUtc - creadaUtc < TimeSpan.FromHours(24);

    /// <summary>R-estados-en-orden (D14, spec §4): la tabla de transiciones. Lo que no está aquí, es 409.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Transiciones = new Dictionary<string, string[]>
    {
        [Estado.Created] = [Estado.Paid, Estado.Cancelled, Estado.Failed],
        [Estado.Paid] = [Estado.Dispatched, Estado.Cancelled],
        [Estado.Dispatched] = [Estado.Completed],
        [Estado.Completed] = [], [Estado.Cancelled] = [], [Estado.Failed] = []
    };

    public static bool PuedePasar(string desde, string hacia) => Transiciones.TryGetValue(desde, out var a) && a.Contains(hacia);
}

/// <summary>
/// A-tarjeta-en-notas (D13): Sales no guarda tarjetas. Un número de 13 a 19 dígitos (con espacios o guiones) que pasa
/// el algoritmo de Luhn se reemplaza antes de guardar. Así una tarjeta escrita en Notes nunca llega al event store.
/// </summary>
public static partial class Tarjetas
{
    public const string Reemplazo = "[tarjeta eliminada]";

    [GeneratedRegex(@"(?<!\d)(?:\d[ -]?){12,18}\d(?!\d)")]
    private static partial Regex Candidato();

    public static string? Limpiar(string? texto) => texto is null ? null :
        Candidato().Replace(texto, m => Luhn(new string(m.Value.Where(char.IsDigit).ToArray())) ? Reemplazo : m.Value);

    public static bool Luhn(string digitos)
    {
        int suma = 0;
        bool doble = false;
        for (int i = digitos.Length - 1; i >= 0; i--)
        {
            int d = digitos[i] - '0';
            if (doble && (d *= 2) > 9) d -= 9;
            suma += d;
            doble = !doble;
        }
        return digitos.Length >= 13 && suma % 10 == 0;
    }
}

/// <summary>D8: el OrderId entero de Musa y el Guid del event store, con una correspondencia fija de ida y vuelta.</summary>
public static class IdDePedido
{
    private static readonly byte[] Marca = "MUSASALE"u8.ToArray();   // 8 bytes: distingue los Guid de Sales

    public static Guid AGuid(int orderId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(orderId).CopyTo(bytes, 0);
        Marca.CopyTo(bytes, 8);
        return new Guid(bytes);
    }

    public static int AEntero(Guid id)
    {
        byte[] bytes = id.ToByteArray();
        if (!bytes.AsSpan(8).SequenceEqual(Marca)) throw new ArgumentException($"{id} no es un pedido de Sales");
        return BitConverter.ToInt32(bytes, 0);
    }
}

// Eventos INTERNOS del event store de Sales (anexo: «Event store de Sales», v2). No son los contratos de integración.
public record OrderCreated(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, List<Linea> Lines,
    decimal Total, Entrega? Delivery, string? Notes);
public record OrderPaid(DateTime? OccurredOn);
public record OrderDispatched(DateTime? OccurredOn, string? TrackingNumber);
public record OrderCompleted(DateTime? OccurredOn);
public record OrderCancelled(DateTime OccurredOn, string Reason);
public record OrderFailed(DateTime OccurredOn, string Reason);

/// <summary>El pedido de Musa, con event sourcing (D7). El estado se deriva de sus eventos.</summary>
public class Order : Aggregate, IApply<OrderCreated>, IApply<OrderPaid>, IApply<OrderDispatched>, IApply<OrderCompleted>,
    IApply<OrderCancelled>, IApply<OrderFailed>
{
    public int OrderId { get; private set; }
    public int CustomerId { get; private set; }
    public int? BranchId { get; private set; }
    public int? EmployeeId { get; private set; }
    public DateTime OrderDate { get; private set; }
    public string Status { get; private set; } = "";
    public decimal Total { get; private set; }
    public string? Notes { get; private set; }
    public Entrega? Delivery { get; private set; }
    public List<Linea> Lines { get; private set; } = [];
    public string? TrackingNumber { get; private set; }
    /// <summary>El motivo de una cancelación o un fallo.</summary>
    public string? Reason { get; private set; }

    public Order(Guid id) : base(id) { }

    /// <summary>Crea el pedido: total = suma de líneas (D16) y notas sin tarjetas (D13). Valida antes quien llama.</summary>
    public static Order Crear(int orderId, NuevoPedido p, List<Linea> lineas, DateTime ahoraUtc)
    {
        var pedido = new Order(IdDePedido.AGuid(orderId));
        var fecha = new DateTime(ahoraUtc.Ticks - ahoraUtc.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);   // DATETIME2(0)
        pedido.Apply(new OrderCreated(orderId, p.CustomerId, p.BranchId, p.EmployeeId, fecha, lineas, ReglasDePedido.Total(lineas),
            p.Delivery, Tarjetas.Limpiar(p.Notes)));
        return pedido;
    }

    public const int LargoGuia = 50, LargoMotivo = 500;

    // Las transiciones (paso 6.3). Cada una devuelve el error de regla, o null si el evento se aplicó. «409» = transición
    // inválida (R-estados-en-orden); «400» = dato que falta (R-despachar-con-guia).
    public (int Estado, string Error)? Pagar(DateTime ahora) => Pasar(Estado.Paid, () => Apply(new OrderPaid(ahora)));

    public (int Estado, string Error)? Despachar(string? guia, DateTime ahora)
    {
        if (string.IsNullOrWhiteSpace(guia) || guia.Trim().Length > LargoGuia)
            return (400, $"Despachar exige el número de guía (hasta {LargoGuia} caracteres).");
        return Pasar(Estado.Dispatched, () => Apply(new OrderDispatched(ahora, guia.Trim())));
    }

    public (int Estado, string Error)? Completar(DateTime ahora) => Pasar(Estado.Completed, () => Apply(new OrderCompleted(ahora)));

    /// <summary>R-cancelar-antes-de-despacho: solo desde Created o Paid. El stock lo devuelve Catalog con el evento (6.4).</summary>
    public (int Estado, string Error)? Cancelar(string? motivo, DateTime ahora)
    {
        string texto = string.IsNullOrWhiteSpace(motivo) ? "Cancelado por el operador" : Tarjetas.Limpiar(motivo.Trim())!;
        if (texto.Length > LargoMotivo) return (400, $"El motivo tiene como máximo {LargoMotivo} caracteres.");
        return Pasar(Estado.Cancelled, () => Apply(new OrderCancelled(ahora, texto)));
    }

    public (int Estado, string Error)? Fallar(string motivo, DateTime ahora) => Pasar(Estado.Failed, () => Apply(new OrderFailed(ahora, motivo)));

    private (int Estado, string Error)? Pasar(string hacia, Action aplicar)
    {
        if (!ReglasDePedido.PuedePasar(Status, hacia)) return (409, $"El pedido {OrderId} está {Status}: no puede pasar a {hacia}.");
        aplicar();
        return null;
    }

    public void Apply(OrderCreated ev)
    {
        (OrderId, CustomerId, BranchId, EmployeeId, OrderDate) = (ev.OrderId, ev.CustomerId, ev.BranchId, ev.EmployeeId, ev.OrderDate);
        (Lines, Total, Delivery, Notes, Status) = (ev.Lines, ev.Total, ev.Delivery, ev.Notes, Estado.Created);
        ApplyChange(ev);
    }

    public void Apply(OrderPaid ev) { Status = Estado.Paid; ApplyChange(ev); }
    public void Apply(OrderDispatched ev) { Status = Estado.Dispatched; TrackingNumber = ev.TrackingNumber; ApplyChange(ev); }
    public void Apply(OrderCompleted ev) { Status = Estado.Completed; ApplyChange(ev); }
    public void Apply(OrderCancelled ev) { Status = Estado.Cancelled; Reason = ev.Reason; ApplyChange(ev); }
    public void Apply(OrderFailed ev) { Status = Estado.Failed; Reason = ev.Reason; ApplyChange(ev); }
}
