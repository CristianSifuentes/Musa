# Paso 6 · Sales

[← Scattered v2](README.md) · [Contratos](05-contratos.md) · [Arquitectura](06-arquitectura.md)

**Iniciado el 29/12/2026**, con D23: Sales nace al lado de Orders (expandir), sobre `musa_sales`, con el event sourcing de Scattered (D7) y su proyección relacional.

| # | Qué | Puerta |
|---|---|---|
| **6.1** | Copias locales (D4): clientes, sucursales, empleados y productos en Sales; países en Customers. Consumers en el mismo proceso, inbox en SQL Server | `R-copias-locales`, `R-pais-conocido` activas |
| **6.2** | Crear pedido: saga (reserva en Catalog), `Idempotency-Key`, mostrador o en línea, total = suma de líneas, `OrderCreated` a `musa.sales`, proyección a `Orders`/`OrderLines` | `R-mostrador-o-en-linea`, `R-total-suma-lineas`, `A-idempotency-key-*`, `A-tarjeta-en-notas` activas |
| **6.3** | Estados: pagar, despachar con guía, completar, cancelar (devuelve el stock) | `R-estados-en-orden`, `R-cancelar-antes-de-despacho`, `R-despachar-con-guia` activas |
| **6.4** | Catalog confirma la reserva con `OrderCreated`; `ReservationLost`; línea base y caos | `A-reserva-vence-al-confirmar` activa; `verificar.sh` y `caos.sh` en verde |

Retirar Products y Orders (contraer) queda para después del paso 6, de forma explícita.

## Avance
| # | Estado | Resultado |
|---|---|---|
| 6.1 | **Hecho** | Tablas `CustomersCopy`, `BranchesCopy`, `EmployeesCopy`, `ProductsCopy` e `Inbox` en `musa_sales`; `CountriesCopy` e `Inbox` en `musa_customers`. Arrancan con una **foto** de cada dueño (`contextos/copias.sql`, la corre `cargar.sh` como sa después de cargar todo: la única lectura entre bases, y la hace un operador) y desde ahí las mantienen los eventos. Colas `sales-copies` y `customers-countries` con su cola de muertos. `SqlServerInbox<TDb>` en Shared.Setup. Un cambio sobre un producto que la copia no tiene es un error visible (reintentos → cola de muertos), no un dato inventado. Customers rechaza (400) un cliente en un país que su copia no conoce. 5 ejemplos reales de eventos de Musa en las pruebas de contrato. **En vivo:** producto creado, con precio cambiado y retirado, en la copia en 1 s; el inbox de SQL Server ignora una segunda entrega con el mismo `MessageIdentifier` |
| 6.2 | **Hecho** | `POST /api/sales/orders` con `Idempotency-Key` (obligatoria; la misma en 24 h → el mismo pedido, 200). Reglas puras (`Domain/Pedido.cs`): mostrador o en línea, nunca a medias; líneas no vacías, positivas y sin repetir; total = suma de las líneas con el precio que devuelve la reserva (D16); `Notes` sin tarjetas (Luhn). Copias locales: lo desconocido → 404, lo inactivo → 400. `OrderId` y `OrderLineId` de las secuencias (201 y 598, D8), con un `Guid` derivado de ida y vuelta. Reserva en Catalog: 2 s por intento, 2 reintentos (1 s y 2 s); sin stock → 409 y la clave se olvida; si falla después de reservar, libera la reserva (compensación). El pedido y su `OrderCreated` de integración, en una sola escritura de la colección `EventsSales` (D21); el relevo publica en `musa.sales` y la proyección los escribe en `Orders`/`OrderLines`. 6 reglas **activas**, con 22 pruebas puras y 1 de integración. `flujos.sh` 76/76. **Fallos encontrados:** SQL Server no admite `NEXT VALUE FOR` dentro de la subconsulta con la que EF compone un `SqlQuery` (se pide con un comando directo); y las pruebas reservaban del producto 1 de SQLDeep, lo que cambió su stock y lo detectó `datos.sh` (ahora usan solo productos propios) |

| 6.3 | **Hecho** | `POST /api/sales/orders/{id}/pay`, `/dispatch` (`{ trackingNumber }`, obligatorio), `/complete`, `/cancel` (`{ reason? }`). Las transiciones son del dominio puro (la tabla de D14); 409 si no valen, 400 sin guía, 404 si no existe. Cada cambio guarda su evento y su mensaje de integración en una sola escritura (D21); dos cambios a la vez: el event store rechaza la versión repetida y el segundo recibe 409. El motivo de una cancelación tampoco guarda tarjetas. La proyección pone `Status` y `TrackingNumber` en `Orders`. `R-estados-en-orden` y `R-despachar-con-guia` **activas** (11 pruebas). Devolver el stock al cancelar lo hace Catalog con `OrderCancelled` (6.4): una compensación se decide por evento (estación 6, sección 2). `flujos.sh` 86/86. *Corregido antes de comitear:* un primer borrador pasaba la hora del cambio por un campo estático, inseguro con dos peticiones a la vez |

**Diferencia con el anexo (a revisar por el decisor):** el anexo describe un solo event store con `OrderCreated` v1 (los 223 de Orders) y v2. Con D23, Sales escribe en su propia colección: si compartiera la de Orders, el relevo de Orders también publicaría los eventos de Sales, en `order.exchange`. Los v1 se quedan con Orders y se retiran con él.

**Hasta el 6.4:** Catalog todavía no confirma la reserva al recibir `OrderCreated`, así que vence a los 15 minutos aunque el pedido exista. Si Catalog no responde, el pedido no se crea (503) en lugar de quedar `Failed` como dice la arquitectura: no hay precios con qué crearlo. Se revisa en el 6.4.

**Riesgo anotado:** cuando haya ventas reales de productos de SQLDeep, su stock cambiará y `datos.sh` lo marcará. Antes de eso, la comprobación de `Products` tiene que separar la historia (el catálogo) del inventario de hoy.
