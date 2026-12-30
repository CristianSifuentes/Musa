namespace Musa.Contracts.Sales;

// Eventos de integración del contexto Sales (anexo de contratos). Exchange «musa.sales», clave «<Name>.v<Version>».
// Sin datos de pago (D13). Status viaja con los estados de Scattered (D14).

public record DeliveryAddress(string Street, string City, string Country);
public record OrderLine(int OrderLineId, int ProductId, int Quantity, decimal UnitPrice);

public record OrderCreated(int OrderId, int CustomerId, int? BranchId, int? EmployeeId, DateTime OrderDate, string Status,
    decimal Total, string? Notes, DeliveryAddress? Delivery, List<OrderLine> Lines);

public record OrderPaid(int OrderId, DateTime OccurredOn);
public record OrderCompleted(int OrderId, DateTime OccurredOn);
public record OrderDispatched(int OrderId, DateTime OccurredOn, string TrackingNumber);
public record OrderCancelled(int OrderId, DateTime OccurredOn, string Reason);
public record OrderFailed(int OrderId, DateTime OccurredOn, string Reason);
