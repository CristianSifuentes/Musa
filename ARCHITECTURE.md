# ARCHITECTURE.md · Musa v2 (dominio Musa)

> **v1, 29/12/2026: estaciones 1 a 5 firmadas (la [spec](docs/musa-v2/05-spec.md) y sus [contratos](docs/musa-v2/05-contratos.md)); diseño detallado en la [estación 6](docs/musa-v2/06-arquitectura.md). Construido: paso 1 (plataforma) y paso 2 (datos); avance en [`docs/musa-v2/README.md`](docs/musa-v2/README.md).** Describe el destino de la rama `features/musa-v2`; lo que ya existe en `integration-flow` se marca como «hoy». Se actualiza en el mismo commit que cambia la estructura. Recorrido completo: [`docs/musa-v2/`](docs/musa-v2/README.md).

## Propósito
Un sistema distribuido para **Musa**, una tienda de arte con 20 sucursales en 12 países: catálogo, clientes, organización, ventas, notificaciones y reportes, sobre las 9 tablas de [SQLDeep](https://github.com/CristianSifuentes/SQLDeep). Debe evolucionar sin romper lo que ya funciona y poder crecer en la nube sin atarse a un proveedor. El éxito se mide con el criterio firmado en la [estación 1](docs/musa-v2/01-intencion.md#criterio-de-éxito-firmado).

## Qué NO es
- **No es una reescritura:** el proyecto (antes Scattered) evoluciona en su lugar, y las rutas y los flujos de hoy siguen vivos mientras migran.
- **No es un microservicio por tabla:** son 6 contextos.
- **No usa transacciones distribuidas** (2PC) **ni JOIN entre bases.**
- **No guarda datos de pago**, aunque conserva el estado «Pagado» de Musa.
- **No usa Kafka ni Kubernetes en la v1.**
- **No es la fuente de los ejercicios:** SQLDeep sigue siéndolo. Aquí corren los 89 de lectura contra la base de Reportes, como verificación.

## Estilo y mapa de módulos
Un estilo mixto, el más simple coherente con el objetivo:
- **servicios por contexto**, con contratos;
- **orientado a eventos** entre contextos;
- **CQRS** en Catálogo y **event sourcing** en Ventas (las dos fortalezas de Musa).
- **Dentro de cada servicio:** Dominio (reglas puras, sin base de datos ni red) → Aplicación (casos de uso, transacción y outbox) → Infraestructura (SQL Server, Mongo, RabbitMQ, HTTP). Cada regla de negocio se prueba sin contenedores.

| Contexto | Hoy (`integration-flow`) | v2 | Base de datos | Publica |
|---|---|---|---|---|
| Catálogo | `Services/Catalog` (D22, paso 4; convive con `Services/Products` hasta que Sales use Catalog): `Api.Write` y `Api.Read` (CQRS, D55) | Categorías + Productos (escritura relacional, vista Mongo) | `musa_catalog` + Mongo (`musa_catalog_read`) | `ProductCreated`, `ProductUpdated`, `PriceChanged`, `StockChanged`, `ProductRetired`, `ProductReactivated`, `CategoryCreated`, `CategoryUpdated`, `CategoryRetired`, `CategoryReactivated` |
| Ventas | `Services/Orders` (event store en Mongo) | Pedidos de Musa con saga, estados validados y proyección relacional | event store Mongo + `musa_sales` (proyección) | `OrderCreated`, `OrderPaid`, `OrderDispatched`, `OrderCompleted`, `OrderCancelled`, `OrderFailed` (contratos de integración; el event store guarda sus propios `OrderCreated` v1 y v2) |
| Clientes | `Services/Customers` (paso 5) | Tipos de cliente + clientes; comparte proceso con Organización (D20) | `musa_customers` | `CustomerRegistered`, `CustomerUpdated`, `CustomerTypeCreated`, `CustomerTypeUpdated`, `CustomerTypeRetired`, `CustomerTypeReactivated` |
| Organización | `Services/Customers` (paso 5) | Países, sucursales y empleados; comparte proceso con Clientes (D20) | `musa_organization` | `CountryCreated`, `CountryUpdated`, `CountryRetired`, `CountryReactivated`, `BranchOpened`, `BranchUpdated`, `EmployeeHired`, `EmployeeUpdated` |
| Notificaciones | `Services/Emails` (stub) | Recibos y avisos a partir de los eventos de Ventas | inbox propio | — |
| Reportes | — | Proyección de las 9 tablas, solo lectura | `musa_reportes` | — |
| Suscripciones | `Services/Subscriptions` | Sin cambios; después, enlazada a Clientes | — | `SubscriptionDto` |
| Gateways | `Api/Public`, `Api/Private` | Rutas por contexto; `reports/` → Reportes | — | — |
| Plataforma | `Shared/*` | + outbox, inbox, contratos versionados, OpenTelemetry | — | — |

## Diagrama (C4 niveles 1 y 2)
```mermaid
flowchart LR
    cliente(["Cliente o sucursal"]) --> pub["Gateway público · YARP"]
    sistema(["Job o sistema interno"]) -- "API key" --> priv["Gateway privado · YARP"]

    subgraph ctx["Contextos"]
        cat["Catálogo<br/>escritura · lectura · consumer"]
        ven["Ventas<br/>API · consumer"]
        cli["Clientes"]
        org["Organización"]
        noti["Notificaciones<br/>consumer"]
        rep["Reportes"]
        sub["Suscripciones"]
    end

    pub --> cat & ven & cli & org & sub
    priv -- "reports/" --> rep
    ven -- "reservar o liberar stock<br/>(síncrono, con compensación)" --> cat

    bus{{"RabbitMQ<br/>outbox → exchanges → inbox"}}
    cat & ven & cli & org -. "eventos" .-> bus
    bus -. "copias locales" .-> ven & cli
    bus -. "proyección de las 9 tablas" .-> rep
    bus -. "recibos y avisos" .-> noti

    subgraph datos["Datos · una instancia de SQL Server, una base por contexto"]
        dcat[("musa_catalog")]
        dven[("musa_sales")]
        dcli[("musa_customers")]
        dorg[("musa_organization")]
        drep[("musa_reportes")]
    end
    mongo[("MongoDB<br/>vista del catálogo · event store de Ventas")]
    cat --- dcat & mongo
    ven --- dven & mongo
    cli --- dcli
    org --- dorg
    rep --- drep

    plat["Consul · Vault · OpenTelemetry"]
```

**Secuencia de un pedido** (D5, D6):
1. El cliente envía el pedido con una `Idempotency-Key`.
2. Ventas valida **contra sus copias locales** el cliente y, si es de mostrador, la sucursal y el empleado (los dos o ninguno: un pedido en línea trae dirección de envío, D15).
3. Ventas reserva el stock en Catálogo: todas las líneas o ninguna, con el precio del día como foto. La reserva **vence a los 15 minutos** si nadie la confirma.
4. Ventas calcula el total y guarda los eventos y la entrada del outbox en la misma transacción.
5. El relevo publica `OrderCreated`; Catálogo **confirma** la reserva al recibirlo.
6. Notificaciones envía el recibo (con inbox, sin duplicados) y Reportes actualiza su proyección.

Si el paso 4 falla, Ventas **compensa** liberando el stock; si Ventas se cae antes, la reserva vence sola. Después: `Created → Paid → Dispatched` (con número de guía) `→ Completed`, en ese orden; se cancela solo desde `Created` o `Paid`.

## Conceptos clave
- **Contexto:** dueño de sus tablas. Nadie más escribe en ellas ni las consulta directamente.
- **Copia local:** lo que un contexto guarda de otro, alimentado por eventos. Reemplaza a una FK cruzada.
- **Foto:** un dato copiado en el momento del hecho, que no cambia después (el `UnitPrice` de la línea).
- **Reserva:** stock apartado para un pedido que todavía no se guarda; se confirma con `OrderCreated` o vence a los 15 minutos.
- **Outbox e inbox:** el evento se guarda junto con el cambio y se publica después; quien lo recibe ignora los repetidos.
- **Reintentos y cola de muertos (paso 3.5):** un mensaje cuyo handler falla se reintenta 5 veces (1, 2, 4 y 8 s) y va a la `.dead-letter` de su cola; uno que no se puede leer va directo. El operador los revisa y reenvía con `tools/operacion/cola-muertos.sh`.
- **Handler idempotente (regla desde el paso 3.3):** el efecto de un handler tiene que poder repetirse sin cambiar el resultado (un *upsert*, no un incremento). El inbox evita casi todas las repeticiones, pero sin transacciones (D21) una caída entre el efecto y la marca puede repetir el efecto una vez.
- Glosario completo: [estación 2](docs/musa-v2/02-descubrimiento.md#glosario-del-lenguaje-común-hoja-k5).

## Contratos
Nombres (D19): todo en inglés, también las tablas de cada contexto; Reportes conserva el español de SQLDeep.
Detalle de campos, versiones, exchanges y rutas: [anexo de la estación 5](docs/musa-v2/05-contratos.md). La spec de una página: [estación 5](docs/musa-v2/05-spec.md).
- **HTTP:** rutas `/api/<contexto>/…`, documentadas con OpenAPI y con errores en ProblemDetails. Las rutas de hoy (`order-ms/`, `product-ms/`) siguen vivas con aviso de obsolescencia.
- **Eventos:** cada evento tiene id, tipo, versión, fecha y `traceparent`. Agregar un campo opcional es compatible; cualquier otro cambio es una versión nueva (D10).
- **Síncrono:** solo la reserva y la liberación de stock (Ventas → Catálogo).
- **Topes:** reserva 2 s y 2 reintentos; mensajes 5 reintentos y luego la cola de muertos; ningún bucle sin tope.

## Restricciones
- SQL Server (decisión del cliente, D2): **una sola instancia** para que quepa en 4 GB de Docker. Hoy: `musa-v2-sqlserver` en el núcleo de compose, puerto **1434** (el 1433 queda para el de SQLDeep), con las 5 bases: los maestros cargados con los IDs de SQLDeep, Ventas vacía hasta importar su historial (D18) y Reportes con las 1 020 filas. Las contraseñas (`sa` y un usuario `musa_<contexto>_app` por base, con permisos solo en la suya; Reportes solo lectura) viven en un `.env` fuera de git que crea `tools/sqlserver/preparar.sh`.
- .NET 10 LTS; versiones de imágenes y paquetes fijas.
- Ningún secreto en el repositorio: Vault en local, Key Vault en la nube.

## Decisiones
D1 a D19, con sus alternativas descartadas: [estación 4](docs/musa-v2/04-decisiones.md#decisiones).

## Riesgos conocidos
**Reconexión de consumers** (encontrado en la estación 8): la recuperación automática de RabbitMQ.Client reutilizaba el canal con etiquetas de entrega nuevas y un `ack` en curso lo cerraba para siempre (406). Los consumers no usan recuperación automática: un canal cerrado termina el consumo y se abre uno nuevo en 5 s; el `ack` va fuera de los reintentos del handler. Medido: las 7 colas recuperan su consumer en 10 a 18 s.

Tabla de severidad y frecuencia con respuesta y dueño: [estación 4](docs/musa-v2/04-decisiones.md#riesgos-hoja-k7).

**Condiciones antes de la nube** (riesgos aceptados en la v1): autenticación de usuarios (JWT), la API key del gateway privado en Vault, la retención de datos personales y de la cola de muertos. (La tarjeta en claro de los eventos viejos de Orders ya se purgó el 29/12/2026: `tools/operacion/purgar-tarjetas.sh`.)

## Dónde va un cambio
| Si quieres… | Va en… | Lo vigila |
|---|---|---|
| Cambiar una regla de un pedido (estados, total, mostrador o en línea) | Dominio de Ventas | Pruebas de dominio; el arnés de la sección 4 de la spec |
| Agregar un campo a un evento | El contrato en `Musa.Contracts.<Context>` + un ejemplo grabado | Prueba de contrato; reglas de versión (D10) |
| Quitar o renombrar un campo | Una **versión nueva** del evento | Prueba de contrato; consumidores que leen las dos |
| Agregar una columna a una tabla de contexto | `tools/sqlserver/contextos/<context>/01_esquema.sql` (idempotente, nunca borra) | `datos.sh`; `verificar.sh` |
| Que un contexto use datos de otro | Una **copia local** alimentada por eventos, nunca una consulta a su base | `fronteras.sh` |
| Un reporte nuevo | Una consulta sobre `musa_reportes` | `ejercicios.sh` (89/89) |
| Un servicio nuevo | `src/Services/<Context>`, su base y su usuario, y una línea en `tools/verificacion/servicios.sh` | `flujos.sh`; `memoria.sh` |
| Una imagen o un paquete | `docker-compose.yaml` o `Directory.Packages.props`, con versión fija | `verificar.sh`; la auditoría de NuGet |
| **Agregar un dato personal** (un teléfono, una dirección…) | Lo anterior que aplique (regla, contrato, columna) **y** la política de retención; nunca datos de pago | La retención (condición antes de la nube); «Sin datos de pago» |

Un cambio real suele tocar **varias filas**. Ejemplo: «un pedido en línea lleva un teléfono de contacto» es una regla del dominio de Ventas (con su identificador y su prueba), un campo opcional en `OrderCreated` (compatible, sin versión nueva), una columna en `musa_sales.Orders` y un dato personal. «Reportes necesita el país de cada empleado» **no** consulta la base de Organización: es un JOIN dentro de `musa_reportes` (`Empleados` → `Sucursales` → `Paises`), alimentada por eventos.

## Flujos de trabajo
- Rama `features/musa-v2` → `develop` → `main`.
- Un commit atómico por paso, revisado en VS Code antes del commit.
- Todo cambio de estructura actualiza este archivo en el mismo commit.
- La línea base (`tools/verificacion/flujos.sh`, 90/90) se corre en cada paso; un flujo viejo solo sale de ella cuando se retira de forma explícita.
- `tools/verificacion/verificar.sh` corre todas las funciones de aptitud que existen y las pruebas unitarias; tiene que quedar en verde antes de cada commit de un paso.

## Funciones de aptitud
| Propiedad que protege | Cómo se mide | Umbral | Cuándo corre |
|---|---|---|---|
| No disrupción | [`tools/verificacion/flujos.sh`](tools/verificacion/README.md): 51 comprobaciones (35 del paso 1.1 + 2 de «sin datos de pago» + 2 del inbox + 12 de Catalog: salud, lectura, escrituras, reserva y que la reserva no esté en el gateway + 8 de Customers y Organization, con su salud + 5 de las copias de Sales, con su salud y el inbox de SQL Server + 12 de la saga del pedido + 10 de sus estados + 4 de confirmar, liberar y la reserva que vence al confirmar + 10 del gateway público por contexto: el pedido de punta a punta del criterio 1, lo que NO se expone y el aviso de obsolescencia de las rutas viejas) | 100/100 | Cada paso |
| Datos fieles a SQLDeep | Conteos por base y **los 89 ejercicios de lectura contra Reportes** ([`datos.sh`](tools/verificacion/README.md) por tabla, [`ejercicios.sh`](tools/verificacion/README.md) los 89) | 1 020 filas; 89/89 | Cada cambio de datos o de proyección |
| Fronteras de contexto | [`tools/verificacion/fronteras.sh`](tools/verificacion/README.md): cada usuario de contexto intenta leer, escribir y cambiar el esquema en su base y leer las demás (41 comprobaciones). Falta la prueba de código cuando existan los repositorios | 0 violaciones | Cada build |
| Entrega confiable | [`tools/verificacion/caos.sh`](tools/verificacion/README.md): apaga RabbitMQ a mitad de N operaciones (fase A), detiene Orders.Consumer (B), detiene Sales mientras Catalog y Customers escriben y detiene Catalog mientras Sales vende (C); cuenta pérdidas, duplicados, outbox pendientes, colas de muertos y que el stock vendido cuadre. `--autoprueba` borra un mensaje pendiente y exige detectarlo. Cada corrida deja evidencia (`tools/verificacion/evidencia/`, [estación 8](docs/musa-v2/12-estacion8-evaluar.md)) | 0 perdidos, 0 duplicados, stock exacto; ≥ 300 mensajes acumulados por commit | Cada cambio en la mensajería |
| Sin sobreventa | N compradores simultáneos por la última unidad | 0 | Cada cambio en Catálogo o Ventas |
| Contratos | `src/Tests/Contracts`: mensajes reales capturados de RabbitMQ (con su cabecera `Type`), que se leen con el tipo actual sin perder ningún campo; detecta renombrar un campo o una clase | 100 % leídos | Cada build (CI) |
| Memoria | [`tools/verificacion/memoria.sh`](tools/verificacion/README.md): el núcleo (los servicios de compose sin perfil) medido con `docker stats`, y los procesos .NET medidos con `top` (incluye la memoria comprimida) | Núcleo ≤ 3 GB; .NET ≤ 2,5 GB | Cada cambio de infraestructura o servicio nuevo |
| Sin datos de pago | Hoy: Orders ya no guarda, publica ni devuelve la tarjeta (3 pruebas `R_sin_datos_de_pago`, y `flujos.sh` revisa la respuesta y los eventos de cada corrida). Los 68 eventos viejos con tarjeta se purgaron con `tools/operacion/purgar-tarjetas.sh` (operador, confirmación escrita, idempotente). Falta: escanear todas las tablas en cada build | 0 tarjetas en el event store (logrado); 0 en todas las tablas, antes de la nube | Cada build |
| Reproducible | Clon nuevo, sin `.env`, binarios ni volúmenes: `tools/verificacion/levantar.sh` y luego `verificar.sh` | Un comando; todo en verde | Cada versión |
| Reglas sin infraestructura | Las pruebas de dominio corren sin SQL Server, RabbitMQ ni HTTP; cada regla y cada adversario tienen un identificador en [`tools/verificacion/reglas.md`](tools/verificacion/reglas.md) que una prueba cita, y [`reglas.sh`](tools/verificacion/reglas.sh) falla si una regla activa queda sin prueba | 100 % de las reglas y adversarios | Cada build, desde el paso 3 |
| Reservas que no se quedan | Ninguna reserva sin confirmar dura más de 15 minutos | 0 | Cada cambio en Catálogo o Ventas |
