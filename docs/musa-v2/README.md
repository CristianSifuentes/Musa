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
Lo que ya estaba roto antes de empezar. Se anota aquí para no confundirlo con una regresión, y se arregla en su propio commit:

| Encontrada en | Qué | Por qué |
|---|---|---|
| Paso 1.2 | `SubscriptionControllerTest` falla con 500, antes y después del cambio | `WebApplicationFactory` no aplica `launchSettings.json`, así que al servicio no le llega `VAULT-TOKEN`: es el arreglo 1 de Subscriptions, que faltó en las pruebas |
| Paso 1.2 | Advertencia `NETSDK1206` (`SQLitePCLRaw`, `alpine-x64`) en 8 proyectos, antes y después | Llega de forma transitiva por `AspNetCore.HealthChecks.UI` 6.0.4; se revisa al actualizar paquetes (paso 1.4) |
| Paso 1.3 | **14 paquetes con vulnerabilidades conocidas** (1 crítica, 7 altas, 6 moderadas), que ya estaban con net8.0. Con net10.0, NuGet audita también las dependencias transitivas y los destapó | Origen: `AspNetCore.HealthChecks.UI` 6.0.4 trae 8 (AutoMapper, KubernetesClient, YamlDotNet, SQLitePCLRaw, JWT…); `MongoDB.Driver` 2.19 trae SharpCompress y Snappier; `HealthChecks.MySql` trae MySqlConnector 2.0; `Microsoft.AspNetCore.Mvc` 2.2 trae Cryptography.Xml; los OpenTelemetry 1.7–1.8 traen OpenTelemetry.Api 1.8.0; `Aspire.Hosting.AppHost` y `MySql.EntityFrameworkCore` traen System.Drawing.Common 4.7.0 (crítica). **Se resuelven en el paso 1.4**; mientras tanto, `NuGetAuditMode=direct` en `Directory.Packages.props`, marcado como temporal |
| Paso 1.3 | Una corrida de la línea base dio 20/35: la primera escritura de producto no obtuvo respuesta HTTP y todo lo que dependía de ella falló en cascada. No llegó a la base (no quedó ningún producto huérfano) | **No se reprodujo** en tres arranques en frío completos (35/35 cada uno; primera escritura en 0,6 s). `flujos.sh` ahora muestra el error exacto de `curl` cuando no hay respuesta, para diagnosticarlo si vuelve |
