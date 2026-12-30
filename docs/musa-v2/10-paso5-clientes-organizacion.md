# Paso 5 · Customers + Organization

[← Scattered v2](README.md) · [Contratos](05-contratos.md) · [Arquitectura](06-arquitectura.md)

**Hecho el 29/12/2026.** Dos contextos en **un proceso** (D20, por la memoria del Mac): `Scattered.Services.Customers` (:60340). Cada contexto conserva lo suyo: su base (`musa_customers`, `musa_organization`), su usuario, su outbox, su exchange (`musa.customers`, `musa.organization`) y su espacio de nombres; nada de uno usa el `DbContext` del otro. Separarlos después es mover una carpeta a otro proceso, sin tocar contratos.

| # | Qué | Resultado |
|---|---|---|
| 5.1 | Relevo por contexto | `OutboxRelay<TMessage, TStore>` con su exchange, y `IExchangePublisher` en el publicador de RabbitMQ: un proceso publica cada outbox en el exchange de su contexto. Los usos de antes no cambian. Prueba nueva en `TestOutbox` |
| 5.2 | Servicio y lecturas | `/health` con las dos bases; `GET /api/customers/customers/{id}`, `/customer-types`, `/api/organization/countries`, `/branches`, `/employees`: 4 tipos, 12 países, 20 sucursales, 40 empleados de SQLDeep. SQL Server muestra las sesiones de `musa_customers_app` y `musa_organization_app` |
| 5.3 | Escrituras con outbox | `POST`/`PUT` de clientes, países, sucursales y empleados (nunca se borra), con los eventos del anexo. **En vivo:** 201/200; email repetido 409; email inválido, tipo o país inexistente, código de país en minúsculas e ingreso futuro 400; inexistente 404. Los 5 eventos salieron, cada uno por el exchange de su contexto |
| 5.4 | Reglas y línea base | 4 reglas nuevas **activas** (`R-emails-unicos`, `R-datos-de-cliente`, `R-codigo-de-pais`, `R-datos-de-empleado`): 15 pruebas puras + 2 de integración (email repetido → 409, en cada base). `flujos.sh` 58/58; `caos.sh` registra clientes con RabbitMQ caído: 0 perdidos, 0 duplicados |

**Decisión de alcance:** la copia local de países en Customers (D4) se construye en el paso 6 junto con las copias de Sales (clientes, sucursales, empleados y productos), con el mismo mecanismo: consumer + inbox sobre SQL Server. Mientras tanto, `CountryId` de un cliente no se valida contra Organization (no hay FK entre bases, D3).

Memoria con 12 servicios: procesos .NET 1889 de 2560 MiB.
