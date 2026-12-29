namespace Scattered.Services.Orders.Dto;

/// <summary><c>PaymentInformation</c> se conserva en el contrato para no romper a quien lo lee, pero siempre llega <c>null</c> (D13).</summary>
public record OrderResponse(Guid OrderId, string orderStatus, DeliveryDetails DeliveryDetails, PaymentInformation? PaymentInformation,
    List<ProductQuantityName> Products);

public record ProductQuantityName(int ProductId, int Quantity, string Name);

/// <summary>What getorderstatus returns: only the status, never the delivery or payment details of the order.</summary>
public record OrderStatusResponse(Guid OrderId, string OrderStatus);