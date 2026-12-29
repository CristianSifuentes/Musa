# Estación 3 · Auditoría: qué hay y qué se hace con cada pieza

[← Scattered v2](README.md) · [Estación 2](02-descubrimiento.md)

La auditoría se hace con números, no con intuiciones. Tiene tres tablas: la plataforma de Scattered, los datos de SQLDeep y las operaciones que el sistema tiene que atender.

## 1 · La plataforma de Scattered (rama `integration-flow`, commit `8b1696f`)
Leyenda de la decisión:
- **Conservar:** se queda como está.
- **Evolucionar:** se queda y se cambia por dentro, sin romper a quien la usa.
- **Retirar:** sale de forma gradual (expandir → migrar → contraer).

| Pieza | Estado medido | Decisión | Por qué |
|---|---|---|---|
| Gateway público YARP (`API.Public`) | Yarp 1.1.2 (2021); rutas `order-ms/`, `product-ms/`, `/subscribe` | **Evolucionar** | Rutas nuevas por contexto; las viejas siguen con aviso de obsolescencia |
| Gateway privado (`API.Private`) | API key (401 ya arreglado), rate limiting, ruta `reports/` hacia Orders | **Evolucionar** | `reports/` pasa a apuntar a **Reportes**: el gancho ya existe |
| RabbitMQ | Imagen 3.8.34 (sin soporte); cliente 6.2.2; exchanges de dominio e integración, cola de mensajes muertos | **Evolucionar** | Subir a 4.x; agregar outbox e inbox; `product-queue` no tiene consumidor |
| `Shared.Communication` (publishers y consumers) | Sin outbox, sin idempotencia; mensajes con Newtonsoft 13.0.1 | **Evolucionar** | Es donde viven la entrega confiable y los contratos versionados |
| Consul (descubrimiento) | Imagen `latest`; 14 registros a mano y no persistentes; sin health checks | **Conservar** en local | Detrás de `IServiceDiscovery`: en la nube se reemplaza por el DNS de la plataforma |
| Vault (secretos) | Imagen `latest`; secretos KV de RabbitMQ, MySQL y Mongo; usuarios dinámicos | **Conservar** en local | Detrás del gestor de secretos: en la nube, Key Vault |
| MySQL (escritura de Products) | 8.0; proveedor `MySql.EntityFrameworkCore` 6.0.0 (el de .NET 6) | **Retirar** | El dominio nuevo va en SQL Server (decisión D2); Products migra al pasar a Catálogo |
| MongoDB (vista de Products, event store de Orders, `ProductName`) | `mongo:latest`; driver 2.19.0 | **Conservar** | Vista de lectura del catálogo y event store de Ventas: ahí aporta |
| Products (Api.Write, Api.Read, Consumer) | CQRS: MySQL + Mongo; creación sin outbox | **Evolucionar → Catálogo** | Conserva su CQRS; cambia el modelo |
| Orders (API, Consumer) | Event sourcing en Mongo; tarjeta y CVV en claro; transiciones sin validar; los cambios de estado no publican eventos | **Evolucionar → Ventas** | Conserva el event sourcing; adopta el modelo de Musa |
| Subscriptions (API, Consumer) | Funciona (3 arreglos en esta rama); los handlers solo escriben en consola | **Conservar** y luego conectar con Clientes | — |
| Emails | Stub que devuelve `true` | **Evolucionar → Notificaciones** | Reacciona a los pedidos |
| Graylog + Elasticsearch + mongo_graylog | Elasticsearch reserva 1 GB; tumbó RabbitMQ por falta de memoria | **Retirar del perfil `nucleo`** | Los logs pasan por OpenTelemetry; Graylog queda como perfil opcional |
| OTel collector, Prometheus, Grafana, Zipkin | Sin uso real fuera de Aspire (falta `OTEL_EXPORTER_OTLP_ENDPOINT`); imágenes `latest` | **Evolucionar** | Perfil `observabilidad` con versiones fijas |
| Aspire AppHost | 13.6.5; solo levanta Products | **Evolucionar** | Que orqueste todo: es la ruta directa a la nube (`azd`) |
| .NET | 23 proyectos en `net8.0` (fuera de soporte desde nov. 2026) y 1 en `net7.0` (`Shared.Api`, huérfano) | **Evolucionar → .NET 10 LTS** | Soporte hasta nov. 2028 |
| Imágenes de contenedor | **No hay ningún Dockerfile** | **Crear** | Sin imágenes no hay despliegue en ninguna nube |
| Swashbuckle | 6.1.5 y 6.4.0 mezclados | **Evolucionar** | Versiones centralizadas (`Directory.Packages.props`) |

