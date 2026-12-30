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
