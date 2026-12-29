using Scattered.Services.Products.BusinessLogic.DataAccess;
using Scattered.Services.Products.Dtos;
using Scattered.Shared.Communication.Outbox;
using Scattered.Shared.Serialization;
using Scattered.Shared.Discovery;

namespace Scattered.Services.Products.BusinessLogic.UseCases;


public interface ICreateProductDetails
{
    Task<CreateProductResponse> Execute(CreateProductRequest productRequest);
}

public class CreateProductDetails : ICreateProductDetails
{
    private readonly IProductsWriteStore _writeStore;
    private readonly ISerializer _serializer;
    private readonly IServiceDiscovery _discovery;
    private readonly IStockApi _stockApi;
    private readonly IWarehouseApi _warehouseApi;

    public CreateProductDetails(IProductsWriteStore writeStore, ISerializer serializer, IServiceDiscovery discovery, IStockApi stockApi, IWarehouseApi warehouseApi)
    {
        _writeStore = writeStore;
        _serializer = serializer;
        _discovery = discovery;
        _stockApi = stockApi;
        _warehouseApi = warehouseApi;
    }
    
    
    public async Task<CreateProductResponse> Execute(CreateProductRequest productRequest)
    {
       // Producto y mensaje en una transacción (outbox, paso 3.4): el relevo publica ProductCreated cuando RabbitMQ esté.
       int productId = await _writeStore.CreateRecord(productRequest.Details,
           id => OutboxMessage.Domain(new ProductCreated(id, productRequest), "internal", _serializer));

       await _stockApi.AddStockToProduct(productId, productRequest.Stock);

       await _warehouseApi.ModifySalesPrice(productId, productRequest.Price);
        
        
        string getUrl = await _discovery.GetFullAddress(DiscoveryServices.Microservices.ProductsApi.ApiRead);

        return new CreateProductResponse($"{getUrl}/product/{productId}");
    }
}

public record CreateProductResponse(string Url);





//The following two interfaces represent the two services that our product creation depends on.
//Note: we will see sagas in the future.
public interface IStockApi
{
    Task<bool> AddStockToProduct(int id, int stock)
    {
        return Task.FromResult(true);
    }
}

public interface IWarehouseApi
{
    Task<bool> ModifySalesPrice(int id, decimal price)
    {
        return Task.FromResult(true);
    }
    
}

public class ProductsDependencyFakeType : IWarehouseApi, IStockApi
{
    //This is a fake type for the DI
}