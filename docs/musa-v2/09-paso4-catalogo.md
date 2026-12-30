# Paso 4 · Catalog

[← Scattered v2](README.md) · [Contratos](05-contratos.md) · [Arquitectura](06-arquitectura.md)

**Iniciado el 29/12/2026**, con D22. El primer contexto de Musa construido sobre la mensajería confiable del paso 3.

**D22 · Catalog nace como un servicio nuevo** (`Scattered.Services.Catalog`) sobre `musa_catalog` en SQL Server, con su usuario `musa_catalog_app`. Es la fase *expandir* de expandir → migrar → contraer: Products (MySQL + Mongo) sigue vivo con sus flujos; retirarlo es parte de cuando Sales use Catalog. La alternativa, transformar Products por dentro, rompía de una vez los flujos de hoy.

| # | Qué | Puerta |
|---|---|---|
| **4.1** | Servicio, SQL Server con su usuario, credenciales en Vault desde `.env`, Consul, `/health` con la base, `GET` de productos y categorías | Los 39 productos y 8 categorías de SQLDeep |
| **4.2** | Escrituras con outbox (crear, editar, precio, stock, retirar) y eventos a `musa.catalog` | `R-codigo-precio-stock` activa |
| **4.3** | Reserva atómica, idempotente por `OrderId`, que vence a los 15 min; nunca en un gateway | `R-reserva-atomica`, `A-ultima-unidad`, `R-reserva-vence` activas |
| **4.4** | Línea base y caos con Catalog | `verificar.sh` y `caos.sh` en verde |

Para el paso 6 (dependen de Sales): confirmar la reserva con `OrderCreated` y `ReservationLost`.

## Avance
| # | Estado | Resultado |
|---|---|---|
| 4.1 | **Hecho** | `Scattered.Services.Catalog` (:60330): `AddSqlServer<T>` lee la dirección de Consul y el usuario de Vault (`secret/sqlserver-catalog`, cargado por `levantar.sh` desde el `.env`). `/health` incluye la base. `GET /api/catalog/products`, `/products/{id}` (404 en ProblemDetails) y `/categories` devuelven los 39 productos y las 8 categorías; SQL Server confirma la sesión de `musa_catalog_app` |
| 4.2 | **Hecho** | Contratos `Musa.Contracts.Catalog` (anexo) al exchange `musa.catalog` con la clave `Name.vVersion`. Dominio puro (`Domain/Reglas.cs`): código y nombre obligatorios, precio y stock ≥ 0, un ajuste nunca deja un negativo y lleva motivo; 9 pruebas, `R-codigo-precio-stock` **activa**. Outbox en `musa_catalog`, en la misma transacción que el cambio (dentro de la execution strategy de EF). **En vivo:** crear 201, código repetido 409, precio negativo / categoría inexistente / stock negativo / ajuste sin motivo 400, precio, stock y retiro 200, inexistente 404; los 4 eventos salieron en orden y con traza; los rechazos no publicaron nada. *Nota:* SQL Server saltó el IDENTITY a 1001 tras un reinicio (caché de identidad); `datos.sh` ya tolera huecos |
| 4.3 | **Hecho** | Tablas `Reservations` y `ReservationLines` (con el precio del día). `POST /api/catalog/reservations`: un `UPDATE … WHERE Stock + delta >= 0` por línea, en orden de `ProductId` y en una transacción; si una línea no alcanza, no se reserva ninguna (409). Idempotente por `OrderId` (repetida → 200 con la misma reserva; vencida o liberada → 409). `DELETE …/{orderId}` libera y es idempotente (204). Barrido cada 30 s: las pendientes vencidas pasan a `Expired` y devuelven el stock. Cada movimiento publica `StockChanged` (`Reservation`/`Release`). **Sin ruta en ningún gateway.** 8 pruebas: 5 puras y 3 de integración contra el servicio real (`[Trait Integration]`; CI no las corre, `verificar.sh` sí). `R-reserva-atomica`, `R-reserva-vence` y `A-ultima-unidad` **activas**; `A-reserva-vence-al-confirmar` pasa al paso 6. **En vivo:** reserva de 900 s; con el plazo adelantado, el barrido devolvió el stock en 24 s. *Fallo encontrado:* EF insertaba las líneas antes que la reserva (FK); se arregló declarando la relación en el modelo |
| 4.4 | **Hecho** | `flujos.sh` suma 11 comprobaciones de Catalog (51/51), incluida «la reserva NO está en el gateway → 404» con API key válida. `caos.sh` crea también productos en Catalog con RabbitMQ caído y exige que cada uno exista y que su `ProductCreated` haya salido del outbox exactamente una vez: N=6 → 0 perdidos y 0 duplicados; la autoprueba sigue detectando la pérdida provocada. *Fallo de la prueba, no del sistema:* la primera versión buscaba el evento con `LIKE` y las comillas anidadas la rompían; ahora usa `JSON_VALUE` |

**Paso 4 completo (29/12/2026).** Catalog vive al lado de Products con 13 reglas activas con prueba. Pendiente para el paso 6, con Sales: confirmar la reserva al recibir `OrderCreated`, `ReservationLost` y `A-reserva-vence-al-confirmar`; después, retirar Products (contraer).
