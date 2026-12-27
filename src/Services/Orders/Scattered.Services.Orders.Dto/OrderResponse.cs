namespace Scattered.Services.Orders.Dto;

public record OrderResponse(Guid OrderId, string orderStatus, DeliveryDetails DeliveryDetails, PaymentInformation PaymentInformation,
    List<ProductQuantityName> Products);

public record ProductQuantityName(int ProductId, int Quantity, string Name);

/// <summary>What getorderstatus returns: only the status, never the delivery or payment details of the order.</summary>
public record OrderStatusResponse(Guid OrderId, string OrderStatus);