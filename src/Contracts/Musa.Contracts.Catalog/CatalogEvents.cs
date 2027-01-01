namespace Musa.Contracts.Catalog;

// Eventos de integración del contexto Catalog (anexo de contratos, firmado el 29/12/2026). Se publican en el exchange
// «musa.catalog» con la clave «<Name>.v<Version>». Agregar un campo opcional es compatible; cualquier otro cambio es una
// versión nueva (D10). Nombres en inglés (D19).

public record ProductCreated(int ProductId, string ProductCode, string Name, int CategoryId, decimal Price, int Stock,
    string? Description, bool IsActive);

/// <summary>Solo los detalles: el precio cambia únicamente por PriceChanged y el stock por StockChanged.</summary>
public record ProductUpdated(int ProductId, string ProductCode, string Name, int CategoryId, string? Description);

public record PriceChanged(int ProductId, decimal OldPrice, decimal NewPrice);

/// <summary>Reason: Reservation, Release o Adjustment. OrderId solo en reservas y liberaciones.</summary>
public record StockChanged(int ProductId, int OldStock, int NewStock, string Reason, int? OrderId);

public record ProductRetired(int ProductId);
/// <summary>D28: un producto retirado vuelve a la venta. Sales lo necesita para volver a aceptarlo.</summary>
public record ProductReactivated(int ProductId);

public record CategoryCreated(int CategoryId, string Name, string? Description);
public record CategoryUpdated(int CategoryId, string Name, string? Description);
/// <summary>D28: una categoría no se borra; se retira y se puede reactivar.</summary>
public record CategoryRetired(int CategoryId);
public record CategoryReactivated(int CategoryId);

/// <summary>
/// La reserva venció antes de confirmarse y ya no hay stock para rehacerla (anexo, agregado el 29/12/2026): Sales mueve el
/// pedido a Failed.
/// </summary>
public record ReservationLost(int OrderId, List<int> ProductIds, DateTime OccurredOn);

/// <summary>
/// La ficha completa de un producto después de un cambio (D57), para quien enseña el catálogo (Catalog.Api.Read). Version la
/// pone SQL Server y solo crece: quien recibe aplica la ficha solo si es mayor que la que tiene, así que el orden de llegada y
/// las repeticiones no importan.
/// </summary>
public record ProductSnapshot(int ProductId, string ProductCode, string Name, int CategoryId, string CategoryName, decimal Price,
    int Stock, string? Description, bool IsActive, long Version);
