# Paso 3 · Mensajería confiable

[← Scattered v2](README.md) · [Contratos](05-contratos.md) · [Arquitectura](06-arquitectura.md)

**Aprobado por el decisor el 29/12/2026**, con D21. Meta del paso (función de aptitud «Entrega confiable»): **apagar RabbitMQ en medio de la operación no pierde ni duplica ningún mensaje.** Es el cimiento de los pasos 4 a 8: ningún servicio nuevo cumple «no perder ni duplicar» sin esto.

## Sub-pasos
Cada uno es un commit atómico; `verificar.sh` en verde en todos.

| # | Qué | Puerta |
|---|---|---|
| **3.1** Sobre v2 | `Version` y `Traceparent` opcionales en el sobre ([anexo](05-contratos.md#sobre-de-todo-mensaje-v2)); quien publica los llena, quien consume tolera que falten | Los consumers de hoy no cambian; `flujos.sh` en verde |
| **3.2** Pruebas de contrato | Ejemplos grabados de los mensajes de hoy (`ProductCreated`, `ProductUpdated`, `OrderResponse`, `SubscriptionDto`), v1 y v2 | Se leen al 100 %, en el CI |
| **3.3** Inbox | Cada consumer registra el `MessageIdentifier` procesado e ignora los repetidos | Entregar dos veces = un solo efecto |
| **3.4** Outbox | Products (MySQL): tabla de outbox en la misma transacción de EF. Orders (Mongo): el event store es el outbox (D21). Un relevo publica lo pendiente | Apagar RabbitMQ no pierde nada |
| **3.5** Cola de muertos | Script del operador para listar y reenviar (AA3) | Reenviar exige confirmación escrita |
| **3.6** `product-queue` | Resolver la cola sin consumidor | Ningún mensaje se acumula sin dueño |
| **3.7** Caos | `caos.sh`: apaga RabbitMQ durante N operaciones y cuenta | **0 perdidos, 0 duplicados** |
| **3.8** Reglas con su prueba | Script que compara los identificadores de reglas con las pruebas | Dentro de `verificar.sh` |

Orden: 3.1 y 3.2 primero (compatibles, sin riesgo); 3.3 y 3.4 son el corazón; 3.7 es la prueba de que todo funciona.

## Avance
| # | Estado | Resultado |
|---|---|---|
| 3.1 | **Hecho** | El sobre lleva `Version` (del atributo `[ContractVersion(n)]`, 1 por defecto) y `Metadata.Traceparent` (la traza W3C actual). Compatible en los dos sentidos: 6 pruebas `R_sobre_v2_…` (un mensaje v1 se lee con el sobre nuevo; un consumer viejo lee el sobre nuevo). En vivo: 37/37, y un mensaje publicado desde HTTP lleva su traza (`00-829c…-03`) |

| 3.2 | **Hecho** | `Scattered.Tests.Contracts`: 7 ejemplos **capturados de RabbitMQ** (`ProductCreated`, `ProductUpdated` de dominio e integración, `OrderResponse`, `SubscriptionDto`, `UnSubscriptionDto`, y un `ProductUpdated` con el sobre anterior), cada uno con su cabecera `Type`. 22 pruebas: la cabecera resuelve, el ejemplo se lee con el tipo actual y ningún campo grabado se pierde. **Mutaciones detectadas:** renombrar `ProductId` (3 fallas) y renombrar `ProductCreated` (3 fallas). `tools/operacion/capturar-mensajes.sh` repite la captura para un contrato nuevo |
| 3.3 | **Hecho** | `IInbox` en `Shared.Communication`, consultado por `HandleMessage` antes de cada handler: un `MessageIdentifier` ya procesado se confirma y se ignora. **Primero el efecto, después la marca.** Products.Consumer y Orders.Consumer usan `MongoInbox` (colección `Inbox`, vence a los 30 días, un solo `MongoClient`); los demás, el inbox en memoria. 4 pruebas (mutación detectada: sin consultar el inbox falla). En vivo: el mismo mensaje dos veces = un solo efecto, ahora comprobado en `flujos.sh` (39/39) |
| 3.4a | **Hecho** | Relevo del outbox en `Shared.Communication` (`OutboxMessage`, `IOutboxStore`, `OutboxRelay`): publica lo pendiente en orden, marca solo lo que RabbitMQ confirma y, si falla, no marca ni salta y reintenta (2 s… 30 s). **Publisher confirms** en el publicador: antes se publicaba sin confirmación del broker. Products guarda el producto y su fila de `Outbox` en **una transacción de MySQL**; la tabla se crea al arrancar si falta. 3 pruebas del relevo. **En vivo, con RabbitMQ apagado:** crear un producto dio 201 (antes, 500 y el mensaje perdido), el mensaje quedó pendiente, el relevo intentó 4 veces y, al prender RabbitMQ, el producto llegó a la vista de lectura en 19 s con stock y precio exactos |
| 3.4b | **Hecho** | Orders: **el event store es el outbox** (D21). El documento del evento lleva su mensaje en un campo `Outbox` (atómico sin transacción); `MongoEventStoreOutbox` se lo entrega al mismo relevo del 3.4a. Los eventos viejos no tienen el campo y no se republican. **Trazas:** `HandleMessage` abre una actividad hija del `Traceparent` recibido, así que lo que publica un consumer sigue en la misma traza (resuelve el pendiente del 3.1). **En vivo, con RabbitMQ apagado:** el pedido se creó (201) y no llegó; al prender RabbitMQ llegó una sola vez a los 6 s. **Encontrado en vivo:** Mongo guarda la propiedad `Id` de un subdocumento como `_id`, y el lector buscaba `Id` (las pruebas unitarias usan un almacén falso y no podían verlo) |
| 3.5 | **Hecho** | Tres huecos encontrados al empezar: (1) un mensaje que fallaba se reintentaba **para siempre**, sin espera; (2) la cola de muertos solo tenía enlace para `subscription`: un mensaje muerto de cualquier otra cola **se perdía** (y `order-queue` y `product-queue` comparten la clave `external`); (3) un mensaje ilegible (**veneno**) bloqueaba su cola. Arreglos: una política por cola con `dead-letter-routing-key` = su nombre y un enlace a su `.dead-letter` (en `definitions.json` y aplicado en vivo); el receptor reintenta 5 veces (1, 2, 4, 8 s) y luego rechaza, y un mensaje ilegible va directo, sin reintentos. `tools/operacion/cola-muertos.sh`: `listar` (origen, motivo, antigüedad, reenvíos) y `reenviar <id>` (confirmación escrita, respaldo en `logs/`, solo ese mensaje vuelve a su destino, los demás quedan en orden). **En vivo:** el veneno fue directo; el handler que falla, a los 5 intentos; reenviar devolvió el mensaje y el consumer lo volvió a rechazar. RabbitMQ 4 no acepta un historial `x-death` de un cliente, así que los reenvíos se cuentan en la cabecera `x-reenvios` |
| 3.6 | **Hecho** | `product-queue` **eliminada**: recibía cada `ProductUpdated` de integración y ningún servicio la consumía (75 acumulados, respaldados en `logs/`). Fuera de `definitions.json` y del broker la cola, su `.dead-letter`, su política y sus enlaces. Orders sigue recibiendo los cambios por `order-queue` (probado: editar un producto actualiza su copia `ProductName`). Un consumidor futuro (Reportes) declarará su propia cola, como dice el anexo de contratos. Mapa actualizado |
**Pendiente que dejó el 3.1 (resuelto en el 3.4b):** el consumer no continuaba la traza que recibía.
