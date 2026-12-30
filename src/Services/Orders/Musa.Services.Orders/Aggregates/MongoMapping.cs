using Musa.Services.Orders.Events;
using MongoDB.Bson.Serialization;

namespace Musa.Services.Orders.Aggregates;

public static class MongoMapping
{
    public static void RegisterClasses()
    {
        //#22 find a way to register the classes automatically or avoid the registration
        BsonClassMap.RegisterClassMap<OrderCreated>();
        BsonClassMap.RegisterClassMap<OrderPaid>();
        BsonClassMap.RegisterClassMap<OrderDispatched>();
        BsonClassMap.RegisterClassMap<OrderCompleted>();
    }
}