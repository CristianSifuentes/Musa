# Flujo de creación de productos y pedidos

Qué pasa, servicio a servicio, cuando se crea un producto y cuando se crea un pedido en el estado actual de `features/integration-flow` (capítulo 17, .NET 8). Combina el CQRS de Products ([capítulo 8](flow7.md)), el event sourcing de Orders ([capítulo 9](flow8.md)) y los nombres de producto que Orders recibe por integración ([capítulo 11](flow10.md)). Las respuestas de ejemplo salen de una ejecución local del 26/12/2026.

[← Índice del flujo](README.md) · [README principal](../../README.md)

## Contenido

[Crear un producto](#crear-un-producto) · [Crear un pedido](#crear-un-pedido) · [Mensajes en RabbitMQ](#mensajes-en-rabbitmq) · [Dónde queda cada dato](#dónde-queda-cada-dato) · [Cómo reproducirlo](#cómo-reproducirlo) · [Bugs corregidos](#bugs-corregidos) · [Observaciones del código](#observaciones-del-código)

## Crear un producto

La escritura va a MySQL y la lectura sale de MongoDB. Un evento de dominio sincroniza las dos, y luego un evento de integración avisa a Orders del nombre nuevo.

```text
POST https://localhost:60320/product        (o vía API Public: /product-ms/product)
{"details":{"name":"Monitor 27","description":"IPS 144Hz"},"stock":7,"price":219.99}
```

```mermaid
sequenceDiagram
    autonumber
    actor C as Cliente
    participant W as Products.Api.Write :60320
    participant MY as MySQL
    participant CO as Consul
    participant MQ as RabbitMQ products.exchange
    participant PC as Products.Consumer
    participant MG as MongoDB
    participant OC as Orders.Consumer
    C->>W: POST /product
    W->>MY: INSERT nombre + descripción
    MY-->>W: id = 20
    Note over W: IStockApi / IWarehouseApi (fakes, devuelven true)
    W-)MQ: ProductCreated (routing "internal")
    W->>CO: dirección de Api.Read
    W-->>C: 201 { url: .../product/20 }
    MQ-)PC: product-domain-queue
    PC->>MG: Products: detalles, stock, precio
    PC-)MQ: ProductUpdated (routing "external")
    MQ-)OC: order.exchange → order-queue
    OC->>MG: ProductName + caché en memoria
```

### Dentro de la petición (síncrono)

1. **El controlador recibe la petición.** `ProductController.AddProduct` delega en el caso de uso `CreateProductDetails.Execute`.
   `src/Services/Products/Scattered.Services.Products.Api.Write/Controllers/ProductController.cs`
2. **Se guarda en el store de escritura (MySQL).** `ProductsWriteStore.CreateRecord` inserta nombre y descripción con EF Core y devuelve el id generado. Stock y precio no se guardan aquí.
   `src/Services/Products/Scattered.Services.Products.BusinessLogic/DataAccess/ProductsWriteStore.cs`
3. **Stock y precio van a servicios externos simulados.** `IStockApi.AddStockToProduct` e `IWarehouseApi.ModifySalesPrice` son implementaciones falsas (`ProductsDependencyFakeType`) que devuelven `true`. El código deja anotado que esto será una saga.
   `src/Services/Products/Scattered.Services.Products.BusinessLogic/UseCases/CreateProductDetails.cs`
4. **Se publica el evento de dominio `ProductCreated`.** Va a `products.exchange` con routing key `internal` y llega a `product-domain-queue`. Lleva el id y la petición completa (detalles, stock y precio).
5. **Responde con la URL de lectura.** Pide a Consul la dirección de `ProductsApiRead` y devuelve `201` con un `ResultDto` que apunta al producto en Api.Read.

### Después, en segundo plano (asíncrono)

6. **Products.Consumer actualiza la vista de lectura.** `ProductCreatedHandler` escribe detalles, stock y precio en la colección `Products` de MongoDB. A partir de aquí `GET :60321/product/20` lo devuelve.
   `src/Services/Products/Scattered.Services.Products.Consumer/Handlers/ProductCreatedHandler.cs`
7. **Publica el evento de integración `ProductUpdated`.** Lleva la routing key `external`. `products.exchange` lo envía a `product-queue` y también a `order.exchange`, que lo deja en `order-queue`.
8. **Orders guarda su copia del nombre.** `ProductModifierHandler` llama a `ProductNameService.SetProductName`, que hace upsert en la colección `ProductName` y escribe la caché `ORDERS-PRODUCT::{id}`.
   `src/Services/Orders/Scattered.Services.Orders.Consumer/Handler/ProductModifierHandler.cs`

### Resultado

```text
201  {"value":{"url":"https://localhost:60321/product/20"},"errors":[],"success":true}
GET :60321/product/20
200  {"id":20,"details":{"name":"Monitor 27","description":"IPS 144Hz"},"stock":7,"price":219.99000000000000909494701773}
```

Esa lectura es de **antes** del arreglo del precio (ver [bugs corregidos](#bugs-corregidos)). Hoy el mismo producto se lee `"price":219.99`.

## Crear un pedido

Entra por el gateway público (YARP). El pedido no se guarda como una fila sino como una secuencia de eventos en MongoDB, y la respuesta se completa con los nombres de producto.

```text
POST https://localhost:7283/order-ms/order/create
{"deliveryDetails":{"street":"Calle Mayor 1","city":"Madrid","country":"España"},
 "paymentInformation":{"cardNumber":"4111111111111111","expireDate":"12/28","security":"123"},
 "products":[{"productId":1,"quantity":2}]}
```

```mermaid
sequenceDiagram
    autonumber
    actor C as Cliente
    participant G as API Public (YARP) :7283
    participant O as Orders :60220
    participant ES as MongoDB EventsOrders
    participant PN as MongoDB ProductName
    participant R as Products.Api.Read
    participant MQ as RabbitMQ order.exchange
    participant OC as Orders.Consumer
    C->>G: POST /order-ms/order/create
    G->>O: POST /order/create
    Note over O: new OrderDetails(Guid) + Apply(OrderCreated)
    O->>ES: guardar evento OrderCreated
    loop por cada producto
        O->>PN: caché → ProductName
        opt no está
            O->>R: GET /product/{id} (vía Consul)
        end
    end
    O-)MQ: OrderResponse (routing "order")
    O-->>G: 201 { orderId, location }
    G-->>C: 201
    MQ-)OC: order-domain-queue
    Note over OC: OrderCreatedHandler escribe "Order … created"
```

### Dentro de la petición (síncrono)

1. **El gateway reenvía la petición.** La ruta `order-ms/{**catch-all}` de YARP quita el prefijo y la manda a Orders en `https://localhost:60220/`.
   `src/Api/Public/Scattered.API.Public/appsettings.json` (sección `ReverseProxy`)
2. **Se crea el agregado aplicando un evento.** `CreateOrderService` genera un `Guid`, crea `OrderDetails` y le aplica `OrderCreated` (entrega, pago y productos). El estado queda en `Created`.
   `src/Services/Orders/Scattered.Services.Orders/Services/CreateOrderService.cs` · `Events/OrderEvents.cs`
3. **Se guardan los eventos.** `IOrderRepository.Save` escribe el evento en la colección `EventsOrders` con `Shared.EventSourcing`. Para leer un pedido se reproducen sus eventos.
4. **Se resuelven los nombres de producto.** `ProductNameService.GetProductName` busca primero en la caché, luego en la colección `ProductName` y, si no lo encuentra, llama a Products.Api.Read (dirección vía Consul) y lo guarda.
   `src/Services/Orders/Scattered.Services.Orders.BusinessLogic/Services/External/ProductNameService.cs`
5. **Se publica el evento de dominio y se responde.** El `OrderResponse` va a `order.exchange` con routing key `order`. La API devuelve `201` con el `orderId` y una `location`.

### Después, en segundo plano (asíncrono)

6. **Orders.Consumer recibe el pedido.** `OrderCreatedHandler` lee de `order-domain-queue` y por ahora solo escribe en consola. El resto del proceso (pago, envío) está marcado como `TODO`.
   `src/Services/Orders/Scattered.Services.Orders.Consumer/Handler/OrderCreatedHandler.cs`

### Resultado

```text
201  {"value":{"orderId":"7ceaf57c-8244-4e5a-b7d6-be7f58b6dbdf","location":"order/getorderstatus/7ceaf57c-8244-4e5a-b7d6-be7f58b6dbdf"},"errors":[],"success":true}
GET /order-ms/order/7ceaf57c-8244-4e5a-b7d6-be7f58b6dbdf
200  orderStatus "Created", products[0] = {"productId":1,"quantity":2,"name":"Producto 1"}
Orders.Consumer (consola): Order 7ceaf57c-8244-4e5a-b7d6-be7f58b6dbdf created
```

## Mensajes en RabbitMQ

Enlaces definidos en `tools/rabbitmq/definitions.json` que intervienen en estos dos flujos:

| Mensaje | Tipo | Publica | Exchange → routing key | Cola | Consume |
|---|---|---|---|---|---|
| `ProductCreated` | Dominio | Products.Api.Write | `products.exchange` → `internal` | `product-domain-queue` | Products.Consumer |
| `ProductUpdated` | Integración | Products.Consumer | `products.exchange` → `external` | `product-queue` | (nadie en este flujo) |
| `ProductUpdated` | Integración | Products.Consumer | `products.exchange` → `order.exchange` → `external` | `order-queue` | Orders.Consumer |
| `OrderResponse` | Dominio | Orders | `order.exchange` → `order` | `order-domain-queue` | Orders.Consumer |

## Dónde queda cada dato

| Dato | Base de datos | Colección / tabla | Quién escribe |
|---|---|---|---|
| Nombre y descripción del producto | MySQL (`:3307`, `scattered`) | Tabla de `ProductsWriteStore` | Products.Api.Write |
| Vista completa del producto (detalles, stock, precio) | MongoDB (`:27017`, `scattered`) | `Products` | Products.Consumer |
| Nombre del producto para Orders | MongoDB | `ProductName` | Orders.Consumer y Orders (si tuvo que ir a Api.Read) |
| Eventos del pedido | MongoDB | `EventsOrders` | Orders |

## Cómo reproducirlo

Con la infraestructura levantada ([cómo ejecutarla](../../README.md#cómo-ejecutar-la-aplicación)) y los seis servicios arrancados (Products.Api.Write, Products.Api.Read, Products.Consumer, Orders, Orders.Consumer y API Public):

```bash
curl -k -X POST https://localhost:60320/product -H 'Content-Type: application/json' \
  -d '{"details":{"name":"Monitor 27","description":"IPS 144Hz"},"stock":7,"price":219.99}'
curl -k https://localhost:60321/product/<id>

curl -k -X POST https://localhost:7283/order-ms/order/create -H 'Content-Type: application/json' -d '{
  "deliveryDetails":{"street":"Calle Mayor 1","city":"Madrid","country":"España"},
  "paymentInformation":{"cardNumber":"4111111111111111","expireDate":"12/28","security":"123"},
  "products":[{"productId":1,"quantity":2}]}'
curl -k https://localhost:7283/order-ms/order/<orderId>

# Comprobar las colecciones en MongoDB
docker exec MongoDb mongosh -u scatteredUser -p scatteredPassword --authenticationDatabase admin scattered \
  --quiet --eval 'db.getCollectionNames()'        # [ 'EventsOrders', 'ProductName', 'Products' ]
```

## Bugs corregidos

- **La `location` del pedido apuntaba a un endpoint sin implementar.** La creación responde `location: order/getorderstatus/{id}`, pero ese endpoint lanzaba `NotImplementedException` (`500`). Ahora está implementado y devuelve **solo el estado**: `200 {"value":{"orderId":"…","orderStatus":"Created"},"errors":[],"success":true}`, y `404` si el pedido no existe. No devuelve el pedido completo a propósito: `GET order/{id}` incluye el número y el código de la tarjeta, y quien consulta el estado no los necesita. Reutiliza la carga del pedido de `GetOrderService` (`GetStatus`), sin resolver los nombres de producto.
  `src/Services/Orders/Scattered.Services.Orders/Controllers/OrderController.cs` · `Services/GetOrderService.cs` · `Scattered.Services.Orders.Dto/OrderResponse.cs` (`OrderStatusResponse`)

- **El precio perdía precisión al leerlo.** El store de lectura guardaba el precio en Mongo como `double` y lo convertía con `(decimal)` al leerlo: la conversión da el valor binario exacto del `double`, así que `219.99` salía `219.99000000000000909…` y `19.95` salía `19.9499999…` (por debajo del precio real). Ahora la entidad usa `decimal` y un serializador propio (`PrecioSerializer`) que **escribe `Decimal128`** (exacto) y **lee también los documentos antiguos** guardados como `double`, convirtiéndolos por su texto más corto (`"R"`): `219.99` vuelve a ser `219.99`. No hace falta migrar: un documento antiguo pasa a `Decimal128` la próxima vez que se reescribe. Comprobado: el producto 20 (antiguo, `double`) se lee `219.99`; productos nuevos de `19.95`, `0.07` y `1234567.89` quedan en Mongo como `Decimal128` y se leen exactos.
  `src/Services/Products/Scattered.Services.Products.BusinessLogic/DataAccess/ProductsReadStore.cs`

- **Actualizar un producto dejaba su stock y su precio en 0.** `UpsertProductViewDetails` asignaba `Stock = 0` y `Price = 0` también cuando el producto ya existía. En la creación no se notaba (el consumer escribe stock y precio justo después), pero `ProductUpdatedHandler` solo llama a ese método: tras `PUT /product/updateproductdetails/{id}`, la vista de lectura quedaba con `"stock":0,"price":0`. Ahora los ceros solo se asignan a un producto **nuevo**. Comprobado: un producto creado con stock 5 y precio 99.95 conserva los dos después de cambiarle el nombre (antes: 0 y 0), y el nombre nuevo llega a los pedidos.
  `src/Services/Products/Scattered.Services.Products.BusinessLogic/DataAccess/ProductsReadStore.cs`
- **`Products.Api.Write` no se podía arrancar por su carpeta.** La carpeta tenía dos proyectos: el de verdad y `Scattered - Backup.Services.Products.csproj`, un proyecto huérfano del original (.NET 6, fuera de la solución). `dotnet build` o `dotnet run --project src/Services/Products/Scattered.Services.Products.Api.Write` fallaban con `MSB1050`. Se borró el duplicado: ahora la carpeta basta. (`src/Shared/Scattered.Shared.Api`, que solo él referenciaba, sigue en el repositorio, también huérfano.)

## Observaciones del código

- **La caché de nombres no se comparte.** Orders usa `AddDistributedMemoryCache`, que vive dentro de cada proceso. Lo que Orders.Consumer escribe en la caché no lo ve la API de Orders; lo que sí comparten es la colección `ProductName` en MongoDB.
- **Durante un instante, un producto recién creado se lee con stock o precio 0.** El consumer guarda detalles, stock y precio en tres escrituras seguidas.
- **La creación del producto no es atómica.** Si la publicación en RabbitMQ falla después del INSERT, MySQL tiene el producto pero MongoDB nunca lo recibe. No hay outbox.
- **La `location` es relativa al servicio, no al gateway.** `order/getorderstatus/{id}` funciona contra Orders; quien entra por la API pública tiene que anteponer `order-ms/`.
