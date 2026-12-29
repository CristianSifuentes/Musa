# Scattered v2 · el dominio Musa sobre la plataforma distribuida

Scattered evoluciona **en su lugar** (rama `features/musa-v2`, nacida de `features/integration-flow`) para dejar el dominio de ejemplo (Products, Orders) y adoptar el dominio real de [SQLDeep](https://github.com/CristianSifuentes/SQLDeep): las 9 tablas de Musa, una tienda online de arte en 12 países. Solo se usan dos fuentes: **SQLDeep** (dominio, datos, scripts y los 100 ejercicios) y **Scattered** (la plataforma distribuida). El objetivo es un sistema evolutivo y no disruptivo, que pueda crecer en la nube sin atarse a un proveedor.

El trabajo sigue el *Plan estratégico FDE v2*: diez estaciones, cada una con su entregable y su puerta. No se pasa a la siguiente sin cruzar la puerta.

| Estación | Entregable | Estado |
|---|---|---|
| 1 · Intención | [Ficha de oportunidad](01-intencion.md) | **Firmada** el 28/12/2026 |
| 2 · Descubrimiento | [Bitácora, glosario y alcance](02-descubrimiento.md) | **Confirmada** el 28/12/2026 |
| 3 · Auditoría | [Tabla de auditoría](03-auditoria.md) | Cerrada |
| 4 · Tamaño justo y decisiones | [Registro de decisiones y riesgos](04-decisiones.md) | **Aprobada** el 28/12/2026 (D1–D16) |
| 6 · Arquitectura | [`ARCHITECTURE.md`](../../ARCHITECTURE.md) en la raíz | v0 |
| 7 · Construir, paso 1 · Plataforma | 1.1 [Línea base de no disrupción](../../tools/verificacion/README.md): 35/35 · 1.2 versiones centralizadas (`Directory.Packages.props`) · 1.3 .NET 8 → 10 LTS · 1.4–1.7 paquetes, imágenes, perfiles de compose | 1.1 a 1.3 hechos |
| 8–11 | Blindar, desplegar y medir | Pendiente |

Reglas que gobiernan todo el recorrido:
- **Diagnostica antes de recetar.**
- **Lo que no está escrito está fuera de alcance.**
- **Una decisión que no está escrita no existe.**
- **Un monolito que funciona vale más que microservicios que se caen.**

## Deuda encontrada en el camino
Lo que ya estaba roto antes de empezar. Se anota para no confundirlo con una regresión, y se arregla en su propio commit.

| Encontrada en | Qué | Causa | Estado |
|---|---|---|---|
| Paso 1.2 | `SubscriptionControllerTest` fallaba con 500 | **Verificada en el 1.4:** `TestServer` de `Mvc.Testing` 6.0.2 no implementa `PipeWriter.UnflushedBytes`, que `System.Text.Json` usa desde .NET 8 al escribir la respuesta. (La hipótesis anotada en el 1.2, la falta de `VAULT-TOKEN`, era incorrecta: la prueba usa un publicador falso) | **Resuelta en el 1.4** (`Mvc.Testing` 10.0.16) |
| Paso 1.2 | Advertencia `NETSDK1206` (`SQLitePCLRaw`, `alpine-x64`) en 8 proyectos | La traía `AspNetCore.HealthChecks.UI` 6.0.4 | **Resuelta en el 1.4** (HealthChecks.UI 9.0.0) |
| Paso 1.3 | **14 paquetes con vulnerabilidades conocidas** (1 crítica, 7 altas, 6 moderadas), que ya estaban con net8.0 y que NuGet destapó al auditar las dependencias transitivas | `AspNetCore.HealthChecks.UI` 6.0.4 traía 8; `MongoDB.Driver` 2.19 traía SharpCompress y Snappier; `HealthChecks.MySql` traía MySqlConnector; `Microsoft.AspNetCore.Mvc` 2.2 traía Cryptography.Xml; los OpenTelemetry alpha traían OpenTelemetry.Api 1.8.0; `Aspire.Hosting.AppHost` y `MySql.EntityFrameworkCore` traían System.Drawing.Common (crítica) | **Resuelta en el 1.4**: `dotnet list package --vulnerable --include-transitive` no encuentra ninguna; la auditoría completa vuelve a estar activa |
| Paso 1.3 | Una corrida de la línea base dio 20/35: la primera escritura de producto no obtuvo respuesta HTTP y no llegó a la base | **Causa raíz, encontrada en el 1.4: una fuga de conexiones en los consumers** (ya existía en `integration-flow`). `RabbitMQMessageConsumer` volvía en cuanto se suscribía, sin cerrar nada, y `ConsumerHostedService` lo llamaba en un bucle sin pausa: cada vuelta abría otra conexión. `Orders.Consumer` llegó a **827 conexiones** abiertas en RabbitMQ; el Mac se quedó sin memoria (8,3 de 9,2 GB de swap) y los consumers murieron con `OutOfMemoryException` y un «Stack overflow» sin pila. Los contenedores de observabilidad encendidos solo lo aceleraban | **Resuelta**: el consumo espera a que lo cancelen y cierra canal y conexión (los `#5` y `#6` del código original); una falla espera 5 s y reconecta (`#3`); `PUT …/start` ahora sí reinicia. Medido: 1 conexión por consumer y cola, igual tras 3 corridas y 5 reinicios; 35/35 en las tres. `levantar.sh` avisa si queda menos de 1,5 GB de swap libre |

## Lo que el paso 1.4 dejó fuera a propósito
Sin vulnerabilidades conocidas, pero sin la última versión. Cada uno cambia la API de Scattered y merece su propio paso:

| Paquete | Versión | Disponible | Por qué no ahora |
|---|---|---|---|
| RabbitMQ.Client | 6.2.2 → **6.8.1** | 7.x | La 7 es asíncrona de punta a punta: reescribe publishers y consumers de `Shared.Communication`. Por eso `HealthChecks.Rabbitmq` queda en 8.0.2 (la 9 exige la 7) |
| Aspire.Hosting.AppHost | 13.6.5 | 17.x | Cambio de versión mayor del SDK; entra cuando el AppHost orqueste todo el sistema |
| Yarp.ReverseProxy | 1.1.2 | 2.x | Se revisa al rehacer las rutas del gateway por contexto |
| Swashbuckle, Serilog, Consul, VaultSharp | Las de 2021–2022 | Más nuevas | Sin vulnerabilidades; se actualizan cuando su pieza cambie |
| MongoDB `Guid` | `CSharpLegacy` (subtipo 3) | `Standard` (subtipo 4) | Los 127 eventos guardados están en subtipo 3; pasar a 4 es una migración de datos aparte |
