using Scattered.Services.Orders.Dto;

namespace Scattered.Services.Orders.Events;

/// <summary>
/// <c>PaymentInformation</c> solo existe para leer los eventos viejos (v1), que la guardaban en claro. Desde el 29/12/2026
/// se escribe siempre <c>null</c>: los datos de pago no se guardan (D13, regla R-sin-datos-de-pago de la spec).
/// </summary>
public record OrderCreated(DeliveryDetails Delivery, PaymentInformation? PaymentInformation,
    List<ProductQuantity> Products);

public record OrderPaid();

public record OrderDispatched();

public record OrderCompleted();


public enum OrderStatus
{
    Created, 
    Paid,
    Dispatched,
    Completed,
    Failed
}
