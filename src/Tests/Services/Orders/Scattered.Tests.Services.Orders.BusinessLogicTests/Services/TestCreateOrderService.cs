using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using Scattered.Services.Orders.Aggregates;
using Scattered.Services.Orders.BusinessLogic.Services.External;
using Scattered.Services.Orders.Data;
using Scattered.Services.Orders.Dto;
using Scattered.Services.Orders.Events;
using Scattered.Services.Orders.Services;
using Scattered.Shared.Communication.Messages;
using Scattered.Shared.Communication.Publisher.Domain;
using Xunit;

namespace Scattered.Tests.Services.Orders.BusinessLogic.Services;

/// <summary>
/// Regla R-sin-datos-de-pago (spec, sección 4; D13): un pedido se crea aunque la petición traiga la tarjeta, pero la
/// tarjeta no se guarda en el evento, no viaja en el mensaje y no vuelve en la respuesta.
/// </summary>
public class TestCreateOrderService
{
    private const string Tarjeta = "4111111111111111";
    private const string Cvv = "123";

    private readonly Mock<IOrderRepository> _repositorio = new();
    private readonly Mock<IDomainMessagePublisher> _publicador = new();
    private readonly Mock<IProductNameService> _nombres = new();
    private OrderDetails? _guardado;
    private object? _publicado;

    public TestCreateOrderService()
    {
        _repositorio.Setup(r => r.Save(It.IsAny<OrderDetails>(), It.IsAny<CancellationToken>()))
            .Callback<OrderDetails, CancellationToken>((pedido, _) => _guardado = pedido)
            .Returns(Task.CompletedTask);
        _publicador.Setup(p => p.Publish(It.IsAny<object>(), It.IsAny<Metadata?>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Callback<object, Metadata?, string?, CancellationToken>((mensaje, _, _, _) => _publicado = mensaje)
            .Returns(Task.CompletedTask);
        _nombres.Setup(n => n.GetProductName(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync("Óleo");
    }

    private Task<ROP.Result<CreateOrderResponse>> CrearPedidoConTarjeta() =>
        new CreateOrderService(_repositorio.Object, _publicador.Object, _nombres.Object).Execute(
            new CreateOrderRequest(new DeliveryDetails("Calle 1", "Lima", "Perú"),
                new PaymentInformation(Tarjeta, "12/30", Cvv),
                new List<ProductQuantity> { new(1, 2) }));

    [Fact]
    public async Task R_sin_datos_de_pago_el_evento_guardado_no_lleva_la_tarjeta()
    {
        await CrearPedidoConTarjeta();

        Assert.NotNull(_guardado);
        OrderCreated creado = Assert.IsType<OrderCreated>(_guardado!.GetUncommittedChanges().Single().Content);
        Assert.Null(creado.PaymentInformation);
        string json = JsonSerializer.Serialize(creado);   // como lo vería quien escanee el event store
        Assert.DoesNotContain(Tarjeta, json);
    }

    [Fact]
    public async Task R_sin_datos_de_pago_el_mensaje_publicado_no_lleva_la_tarjeta()
    {
        await CrearPedidoConTarjeta();

        OrderResponse mensaje = Assert.IsType<OrderResponse>(_publicado);
        Assert.Null(mensaje.PaymentInformation);
        Assert.DoesNotContain(Tarjeta, JsonSerializer.Serialize(mensaje));
    }

    [Fact]
    public async Task R_sin_datos_de_pago_el_pedido_se_crea_igual()
    {
        var resultado = await CrearPedidoConTarjeta();

        Assert.True(resultado.Success);
        Assert.Equal(_guardado!.Id, resultado.Value.OrderId);
        Assert.Equal(OrderStatus.Created, _guardado.Status);
    }
}
