# Ciclo de vida del pedido

Qué pasa cuando un pedido avanza de creado a pagado, enviado y entregado, y cómo Orders reconstruye su estado a partir de los eventos guardados. Continúa el [flujo de creación](creacion.md) y profundiza en el event sourcing del [capítulo 9](flow8.md). Describe el estado actual de `features/integration-flow` (capítulo 17, .NET 8). Las respuestas de ejemplo salen de una ejecución local del 26/12/2026.

[← Índice del flujo](README.md) · [README principal](../../README.md)

## Contenido

[Estados y eventos](#estados-y-eventos) · [Cambiar de estado](#cambiar-de-estado) · [Leer un pedido](#leer-un-pedido) · [Qué se guarda en el event store](#qué-se-guarda-en-el-event-store) · [Ejecución real](#ejecución-real) · [Cómo reproducirlo](#cómo-reproducirlo) · [Bugs corregidos](#bugs-corregidos) · [Observaciones del código](#observaciones-del-código)

## Estados y eventos

El agregado `OrderDetails` no guarda su estado: lo calcula aplicando eventos. Cada evento tiene un método `Apply` que cambia `Status` y suma uno a la versión.

| Endpoint (vía API Public) | Servicio | Evento | Estado resultante |
|---|---|---|---|
| `POST /order-ms/order/create` | `CreateOrderService` | `OrderCreated` | `Created` |
| `PUT /order-ms/order/markaspaid?orderId=` | `OrderPaidService` | `OrderPaid` | `Paid` |
| `PUT /order-ms/order/markasdispatched?orderId=` | `OrderDispatchedService` | `OrderDispatched` | `Dispatched` |
| `PUT /order-ms/order/markasdelivered?orderId=` | `OrderDeliveredService` | `OrderCompleted` | `Completed` |

Hasta el commit que corrige el controlador, la última fila llamaba a `OrderDispatchedService` y guardaba un segundo `OrderDispatched` (ver [bugs corregidos](#bugs-corregidos)). El enum `OrderStatus` también tiene un valor `Failed` que ningún evento produce.

```mermaid
stateDiagram-v2
    [*] --> Created: OrderCreated
    Created --> Paid: markaspaid
    Paid --> Dispatched: markasdispatched
    Dispatched --> Completed: markasdelivered
    Completed --> [*]
    note right of Paid
        No se valida la transición:
        cualquier endpoint funciona
        desde cualquier estado
    end note
```

`src/Services/Orders/Scattered.Services.Orders/Aggregates/OrderDetails.cs` · `Events/OrderEvents.cs`

## Cambiar de estado

Los tres endpoints siguen el mismo patrón: cargar el agregado, aplicar un evento, guardar. No publican nada en RabbitMQ, así que Orders.Consumer no se entera.

```mermaid
sequenceDiagram
    autonumber
    actor C as Cliente
    participant G as API Public (YARP) :7283
    participant O as Orders :60220
    participant R as OrderRepository
    participant ES as MongoDB EventsOrders
    C->>G: PUT /order-ms/order/markaspaid?orderId=…
    G->>O: PUT /order/markaspaid?orderId=…
    O->>R: GetById(orderId)
    R->>ES: eventos del agregado, por versión
    ES-->>R: OrderCreated (v1)
    Note over R: crea OrderDetails vacío y<br/>LoadFromHistory: Apply de cada evento
    R-->>O: OrderDetails (Created, v1)
    Note over O: Apply(new OrderPaid()) → Paid, v2
    O->>R: Save
    R->>ES: ¿última versión ≥ 2?
    R->>ES: InsertMany(OrderPaid, v2)
    O-->>C: 202
```

1. **El gateway reenvía la petición.** YARP quita el prefijo `order-ms` y llama a Orders. El `orderId` va en la query string porque el parámetro del controlador no está en la ruta.
   `src/Services/Orders/Scattered.Services.Orders/Controllers/OrderController.cs`
2. **Se carga el agregado desde sus eventos.** `AggregateRepository.GetByIdOrDefaultAsync` lee los documentos de `EventsOrders` con ese `AggregateType` y `AggregateId`, ordenados por `AggregateVersion`. Crea un `OrderDetails` sin pasar por el constructor y llama a `LoadFromHistory`, que invoca el `Apply` de cada evento por reflexión. Si no hay eventos devuelve `null`, y el servicio responde `404` con `Result.NotFound` (antes usaba `GetById`, que lanzaba `ApplicationException`: ver [bugs corregidos](#bugs-corregidos)).
   `src/Shared/Scattered.Shared.EventSourcing/AggregateRepository.cs` · `Aggregate.cs`
3. **Se aplica el evento nuevo.** Por ejemplo, `OrderPaidService` hace `Apply(new OrderPaid())`. `ApplyChange` sube la versión y marca el cambio como nuevo, con `TransactionId` = `{id}:{versión}`.
   `src/Services/Orders/Scattered.Services.Orders/Services/OrderPaidService.cs`
4. **Se guardan solo los cambios nuevos.** `SaveAsync` toma los cambios sin confirmar y `MongoEventStoreManager.SaveEvents` los inserta. Antes comprueba la concurrencia: si la última versión guardada es mayor o igual a la del agregado, lanza `DBConcurrencyException`. Además, el índice único `_Aggregate_Type_Id_Version_` impide dos eventos con la misma versión.
   `src/Shared/Scattered.Shared.EventSourcing/EventStores/MongoEventStoreManager.cs`
5. **Responde.** Los tres endpoints devuelven `202` con `{"value":true,"errors":[],"success":true}` (hasta los arreglos de [bugs corregidos](#bugs-corregidos), `markaspaid` serializaba un `Task` y los otros dos respondían `200` sin cuerpo).

## Leer un pedido

`GET /order-ms/order/{id}` usa el mismo mecanismo de carga y también `GetByIdOrDefault`: si no hay eventos devuelve `404` con `ResultDto`. Después completa cada producto con su nombre a través de `ProductNameService` (ver [creación](creacion.md#crear-un-pedido)).

`src/Services/Orders/Scattered.Services.Orders/Services/GetOrderService.cs`

No hay proyección ni tabla de lectura: cada consulta vuelve a leer y aplicar todos los eventos del pedido.

## Qué se guarda en el event store

Cada evento es un documento en la colección `EventsOrders` de la base `scattered`:

```text
{
  Content: { _t: 'OrderCreated', Delivery: {…}, PaymentInformation: {…}, Products: [ { ProductId: 20, Quantity: 1 } ] },
  AggregateId: Binary(subtipo 3),          // Guid en formato UUID heredado
  AggregateType: 'OrderDetails',
  TransactionId: 'ca1c5721-18af-4a40-9a12-da35b052fe09:1',
  AggregateVersion: 1
}
```

`Content._t` es el discriminador que MongoDB usa para saber a qué clase deserializar el evento. Las clases se registran en `MongoMapping.RegisterClasses` al arrancar Orders.

Como `AggregateId` se guarda en formato binario heredado, la forma más cómoda de buscar los eventos de un pedido desde `mongosh` es por `TransactionId`:

```bash
docker exec MongoDb mongosh -u scatteredUser -p scatteredPassword --authenticationDatabase admin scattered --quiet \
  --eval "db.EventsOrders.find({TransactionId: /^<orderId>/}).sort({AggregateVersion:1})"
```

## Ejecución real

Pedido `ca1c5721-18af-4a40-9a12-da35b052fe09`, creado con el producto 20 (Monitor 27) y llevado por todos los endpoints **antes de los arreglos** de [bugs corregidos](#bugs-corregidos), así que las respuestas son las de entonces (la fila marcada con ⚠️ es el bug de `markasdelivered`; tras la corrección esa llamada guarda `OrderCompleted` y el estado pasa a `Completed`):

| Paso | Respuesta | Estado al leer | Evento guardado |
|---|---|---|---|
| `POST create` | `201` | `Created` | v1 `OrderCreated` |
| `PUT markaspaid` | `202` | `Paid` | v2 `OrderPaid` |
| `PUT markasdispatched` | `200`, sin cuerpo | `Dispatched` | v3 `OrderDispatched` |
| `PUT markasdelivered` | `200`, sin cuerpo | `Dispatched` | v4 `OrderDispatched` ⚠️ |
| `PUT markaspaid` otra vez | `202` | `Paid` | v5 `OrderPaid` |
| `PUT markaspaid` con id inexistente | `500` | | |
| `PUT markaspaid` sin `orderId` | `500` con la traza completa | | |
| `GET getorderstatus/{id}` | `500` (hoy `200` con el estado: ver [creación](creacion.md#bugs-corregidos)) | | |

Respuesta real de `markaspaid` **antes** del arreglo (ver [bugs corregidos](#bugs-corregidos)):

```text
202  {"value":{"result":true,"id":1,"exception":null,"status":5,"isCanceled":false,"isCompleted":true,
      "isCompletedSuccessfully":true,"creationOptions":0,"asyncState":null,"isFaulted":false},
      "errors":[],"success":true}
```

Después del arreglo:

```text
202  {"value":true,"errors":[],"success":true}
```

## Cómo reproducirlo

Con la infraestructura y los servicios en marcha ([cómo ejecutarla](../../README.md#cómo-ejecutar-la-aplicación)):

```bash
B=https://localhost:7283/order-ms/order
ID=$(curl -sk -X POST $B/create -H 'Content-Type: application/json' -d '{
  "deliveryDetails":{"street":"Calle Mayor 1","city":"Madrid","country":"España"},
  "paymentInformation":{"cardNumber":"4111111111111111","expireDate":"12/28","security":"123"},
  "products":[{"productId":20,"quantity":1}]}' | grep -oE '[0-9a-f]{8}-[0-9a-f-]{27}' | head -1)

for a in markaspaid markasdispatched markasdelivered; do
  curl -sk -X PUT "$B/$a?orderId=$ID" -o /dev/null -w "$a → %{http_code}  "
  curl -sk $B/$ID | grep -oE '"orderStatus":"[A-Za-z]+"'
done
```

## Bugs corregidos

Fallos encontrados al documentar este flujo, ya corregidos en el código:

- **`markasdelivered` no marcaba el pedido como entregado.** `OrderController.OrderDelivered` llamaba a `_orderDispatchedService` porque el controlador no recibía `IOrderDeliveredService` (aunque sí estaba registrado en `Program.cs`). Guardaba un segundo `OrderDispatched` y el pedido nunca llegaba a `Completed`. Ahora el controlador recibe `IOrderDeliveredService` y lo usa.
- **`OrderCompleted` no estaba registrado en `MongoMapping`.** Comprobado: con solo el primer arreglo, el pedido llegaba a `Completed`, pero tras reiniciar Orders, `GET` del pedido daba `500` con `Unknown discriminator value 'OrderCompleted'`. El evento se guardaba bien, pero un proceso nuevo no sabía a qué clase deserializarlo. Ahora `RegisterClasses` incluye `OrderCompleted`.
- **`markaspaid` serializaba un `Task`.** `_orderPaidService.Execute(...).Success()` envolvía el `Task<bool>` sin esperarlo, así que la respuesta exponía `status`, `isCompleted`, `asyncState`… de la tarea en vez del resultado. Ahora se espera primero y se envuelve el `bool`: `(await _orderPaidService.Execute(...)).Success().ToActionResult()`, el mismo patrón que `SubscriptionController`. El código de estado sigue siendo `202` y el cuerpo es `{"value":true,"errors":[],"success":true}`.
- **`markasdispatched` y `markasdelivered` descartaban el resultado.** Las acciones devolvían `Task` en vez de `Task<IActionResult>`: ASP.NET Core ignoraba lo que calculaban y respondía `200` con el cuerpo vacío (y repetían el `.Success()` sobre la tarea sin esperar del punto anterior). Ahora devuelven `Task<IActionResult>` con el mismo patrón: `202` y `ResultDto`, igual que `markaspaid`.
- **Un pedido inexistente daba `500`, no `404`.** Los tres servicios usaban `GetById`, que lanza `ApplicationException` si no hay eventos; con el entorno en `Development` la respuesta traía la traza completa y las cabeceras. Ahora usan `GetByIdOrDefault` y, si no hay pedido, devuelven `Result.NotFound` (como ya hacía `GetOrderService`); los servicios devuelven `Result<bool>` y el controlador lo pasa tal cual, con `202` si sale bien. Un id inexistente o un `PUT` sin `orderId` responden `404 {"value":false,"errors":[{"message":"Order … not found"}],"success":false}`.

Comprobación después de los dos arreglos: un pedido nuevo pasa por `Created → Paid → Dispatched → Completed`, sus eventos en `EventsOrders` son `OrderCreated`, `OrderPaid`, `OrderDispatched` y `OrderCompleted`, y después de reiniciar Orders el `GET` sigue devolviendo `200` con estado `Completed`.

`src/Services/Orders/Scattered.Services.Orders/Controllers/OrderController.cs` · `Aggregates/MongoMapping.cs`

## Observaciones del código

- **No se validan las transiciones.** Cualquier endpoint funciona desde cualquier estado: en la ejecución, un pedido enviado volvió a `Paid`. El agregado aplica el evento sin comprobar el estado actual.
- **Los cambios de estado no publican eventos.** Solo la creación avisa por RabbitMQ; Orders.Consumer y cualquier otro servicio no se enteran de pagos ni envíos.
- **Los datos de la tarjeta se guardan y se devuelven en claro.** El número y el código de seguridad quedan en el evento `OrderCreated` y aparecen en cada `GET` del pedido. Al ser un event store, no se pueden borrar sin romper el historial.
