namespace Musa.Shared.Discovery;

public class DiscoveryServices
{
    public const string RabbitMQ = "RabbitMQ";
    public const string Secrets = "SecretManager";
    public const string MySql = "MySql";
    public const string MongoDb = "MongoDb";
    public const string Graylog = "Graylog";
    public const string OpenTelemetry = "OpenTelemetryCollector";

    public class Microservices
    {
        public const string Emails = "EmailsApi";
        public const string Orders = "OrdersAPi";
        public const string Subscriptions = "SubscriptionsAPi";
        public const string Catalog = "CatalogApi";          // Write: vende, reserva y edita
        public const string CatalogRead = "CatalogReadApi";  // solo para enseñar: puede ir atrasado (D58)
        public const string Customers = "CustomersApi";
        public const string Sales = "SalesApi";

        public class ProductsApi
        {
            public const string ApiRead = "ProductsApiRead";
            public const string ApiWrite = "ProductsApiWrite";
        }
    }
}