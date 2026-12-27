using System.Net;
using Scattered.Services.Orders.Dto;
using Scattered.Services.Orders.Services;
using Microsoft.AspNetCore.Mvc;

namespace Scattered.Services.Orders.Controllers;

[ApiController]
[Route("[controller]")]
public class OrderController
{
    private readonly ICreateOrderService _createOrderService;
    private readonly IGetOrderService _getOrderService;
    private readonly IOrderPaidService _orderPaidService;
    private readonly IOrderDispatchedService _orderDispatchedService;
    private readonly IOrderDeliveredService _orderDeliveredService;


    public OrderController(ICreateOrderService createOrderService,
        IGetOrderService getOrderService, IOrderPaidService orderPaidService,
        IOrderDispatchedService orderDispatchedService, IOrderDeliveredService orderDeliveredService)
    {
        _createOrderService = createOrderService;
        _getOrderService = getOrderService;
        _orderPaidService = orderPaidService;
        _orderDispatchedService = orderDispatchedService;
        _orderDeliveredService = orderDeliveredService;
    }

    [HttpGet("{orderId}")]
    [ProducesResponseType(typeof(ResultDto<OrderResponse>), (int)HttpStatusCode.OK)]
    [ProducesResponseType(typeof(ResultDto<OrderResponse>), (int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetOrder(Guid orderId)
        => await _getOrderService.Execute(orderId)
            .UseSuccessHttpStatusCode(HttpStatusCode.OK)
            .ToActionResult();


    // The location returned by create points here: it used to throw NotImplementedException (500).
    // It returns only the status, so whoever polls it does not get the card details that GetOrder includes.
    [HttpGet("getorderstatus/{orderId}")]
    [ProducesResponseType(typeof(ResultDto<OrderStatusResponse>), (int)HttpStatusCode.OK)]
    [ProducesResponseType(typeof(ResultDto<OrderStatusResponse>), (int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> GetOrderStatus(Guid orderId, CancellationToken cancellationToken = default(CancellationToken))
        => await _getOrderService.GetStatus(orderId, cancellationToken)
            .UseSuccessHttpStatusCode(HttpStatusCode.OK)
            .ToActionResult();

    [HttpPost("create")]
    [ProducesResponseType(typeof(ResultDto<CreateOrderResponse>), (int)HttpStatusCode.Created)]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest createOrderRequest,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return await _createOrderService.Execute(createOrderRequest, cancellationToken)
            .UseSuccessHttpStatusCode(HttpStatusCode.Created)
            .ToActionResult();
    }

    // The three state changes return the service's Result<bool> (202 on success, 404 when the order does not exist),
    // awaited and as Task<IActionResult>: before, markaspaid serialized a Task and the other two answered 200 with an empty body.
    [HttpPut("markaspaid")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> OrderPaid(Guid orderId,
        CancellationToken cancellationToken = default(CancellationToken))
        => await _orderPaidService.Execute(orderId, cancellationToken)
            .UseSuccessHttpStatusCode(HttpStatusCode.Accepted)
            .ToActionResult();

    [HttpPut("markasdispatched")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> OrderDispatched(Guid orderId, CancellationToken cancellationToken = default(CancellationToken))
        => await _orderDispatchedService.Execute(orderId, cancellationToken)
            .UseSuccessHttpStatusCode(HttpStatusCode.Accepted)
            .ToActionResult();

    [HttpPut("markasdelivered")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.NotFound)]
    public async Task<IActionResult> OrderDelivered(Guid orderId, CancellationToken cancellationToken = default(CancellationToken))
        => await _orderDeliveredService.Execute(orderId, cancellationToken)
            .UseSuccessHttpStatusCode(HttpStatusCode.Accepted)
            .ToActionResult();
}