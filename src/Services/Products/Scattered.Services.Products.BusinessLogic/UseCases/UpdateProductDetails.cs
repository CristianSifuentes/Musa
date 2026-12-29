using Scattered.Services.Products.BusinessLogic.DataAccess;
using Scattered.Services.Products.Dtos;
using Scattered.Shared.Communication.Outbox;
using Scattered.Shared.Serialization;

namespace Scattered.Services.Products.BusinessLogic.UseCases;

public interface IUpdateProductDetails
{
    Task<bool> Execute(int id, ProductDetails productDetails);
}

public class UpdateProductDetails : IUpdateProductDetails
{
    private readonly IProductsWriteStore _writeStore;
    private readonly ISerializer _serializer;

    public UpdateProductDetails(IProductsWriteStore writeStore, ISerializer serializer)
    {
        _writeStore = writeStore;
        _serializer = serializer;
    }

    public async Task<bool> Execute(int id, ProductDetails productDetails)
    {
        // Cambio y mensaje en una transacción (outbox, paso 3.4).
        await _writeStore.UpdateProduct(id, productDetails,
            OutboxMessage.Domain(new ProductUpdated(id, productDetails), "internal", _serializer));

        return true;
    }
}