## 2 · Los datos de SQLDeep
| Tabla | Filas | Contexto dueño | Escrituras esperadas | FK que salen del contexto |
|---|---:|---|---|---|
| `Paises` | 12 | Organización | Casi nunca | — |
| `Sucursales` | 20 | Organización | Rara vez | — (`PaisID` es interna) |
| `Empleados` | 40 | Organización | Altas y bajas de personal | — (`SucursalID` es interna) |
| `TiposCliente` | 4 | Clientes | Casi nunca | — |
| `Clientes` | 100 | Clientes | Altas y cambios de datos | **`PaisID` → Organización** |
| `Categorias` | 8 | Catálogo | Rara vez | — |
| `Productos` | 39 | Catálogo | Precio y stock, a menudo | — (`CategoriaID` es interna) |
| `Pedidos` | 200 | Ventas | La escritura principal | **`ClienteID` → Clientes**, **`SucursalID` y `EmpleadoID` → Organización** |
| `DetallePedidos` | 597 | Ventas | Con cada pedido | **`ProductoID` → Catálogo** |
| **Total** | **1 020** | | | **5 FK cruzan contextos** |

**Las 5 FK cruzadas** son el problema central de la distribución: hoy la base garantiza que un pedido apunte a un cliente, una sucursal, un empleado y un producto que existen; con una base por contexto, nadie lo garantiza. Cada una se reemplaza por una **copia local alimentada por eventos**, el patrón que Scattered ya usa con `ProductName`. La validación pasa a ser «existe en mi copia local», y la frescura de la copia es un riesgo con su respuesta (estación 4).

## 3 · Las operaciones (los «tipos de solicitud»)
| Operación | Volumen real en SQLDeep | Contextos que toca | ¿Entrada ordenable? | Criticidad |
|---|---|---|---|---|
| Crear pedido | 200 en 2 años (≈ 0,3 al día) | Ventas, Catálogo (stock), Clientes y Organización (copias) | Sí: comando con esquema | **Alta**: mueve stock |
| Cambiar estado del pedido | ≈ 1 o 2 por pedido | Ventas, Catálogo (si se cancela), Notificaciones | Sí | Alta |
| Cambiar precio o stock | Sin registro histórico | Catálogo; Reportes (proyección) | Sí | Media |
| Altas y cambios de maestros | 176 filas de referencia en total | Organización, Clientes; las copias en los demás | Sí | Baja |
| Consultas de negocio (los 100 ejercicios) | 100 preguntas tipo | Reportes | Sí | Media |
| Suscribirse a novedades | Flujo vivo de Scattered | Subscriptions | Sí | Baja |

**Lo que dicen estos números:** con ≈ 0,3 pedidos al día, **el volumen no justifica distribuir**; un monolito los atendería sin esfuerzo. La distribución se justifica por el objetivo de aprendizaje y por la evolución hacia la nube (estación 1), y así queda escrito. La consecuencia práctica es no partir más de lo que el dominio pide: un servicio por contexto, nunca uno por tabla.

## Puerta de salida
- [x] Cada operación tiene sus contextos y su criticidad.
- [x] Los volúmenes suman el total real de los datos (1 020 filas).
- [x] Cada pieza de la plataforma tiene una decisión con su porqué.
