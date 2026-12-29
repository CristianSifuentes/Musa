# Anexo de la estación 5 · Contratos

[← Spec](05-spec.md) · [Decisiones](04-decisiones.md)

> **Borrador para revisión, 29/12/2026.** Es lo que cada contexto promete a los demás. Una vez aprobado, cambiarlo sigue las reglas de versión de abajo (D10). Los tipos son los de C#; `?` marca un campo opcional.

## Reglas de nombres
- **Entre contextos**, los eventos de integración usan el lenguaje de Musa, el del [glosario](02-descubrimiento.md#glosario-del-lenguaje-común-hoja-k5): `PedidoCreado`, `ProductoCreado`…
- **Dentro de Ventas**, el event store conserva los nombres de Scattered (`OrderCreated`, `OrderPaid`…), porque ya hay eventos guardados con esos tipos. Ventas traduce de uno a otro al publicar.
- Rutas HTTP: `/api/<contexto>/<recurso>`, en plural y en español: `/api/catalogo/productos`.

## Sobre de todo mensaje (v2)
Hoy (`IntegrationMessage<T>`) lleva `MessageIdentifier`, `Name`, `Content` y `Metadata { CorrelationId, CreatedUtc }`. La v2 **solo agrega** campos opcionales, así que es compatible: un consumidor viejo los ignora, y uno nuevo trata un mensaje sin `Version` como versión 1.

| Campo | Tipo | Para qué |
|---|---|---|
| `MessageIdentifier` | `string` (Guid) | Clave del inbox: un mensaje con un id ya procesado se ignora (D6) |
| `Name` | `string` | Tipo del evento: `PedidoCreado` |
| `Version` *(nuevo)* | `int?` | Versión del contenido; sin valor = 1 |
| `Content` | el evento | Los campos de la tabla de abajo |
| `Metadata.CorrelationId` | `string` | Une todos los mensajes de una misma operación |
| `Metadata.CreatedUtc` | `DateTime` | Cuándo ocurrió el hecho |
| `Metadata.Traceparent` *(nuevo)* | `string?` | Traza W3C: una petición se sigue de punta a punta (D12) |

## Reglas de versión (D10)
1. **Agregar un campo opcional** es compatible: la versión no cambia.
2. **Cualquier otro cambio** (quitar, renombrar, cambiar el tipo, volver obligatorio) crea una **versión nueva**. Quien publica emite la nueva; los consumidores leen las dos mientras queden mensajes de la vieja.
3. Cada evento tiene **ejemplos grabados** de cada versión, y una prueba de contrato los lee en cada build.
4. Un consumidor que recibe una versión que no conoce **no la descarta**: va a la cola de muertos y avisa.

## Eventos de integración por contexto
Cada contexto publica en su exchange `musa.<contexto>` (tipo *topic*), con la clave de enrutado `<Name>.v<Version>`. Los exchanges de hoy (`products.exchange`, `order.exchange`…) siguen vivos hasta que sus flujos migren.

| Contexto | Evento | Contenido (v1) | Lo consumen |
|---|---|---|---|
| Organización | `PaisCreado`, `PaisModificado` | `PaisID`, `CodigoPais`, `NombrePais`, `Continente` | Clientes (copia), Reportes |
| | `SucursalAbierta`, `SucursalModificada` | `SucursalID`, `NombreSucursal`, `Ciudad`, `PaisID`, `DireccionCompleta`, `Activo` | Ventas (copia), Reportes |
| | `EmpleadoContratado`, `EmpleadoModificado` | `EmpleadoID`, `Nombre`, `Apellido`, `Email`, `SucursalID`, `FechaIngreso`, `Cargo`, `Activo` | Ventas (copia), Reportes |
| Clientes | `TipoClienteCreado` | `TipoClienteID`, `NombreTipo`, `Descripcion?` | Reportes |
| | `ClienteRegistrado`, `ClienteModificado` | `ClienteID`, `Nombre`, `Apellido`, `Email`, `Telefono?`, `PaisID`, `Ciudad`, `TipoClienteID`, `FechaRegistro`, `Activo` | Ventas (copia), Notificaciones, Reportes |
| Catálogo | `CategoriaCreada` | `CategoriaID`, `NombreCategoria`, `Descripcion?` | Reportes |
| | `ProductoCreado`, `ProductoModificado` | `ProductoID`, `CodigoProducto`, `NombreProducto`, `CategoriaID`, `Precio`, `Stock`, `Descripcion?`, `Activo` | Ventas (copia), Reportes |
| | `PrecioCambiado` | `ProductoID`, `PrecioAnterior`, `PrecioNuevo` | Ventas (copia), Reportes |
| | `StockCambiado` | `ProductoID`, `StockAnterior`, `StockNuevo`, `Motivo` (`Reserva`, `Liberacion`, `Ajuste`), `PedidoID?` | Reportes |
| | `ProductoRetirado` | `ProductoID` | Ventas (copia), Reportes |
| Ventas | `PedidoCreado` | `PedidoID`, `ClienteID`, `SucursalID?`, `EmpleadoID?`, `FechaPedido`, `Estado`, `Total`, `Notas?`, `Envio? { Calle, Ciudad, Pais }`, `Lineas [ { DetalleID, ProductoID, Cantidad, PrecioUnitario } ]` | Notificaciones, Reportes |
| | `PedidoPagado`, `PedidoDespachado`, `PedidoCompletado` | `PedidoID`, `Fecha` | Notificaciones, Reportes |
| | `PedidoCancelado` | `PedidoID`, `Fecha`, `Motivo` | Notificaciones, Reportes |
| | `PedidoFallido` | `PedidoID`, `Fecha`, `Motivo` | Reportes |
| Suscripciones | `SubscriptionDto`, `UnSubscriptionDto` | Como hoy (`Email`) | Subscriptions.Consumer |

Los montos son `decimal` con 2 decimales; las fechas, UTC en ISO 8601. `Estado` viaja con el texto de Musa (D14): `En proceso`, `Pagado`, `Enviado`, `Completado`, `Cancelado`, `Fallido`.

## Event store de Ventas (interno)
| Evento | v1 (hoy, 223 guardados) | v2 |
|---|---|---|
| `OrderCreated` | `Delivery`, `PaymentInformation` (**tarjeta en claro**), `Products [ { ProductId, Quantity } ]` | `PedidoID`, `ClienteID`, `SucursalID?`, `EmpleadoID?`, `FechaPedido`, `Lineas` con su `PrecioUnitario`, `Total`, `Envio?`, `Notas?`. **Sin datos de pago** (D13) |
| `OrderPaid`, `OrderDispatched`, `OrderCompleted` | Sin campos | + `Fecha` (opcional: compatible) |
| `OrderCancelled` *(nuevo)* | — | `Fecha`, `Motivo` |
| `OrderFailed` *(nuevo)* | — | `Fecha`, `Motivo` |

El `AggregateId` (Guid) de un pedido v2 se deriva de su `PedidoID` (D8); los pedidos v1 conservan el suyo. Quitar la tarjeta de los eventos v1 es un riesgo abierto: se resuelve antes de la nube (hoja K.7).

## Llamada síncrona de la saga (D5)
| Operación | Petición | Respuestas |
|---|---|---|
| `POST /api/catalogo/reservas` | `{ PedidoID, Lineas [ { ProductoID, Cantidad } ] }` | `201` todas reservadas, con el precio de hoy de cada producto (la foto). `409` alguna sin stock: no reserva **ninguna**. `200` si ese `PedidoID` ya estaba reservado (idempotente) |
| `DELETE /api/catalogo/reservas/{PedidoID}` | — | `204` liberada, o ya no existía (idempotente) |

## Rutas HTTP por contexto
| Contexto | Lectura | Escritura |
|---|---|---|
| Catálogo | `GET /api/catalogo/productos`, `/{id}`, `/categorias` | `POST`/`PUT /api/catalogo/productos`, `PUT …/{id}/precio`, `PUT …/{id}/stock` (ajuste con motivo), `POST …/{id}/retirar`, `POST /api/catalogo/categorias` |
| Ventas | `GET /api/ventas/pedidos/{id}` | `POST /api/ventas/pedidos` (con la cabecera `Idempotency-Key`), `POST …/{id}/pagar`, `…/despachar`, `…/completar`, `…/cancelar` |
| Clientes | `GET /api/clientes/clientes/{id}`, `/tipos` | `POST`/`PUT /api/clientes/clientes` |
| Organización | `GET /api/organizacion/paises`, `/sucursales`, `/empleados` | `POST`/`PUT` de cada uno |
| Reportes | `GET /api/reportes/…` por el gateway privado | Ninguna |

Errores en ProblemDetails. Una transición de estado inválida o una reserva sin stock dan `409`; una regla de datos rota da `400` con el campo. Las rutas de hoy (`product-ms/`, `order-ms/`, `/product`, `/order/…`) siguen vivas y responden con la cabecera `Deprecation` hasta que su flujo migre y se retire de `flujos.sh` de forma explícita.
