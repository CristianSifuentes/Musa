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
