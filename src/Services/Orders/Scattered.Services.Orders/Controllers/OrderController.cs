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


    [HttpGet("getorderstatus/{orderId}")]
    public Task<OrderResponse> GetOrderStatus(Guid orderId)
    {
        throw new NotImplementedException();
    }

    [HttpPost("create")]
    [ProducesResponseType(typeof(ResultDto<CreateOrderResponse>), (int)HttpStatusCode.Created)]
    public async Task<IActionResult> CreateOrder(CreateOrderRequest createOrderRequest,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return await _createOrderService.Execute(createOrderRequest, cancellationToken)
            .UseSuccessHttpStatusCode(HttpStatusCode.Created)
            .ToActionResult();
    }

    [HttpPut("markaspaid")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> OrderPaid(Guid orderId,
        CancellationToken cancellationToken = default(CancellationToken))
        // Await first, then wrap the bool: .Success() on the Task<bool> itself wrapped the Task, and its fields
        // (status, isCompleted, asyncState…) were serialized as the response body.
        => (await _orderPaidService.Execute(orderId, cancellationToken))
            .Success().ToActionResult();

    [HttpPut("markasdispatched")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    // Task<IActionResult>, not Task: with a plain Task, ASP.NET Core ignored the result and answered 200 with an empty body.
    public async Task<IActionResult> OrderDispatched(Guid orderId, CancellationToken cancellationToken = default(CancellationToken))
        => (await _orderDispatchedService.Execute(orderId, cancellationToken))
            .Success().ToActionResult();

    [HttpPut("markasdelivered")]
    [ProducesResponseType(typeof(ResultDto<bool>), (int)HttpStatusCode.Accepted)]
    public async Task<IActionResult> OrderDelivered(Guid orderId, CancellationToken cancellationToken = default(CancellationToken))
        => (await _orderDeliveredService.Execute(orderId, cancellationToken))
            .Success().ToActionResult();
}