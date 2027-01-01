# Anexo de la estación 5 · Contratos

[← Spec](05-spec.md) · [Decisiones](04-decisiones.md) · [Mitigaciones](#escrituras-qué-pasa-si-se-usan-por-error)

> **Aprobado y firmado con la spec por Cristian Sifuentes, 29/12/2026.** Cambio posterior, aditivo y compatible (un evento nuevo no rompe a ningún consumidor): `ReservationLost`, aprobado en la estación 6. Aprobado por el decisor: regla de nombres y tabla de equivalencias; escrituras y mitigaciones; **todo el anexo** (nombres y equivalencias, mitigaciones, sobre v2, reglas de versión, catálogo de eventos, reserva con vencimiento y rutas). Es lo que cada contexto promete a los demás. Una vez aprobado, cambiarlo sigue las reglas de versión de abajo (D10). Los tipos son los de C#; `?` marca un campo opcional.

## Regla de nombres (punto 3 de la spec, D19)
- **Todo lo que el sistema nombra va en inglés:** código, eventos, campos, estados, rutas, exchanges, y también las bases y tablas de cada contexto (`musa_sales.dbo.Orders`).
- **La excepción es Reportes (`musa_reportes`) y `musa_referencia`**, que conservan los nombres en español de SQLDeep (`Pedidos`, `PedidoID`, `Estado = 'Cancelado'`), porque los 89 ejercicios los usan. Quien proyecte en Reportes traduce, con la tabla de abajo.
- La documentación sigue en español, con el término en inglés junto al de Musa en el [glosario](02-descubrimiento.md#glosario-del-lenguaje-común-hoja-k5).
- **Eventos internos y de integración son contratos distintos, aunque compartan nombre.** El event store de Sales guarda `OrderCreated` v1 y v2, que son privados. El `OrderCreated` de integración vive en `Musa.Contracts.Sales` con su propia versión, y es el único que ven los demás contextos.

| SQLDeep (Reportes) | Contexto (inglés) |
|---|---|
| `Paises` · `PaisID`, `CodigoPais`, `NombrePais`, `Continente` | `Countries` · `CountryId`, `CountryCode`, `Name`, `Continent` |
| `Sucursales` · `SucursalID`, `NombreSucursal`, `Ciudad`, `PaisID`, `DireccionCompleta`, `Activo` | `Branches` · `BranchId`, `Name`, `City`, `CountryId`, `Address`, `IsActive` |
| `Empleados` · `EmpleadoID`, `Nombre`, `Apellido`, `Email`, `SucursalID`, `FechaIngreso`, `Cargo`, `Activo` | `Employees` · `EmployeeId`, `FirstName`, `LastName`, `Email`, `BranchId`, `HireDate`, `JobTitle`, `IsActive` |
| `TiposCliente` · `TipoClienteID`, `NombreTipo`, `Descripcion` | `CustomerTypes` · `CustomerTypeId`, `Name`, `Description` |
| `Clientes` · `ClienteID`, `Nombre`, `Apellido`, `Email`, `Telefono`, `PaisID`, `Ciudad`, `TipoClienteID`, `FechaRegistro`, `Activo` | `Customers` · `CustomerId`, `FirstName`, `LastName`, `Email`, `Phone`, `CountryId`, `City`, `CustomerTypeId`, `RegisteredOn`, `IsActive` |
| `Categorias` · `CategoriaID`, `NombreCategoria`, `Descripcion` | `Categories` · `CategoryId`, `Name`, `Description` |
| `Productos` · `ProductoID`, `CodigoProducto`, `NombreProducto`, `CategoriaID`, `Precio`, `Stock`, `Descripcion`, `Activo` | `Products` · `ProductId`, `ProductCode`, `Name`, `CategoryId`, `Price`, `Stock`, `Description`, `IsActive` |
| `Pedidos` · `PedidoID`, `ClienteID`, `SucursalID`, `EmpleadoID`, `FechaPedido`, `Estado`, `Total`, `Notas` (+ 3 de envío) | `Orders` · `OrderId`, `CustomerId`, `BranchId`, `EmployeeId`, `OrderDate`, `Status`, `Total`, `Notes`, `DeliveryStreet`, `DeliveryCity`, `DeliveryCountry`, `TrackingNumber` (sin equivalente en SQLDeep) |
| `DetallePedidos` · `DetalleID`, `PedidoID`, `ProductoID`, `Cantidad`, `PrecioUnitario` | `OrderLines` · `OrderLineId`, `OrderId`, `ProductId`, `Quantity`, `UnitPrice` |
| `Estado`: En proceso, Pagado, Enviado, Completado, Cancelado, Fallido | `Status`: Created, Paid, Dispatched, Completed, Cancelled, Failed (D14) |

## Escrituras: qué pasa si se usan por error
El detalle de la sección 5 de la spec, aprobado por el decisor sección por sección el 29/12/2026.

| Escritura | Si se usa por error | Mitigación |
|---|---|---|
| Crear o editar producto, categoría, cliente, país, sucursal o empleado | Un dato equivocado, visible para todos | Reglas en la base. Cada cambio es un evento auditable y se corrige con otra edición. **Nunca se borra:** se retira (`IsActive = 0`) |
| Cambiar precio | Pedidos nuevos con un precio equivocado | Los pedidos ya creados guardan su foto del precio (`UnitPrice`); el cambio queda en `PriceChanged`, con fecha |
| Ajustar stock a mano | Sobreventa, o ventas perdidas | Solo como ajuste con motivo (`StockChanged.Reason = Adjustment`). Stock ≥ 0 en la base; la reserva es atómica (D5) |
| Crear pedido | Un pedido duplicado, o sin stock | Cabecera `Idempotency-Key`; reserva atómica con compensación; el total lo calcula Sales con las líneas, no lo manda el cliente |
| Pagar, completar | El pedido queda en un estado que no corresponde | Máquina de estados: una transición inválida responde `409` y no escribe nada |
| Despachar | Una pieza sale sin estar lista | Solo desde `Paid` y **con el número de guía** (`TrackingNumber`): nadie despacha «sin querer», porque necesita un dato que solo existe si la pieza salió. Sin vuelta atrás en la v1 |
| Cancelar pedido | Una venta perdida | Solo desde `Created` o `Paid` (antes de que la pieza salga); devuelve el stock y queda `OrderCancelled`. **Reabrir no existe:** se crea un pedido nuevo. Después del despacho es una devolución, fuera de la v1 (revisado con Farfetch como referencia: con piezas únicas, sumar al stock algo que viaja sería sobreventa) |
| Reservar o liberar stock (Sales → Catalog) | Stock bloqueado, o liberado dos veces | Idempotente por `OrderId`: reservar lo ya reservado responde `200`; liberar lo ya liberado, `204`. Una reserva sin confirmar vence a los 15 minutos |
| Importar el historial (D9) o reconstruir Reportes | Duplicar o deformar la historia | **Aprobación humana:** lo corre el operador con un comando, nunca un servicio. Idempotente; `datos.sh` y `ejercicios.sh` lo verifican |
| Reenviar mensajes de la cola de muertos | Efecto doble | **Aprobación humana.** El inbox ignora lo que ya procesó (D6) |

**Condiciones antes de la nube** (riesgos aceptados para la v1): autenticación de usuarios (JWT), la API key del gateway privado en Vault, y la política de retención de datos personales y de la cola de muertos (LFPDPPP; GDPR si hubiera clientes europeos).

## Sobre de todo mensaje (v2)
Hoy (`IntegrationMessage<T>`) lleva `MessageIdentifier`, `Name`, `Content` y `Metadata { CorrelationId, CreatedUtc }`. La v2 **solo agrega** campos opcionales, así que es compatible: un consumidor viejo los ignora, y uno nuevo trata un mensaje sin `Version` como versión 1.

| Campo | Tipo | Para qué |
|---|---|---|
| `MessageIdentifier` | `string` (Guid) | Clave del inbox: un mensaje con un id ya procesado se ignora (D6) |
| `Name` | `string` | Tipo del evento: `OrderCreated` |
| `Version` *(nuevo)* | `int?` | Versión del contenido; sin valor = 1 |
| `Content` | el evento | Los campos de la tabla de abajo |
| `Metadata.CorrelationId` | `string` | Une todos los mensajes de una misma operación; también traza qué operación causó un cambio (no hay autenticación en la v1) |
| `Metadata.CreatedUtc` | `DateTime` | Cuándo ocurrió el hecho |
| `Metadata.Traceparent` *(nuevo)* | `string?` | Traza W3C: una petición se sigue de punta a punta (D12) |

## Reglas de versión (D10)
1. **Agregar un campo opcional** es compatible: la versión no cambia.
2. **Cualquier otro cambio** (quitar, renombrar, cambiar el tipo, volver obligatorio) crea una **versión nueva**. Quien publica emite la nueva; los consumidores leen las dos mientras queden mensajes de la vieja.
3. Cada evento tiene **ejemplos grabados** de cada versión, y una prueba de contrato los lee en cada build.
4. Un consumidor que recibe una versión que no conoce **no la descarta**: va a la cola de muertos y avisa.
5. **Una versión se retira** cuando ya no quedan mensajes suyos en ninguna cola y ningún dato guardado la necesita, en un commit propio. Los eventos del event store son historia: su v1 se lee para siempre.

## Eventos de integración por contexto
Cada contexto publica en su exchange `musa.<context>` (tipo *topic*), con la clave de enrutado `<Name>.v<Version>`. Los exchanges de hoy (`products.exchange`, `order.exchange`…) siguen vivos hasta que sus flujos migren.

| Contexto | Evento | Contenido (v1) | Lo consumen |
|---|---|---|---|
| Organization | `CountryCreated`, `CountryUpdated` | `CountryId`, `CountryCode`, `Name`, `Continent` | Customers (copia), Reportes |
| Organization | `CountryRetired`, `CountryReactivated` *(Musa Web, D28)* | `CountryId` | Customers (copia) |
| | `BranchOpened`, `BranchUpdated` | `BranchId`, `Name`, `City`, `CountryId`, `Address`, `IsActive` | Sales (copia), Reportes |
| | `EmployeeHired`, `EmployeeUpdated` | `EmployeeId`, `FirstName`, `LastName`, `Email`, `BranchId`, `HireDate`, `JobTitle`, `IsActive` | Sales (copia), Reportes |
| Customers | `CustomerTypeCreated`, `CustomerTypeUpdated` *(Musa Web)* | `CustomerTypeId`, `Name`, `Description?` | Reportes |
| | `CustomerTypeRetired`, `CustomerTypeReactivated` *(Musa Web, D28)* | `CustomerTypeId` | Nadie todavía |
| | `CustomerRegistered`, `CustomerUpdated` | `CustomerId`, `FirstName`, `LastName`, `Email`, `Phone?`, `CountryId`, `City`, `CustomerTypeId`, `RegisteredOn`, `IsActive` | Sales (copia), Notifications, Reportes |
| Catalog | `CategoryCreated`, `CategoryUpdated` *(Musa Web)* | `CategoryId`, `Name`, `Description?` | Reportes |
| | `CategoryRetired`, `CategoryReactivated` *(Musa Web, D28)* | `CategoryId` | Nadie todavía |
| | `ProductCreated` | `ProductId`, `ProductCode`, `Name`, `CategoryId`, `Price`, `Stock`, `Description?`, `IsActive` (la foto inicial) | Sales (copia), Reportes |
| | `ProductUpdated` | `ProductId`, `ProductCode`, `Name`, `CategoryId`, `Description?`: **solo los detalles**. El precio cambia únicamente por `PriceChanged` y el stock por `StockChanged`: cada dato tiene un solo evento que lo cambia, y un mensaje atrasado no pisa uno más nuevo | Sales (copia), Reportes |
| | `PriceChanged` | `ProductId`, `OldPrice`, `NewPrice` | Sales (copia), Reportes |
| | `StockChanged` | `ProductId`, `OldStock`, `NewStock`, `Reason` (`Reservation`, `Release`, `Adjustment`), `OrderId?` | Reportes |
| | `ProductRetired`, `ProductReactivated` *(Musa Web, D28)* | `ProductId` | Sales (copia), Reportes |
| | `ProductSnapshot` *(agregado el 01/01/2027, D57)* | La ficha completa (`ProductId`, `ProductCode`, `Name`, `CategoryId`, `CategoryName`, `Price`, `Stock`, `Description?`, `IsActive`) y su `Version`. No pasa por el outbox: varios cambios seguidos pueden llegar como una sola ficha | Catalog.Api.Read |
| | `ReservationLost` *(agregado el 29/12/2026, estación 6)* | `OrderId`, `ProductIds`, `OccurredOn`: la reserva venció antes de confirmarse y ya no hay stock para rehacerla | Sales (mueve el pedido a `Failed`), Reportes |
| Sales | `OrderCreated` | `OrderId`, `CustomerId`, `BranchId?`, `EmployeeId?`, `OrderDate`, `Status`, `Total`, `Notes?`, `Delivery? { Street, City, Country }`, `Lines [ { OrderLineId, ProductId, Quantity, UnitPrice } ]` | Catalog (confirma la reserva), Notifications, Reportes |
| | `OrderPaid`, `OrderCompleted` | `OrderId`, `OccurredOn` | Notifications, Reportes |
| | `OrderDispatched` | `OrderId`, `OccurredOn`, `TrackingNumber` (número de guía del envío) | Notifications, Reportes |
| | `OrderCancelled` | `OrderId`, `OccurredOn`, `Reason` | Catalog (libera el stock), Notifications, Reportes |
| | `OrderFailed` | `OrderId`, `OccurredOn`, `Reason` | Catalog (libera la reserva), Reportes |
| Subscriptions | `SubscriptionDto`, `UnSubscriptionDto` | Como hoy (`Email`) | Subscriptions.Consumer |

Los montos son `decimal` con 2 decimales; las fechas, UTC en ISO 8601. `Status` viaja con los estados de Musa (D14); Reportes guarda el texto de Musa.

## Event store de Sales (interno)
| Evento | v1 (hoy, 223 guardados) | v2 |
|---|---|---|
| `OrderCreated` | `Delivery`, `PaymentInformation` (**tarjeta en claro**), `Products [ { ProductId, Quantity } ]` | `OrderId`, `CustomerId`, `BranchId?`, `EmployeeId?`, `OrderDate`, `Lines` con su `UnitPrice`, `Total`, `Delivery?`, `Notes?`. **Sin datos de pago** (D13) |
| `OrderPaid`, `OrderCompleted` | Sin campos | + `OccurredOn` (opcional: compatible) |
| `OrderDispatched` | Sin campos | + `OccurredOn` y `TrackingNumber`, opcionales en el tipo (los eventos guardados no los tienen); el servicio exige la guía al despachar |
| `OrderCancelled` *(nuevo)* | — | `OccurredOn`, `Reason` |
| `OrderFailed` *(nuevo)* | — | `OccurredOn`, `Reason` |

El `AggregateId` (Guid) de un pedido v2 se deriva de su `OrderId` (D8); los pedidos v1 conservan el suyo. Quitar la tarjeta de los eventos v1 es un riesgo abierto: se resuelve antes de la nube (hoja K.7).

## Llamada síncrona de la saga (D5)
| Operación | Petición | Respuestas |
|---|---|---|
| `POST /api/catalog/reservations` | `{ OrderId, Lines [ { ProductId, Quantity } ] }` | `201` todas reservadas, con el precio de hoy de cada producto (la foto). `409` alguna sin stock: no reserva **ninguna**. `200` si ese `OrderId` ya estaba reservado (idempotente) |
| `DELETE /api/catalog/reservations/{orderId}` | — | `204` liberada, o ya no existía (idempotente) |

**Vencimiento (aprobado el 29/12/2026).** Si Sales reserva y se cae antes de guardar el pedido, la compensación no corre y una pieza única quedaría bloqueada para siempre. Por eso una reserva **vence a los 15 minutos** si no se confirma (valor en configuración). Catalog la **confirma** al recibir `OrderCreated` y la **libera** al recibir `OrderFailed` u `OrderCancelled`. Una reserva vencida devuelve el stock y emite `StockChanged` con `Reason = Release`.

## Rutas HTTP por contexto
| Contexto | Lectura | Escritura |
|---|---|---|
| Catalog | `GET /api/catalog/products`, `/products/{id}`, `/categories` | `POST`/`PUT /api/catalog/products`, `PUT …/{id}/price`, `PUT …/{id}/stock` (ajuste con motivo), `POST …/{id}/retire` y `…/reactivate`, `POST`/`PUT /api/catalog/categories`, `POST …/categories/{id}/retire` y `…/reactivate` (D28). `GET /products?includeInactive=true` incluye los retirados, y `GET /products/{id}/stock-adjustments` da los últimos 50 ajustes con su motivo (D33) |
| Sales | `GET /api/sales/orders` (paginada, desde la proyección, D30; `productId`, repetible, deja los que llevan alguno de esos productos), `/orders/{id}` (con `reason`) | `POST /api/sales/orders` (con la cabecera `Idempotency-Key`), `POST …/{id}/pay`, `…/dispatch` (cuerpo `{ TrackingNumber }`, obligatorio), `…/complete`, `…/cancel` |
| Customers | `GET /api/customers/customers` (paginada, D30), `/customers/{id}`, `/customer-types` | `POST`/`PUT` de `/customers` y `/customer-types`; `POST …/customer-types/{id}/retire` y `…/reactivate` (D28) |
| Organization | `GET /api/organization/countries`, `/branches`, `/employees` | `POST`/`PUT` de cada uno; `POST …/countries/{id}/retire` y `…/reactivate` (D28) |
| Reports | `GET /api/reports/…` por el gateway privado | Ninguna |

Errores en ProblemDetails. Una transición de estado inválida o una reserva sin stock dan `409`; una regla de datos rota da `400` con el campo. Las rutas de hoy (`product-ms/`, `order-ms/`, `/product`, `/order/…`) siguen vivas y responden con la cabecera `Deprecation` hasta que su flujo migre y se retire de `flujos.sh` de forma explícita.
