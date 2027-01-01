# Musa

![Musa](assets/musa-logo.svg)

**Una tienda de arte en línea, de la compra a la entrega.** Alguien elige una obra y la compra sin crear una cuenta; quien opera la cobra y la despacha, y el comprador lo ve en unos segundos. Detrás hay 13 servicios en .NET 10 y dos aplicaciones en Angular.

![La portada de la tienda: tres obras para elegir entre arte, ediciones y hogar](assets/producto-tienda.jpg)

| La compra aparece en el panel | Y se lleva hasta la entrega |
|---|---|
| ![El inicio del panel enseña la última obra comprada y los pedidos por cobrar y despachar](assets/producto-panel.jpg) | ![El detalle de un pedido pagado, con su avance y la foto de la obra](assets/producto-pedido.jpg) |

| Repositorio | Qué es |
|---|---|
| **[musa-online](https://github.com/CristianSifuentes/musa-online)** | La tienda: 24 piezas, en español e inglés |
| **[musa-web](https://github.com/CristianSifuentes/musa-web)** | El panel de quien opera: pedidos, productos, clientes y sucursales |
| **Musa** (este) | Los servicios, los datos y las decisiones |

### Qué está demostrado

| Pregunta | Respuesta medida |
|---|---|
| ¿Se puede vender dos veces la última pieza? | No: 20 de 20 intentos simultáneos, un solo comprador |
| ¿Y si se corta internet al comprar? | Al reintentar se recibe el mismo pedido, no otro |
| ¿Cuánto tarda en confirmarse una compra? | 1,2 s en el 95 % de 20 compras, en una máquina de 2 núcleos en la nube |
| ¿Puede un comprador ver los datos de otros? | No: 161 comprobaciones de la puerta de entrada |
| ¿Cómo se sabe que nada se rompió? | Un comando corre 100 flujos, 326 pruebas y 44 reglas, y [guarda la evidencia](tools/verificacion/evidencia/) |

**Falta por demostrar** que personas que no conocen Musa compren en menos de 5 minutos y sin ayuda: [la prueba está preparada](docs/musa-v2/18-tienda-prueba.md) y no se ha hecho.

**Es una demostración.** Las piezas y los artistas son inventados, y las fotos se hicieron con inteligencia artificial. No se cobra ni se envía nada, y no es producción: faltan, entre otras cosas, las cuentas de usuario.

**Cómo se construyó:** la tienda y lo que vino después empezaron por una intención firmada, con el criterio de éxito escrito antes que el código. Se puede leer completo: [la tienda](docs/musa-v2/18-tienda.md), [un solo diseño](docs/musa-v2/19-un-solo-diseno.md) y [las decisiones](docs/musa-v2/04-decisiones.md), con lo que se descartó y cuándo se revisa cada una.

---

## De dónde viene

> **Nota:** Musa se llamó **Scattered** hasta el 30/12/2026, y nació como una copia renombrada de [Distribt](https://github.com/ElectNewt/Distribt), proyecto creado por Ivan Abad ([NetMentor](https://www.netmentor.es)) y publicado bajo licencia MIT. El curso y los artículos enlazados en este documento pertenecen al autor original. Las guías del curso y los mensajes guardados de entonces todavía muestran el nombre Scattered: el sistema los sigue leyendo.
>
> **Hoy** el proyecto ya no es solo el curso: evolucionó **en su lugar** hacia el dominio real de [SQLDeep](https://github.com/CristianSifuentes/SQLDeep), las 9 tablas de **Musa**, siguiendo el *Plan estratégico FDE* (diez estaciones, cada una con su entregable y su puerta). Los 17 capítulos del curso siguen en sus ramas `features/flowN` y en [docs/flow](docs/flow/README.md).

## Estado

| | |
|---|---|
| Versión | **Musa v2 · v1 cerrada el 30/12/2026**: las cinco condiciones del criterio de éxito se cumplen, cada una con su archivo de evidencia |
| Después | La [tienda en línea](docs/musa-v2/18-tienda.md) y su [panel](docs/musa-v2/16-musa-web.md), en `main` desde el 31/12/2026; CI en verde (build, pruebas y gitleaks) |
| Qué hay | 13 servicios en **.NET 10**: los del curso (Products, Orders, Subscriptions, Emails y los dos gateways) y tres contextos nuevos de Musa sobre **SQL Server**: **Catalog** (:60330), **Customers + Organization** (:60340) y **Sales** (:60350) |
| Cómo se verifica | `tools/verificacion/verificar.sh` (todas las funciones de aptitud) y `caos.sh` (caídas de RabbitMQ y de servicios); cada corrida deja evidencia en `tools/verificacion/evidencia/` |
| Qué queda para después | Retirar Orders y Products (decisión D24, diferida), autenticación de usuarios y otras condiciones antes de producción. La carga ya se probó: [1 000 pedidos a la vez](docs/musa-v2/15-carga-1000-pedidos.md) |
| Por dónde empezar | **[docs/musa-v2/README.md](docs/musa-v2/README.md)** (el recorrido por estaciones y qué está demostrado) y **[ARCHITECTURE.md](ARCHITECTURE.md)** (módulos, decisiones, riesgos y funciones de aptitud) |

## Qué cambió con Musa v2

Respecto al último capítulo del curso (`features/flow16`), el sistema pasa de un dominio de ejemplo al de Musa, sin romper lo que ya funcionaba: los flujos del curso siguen en la línea base y sus rutas viejas avisan su obsolescencia.

| Cambio | Dónde | Para qué |
|---|---|---|
| Datos de Musa en **SQL Server**, una base y un usuario por contexto, más Reportes | `tools/sqlserver/`, `musa_catalog`, `musa_customers`, `musa_organization`, `musa_sales`, `musa_reportes` | Cada contexto es dueño de sus datos; los 89 ejercicios de lectura de SQLDeep dan lo mismo que en el original |
| Servicios **Catalog**, **Customers + Organization** y **Sales** | `src/Services/` | Productos y categorías con reserva de stock; clientes, países, sucursales y empleados; pedidos con saga, copias locales y estados |
| Contratos versionados y probados | `src/Contracts/`, `src/Tests/Contracts` | Cambiar un mensaje no rompe a quien lo lee |
| **Outbox**, **inbox** y cola de muertos con reintentos | `Shared.Communication`, `tools/operacion/cola-muertos.sh` | Ningún mensaje perdido ni aplicado dos veces; reenviar es una acción humana |
| Gateway público **por contexto** | `src/Api/Public` | `/api/sales/orders`, `/api/catalog/…`, `/api/customers`, `/api/organization`; `order-ms/` y `product-ms/` responden con `Deprecation` |
| Consumers que se recuperan solos | `Shared.Communication.RabbitMQ` | Tras reiniciar RabbitMQ, las colas recuperan su consumer en 10 a 18 s |
| **Funciones de aptitud** con evidencia | `tools/verificacion/` | 100 flujos, 143 pruebas, memoria, datos fieles, fronteras, reglas y caos; un comando reconstruye todo desde cero |

### Criterio de éxito (firmado el 28/12/2026)

| Condición | Evidencia |
|---|---|
| Un pedido de punta a punta entre al menos 4 servicios (gateway, Ventas, Catálogo y Clientes) | `flujos.sh` |
| Ningún pedido se pierde ni se vende dos veces aunque caiga RabbitMQ o cualquier servicio | `caos.sh`: fases A, B y C, con el stock exacto |
| Los 89 ejercicios de lectura iguales que en el Musa original | `ejercicios.sh` |
| Ningún flujo documentado se rompe; las rutas viejas avisan su obsolescencia | `flujos.sh`: 100/100 |
| El núcleo cabe en 3 GB y se reconstruye desde cero con un comando | `memoria.sh`; clon vacío en 1 min 58 s |

## ¿Qué es Musa?

Musa es un proyecto Open Source creado para mostrar el funcionamiento y uso de los sistemas distribuidos con las implementaciones en .NET Core.

La aplicación va a ser "vendor free" lo que quiere decir que no va a estar enlazada directamente a ningún proveedor específico. Obviamente vamos a utilizar X o Y servicio (ya que no vamos a reinventar la rueda), pero lo haremos a través de abstracciones.

Es importante saber estos conceptos ya que cada día las empresas están migrando sus aplicaciones monolíticas a microservicios o incluso serverless, y para poder aplicar un correcto funcionamiento, debemos aprender sobre sistemas distribuidos.

## ¿Qué vamos a ver?

Vamos a ver un sistema distribuido con múltiples características, como pueden ser patrón consumer/publisher, sagas, service discovery, Eventual consistency, etc.

Esta es la arquitectura de Musa hoy (Musa v2, v1 cerrada el 30/12/2026):

![MusaDiagram](assets/diagram.png)

- Las cajas cian son los contextos de Musa construidos (Sales, Catalog, Customers + Organization); las grises, los servicios del curso que siguen vivos hasta retirarse con la decisión D24; las de borde discontinuo, lo planificado (Reportes alimentado por eventos, Notificaciones).
- Flechas grises: HTTP por los gateways. Cian: la reserva de stock, síncrona y con compensación. Ámbar: eventos por RabbitMQ, siempre del outbox de quien publica al inbox de quien consume.
- El detalle de cada pieza, sus decisiones y sus riesgos está en [ARCHITECTURE.md](ARCHITECTURE.md).
- La fuente editable del diagrama es [`assets/architecture.svg`](assets/architecture.svg).

Puedes encontrar el proceso de creación del sistema en [el curso de YouTube del autor original](https://www.youtube.com/playlist?list=PLesmOrW3mp4jpSbdFMtVWINJZ7OLdSASS).

Alternativamente, si lo prefieres, puedes seguir los post con el código detallado y los razonamientos sobre por qué se ha elegido cada tecnología en la web del autor original, [NetMentor - Curso Distribt](https://www.netmentor.es/curso/sistemas-distribuidos).

## Progreso del curso

<!-- progress:start (generado por tools/docs/progress.py desde docs/flow/chapters.json; no editar a mano) -->
Cada capítulo se replica en su propia rama `features/flowN` y tiene su guía en `docs/flow`. **17 de 17 capítulos** replicados.

- [x] 1 · [API Rest](https://www.netmentor.es/entrada/api-rest-csharp): esqueleto de microservicios creados con .NET · [guía](docs/flow/flow1.md)
- [x] 2 · [Patrón API Gateway](https://www.netmentor.es/entrada/patron-api-gateway) con YARP · [guía](docs/flow/flow2.md)
- [x] 3–4 · [Producers/Consumers](https://www.netmentor.es/entrada/patron-productor-consumidor) para la comunicación asíncrona [con RabbitMQ](https://www.netmentor.es/entrada/rabbitmq-comunicacion-asincrona) · [guía](docs/flow/flow3.md)
- [x] 5 · [Gestión de credenciales](https://www.netmentor.es/entrada/gestion-credenciales-vault) con Vault · [guía](docs/flow/flow4.md)
- [x] 6 · [Service discovery / registry](https://www.netmentor.es/entrada/service-registry-discovery-consul) con Consul · [guía](docs/flow/flow5.md)
- [x] 7 · [Sistema de logs](https://www.netmentor.es/entrada/servicio-logs-graylog) con Graylog y Serilog · [guía](docs/flow/flow6.md)
- [x] 8 · [CQRS](https://www.netmentor.es/entrada/patron-cqrs-explicado-10-minutos) para separar lecturas de escrituras · [guía](docs/flow/flow7.md)
- [x] 9 · [Event Sourcing](https://www.netmentor.es/entrada/event-sourcing-explicado-facil) con MongoDB · [guía](docs/flow/flow8.md)
- [x] 10 · [Consistencia eventual](https://www.netmentor.es/entrada/consistencia-eventual-microservicios) entre microservicios · [guía](docs/flow/flow9.md)
- [x] 11 · [Unificación de respuestas de API](https://www.netmentor.es/entrada/unificar-respuestas-api) con [ROP](https://www.netmentor.es/entrada/railway-oriented-programming) · [guía](docs/flow/flow10.md)
- [x] 12 · [Patrón SAGA](https://www.netmentor.es/entrada/patron-saga) para transacciones distribuidas · [guía](docs/flow/flow11.md)
- [x] 13 · [Health checks](https://www.netmentor.es/entrada/health-checks-asp-net) · [guía](docs/flow/flow12.md)
- [x] 14 · [Observabilidad](https://www.netmentor.es/entrada/monitorizacion-sistemas-distribuidos) con OpenTelemetry, Prometheus, Grafana y Zipkin · [guía](docs/flow/flow13.md)
- [x] 15 · [API Key](https://www.netmentor.es/entrada/explicacion-api-key) para las llamadas desde clientes · [guía](docs/flow/flow14.md)
- [x] 16 · [Rate Limiting](https://www.netmentor.es/entrada/rate-limiting) · [guía](docs/flow/flow15.md)
- [x] 17 · [.NET Aspire](https://www.netmentor.es/entrada/introduccion-net-aspire) (rama aparte en el original) · [guía](docs/flow/flow16.md)
<!-- progress:end -->

## Descripción del repositorio

Todo el contenido se encuentra en este mismo repositorio para facilitar ver cómo funcionan las diferentes piezas.

Nota: técnicamente cada carpeta representa un dominio y podría ser su propio repositorio independiente, pero para facilitar el desarrollo y el seguimiento de los vídeos y posts está todo en un único repo.

```text
Musa/
├── src/
│   ├── Api/
│   │   ├── Public/Musa.API.Public       Gateway YARP :7283  /api/sales/orders · /api/catalog/* · /api/customers · /api/organization
│   │   │                                                       + /order-ms/* y /product-ms/* (obsoletas, con Deprecation) + POST /subscribe
│   │   └── Private/Musa.API.Private     Gateway YARP :7022  /reports/* (exige cabecera apiKey) · /rate-limiting-test (2/hora)
│   ├── Contracts/                     Musa.Contracts.Catalog · Customers · Organization · Sales: los mensajes de cada contexto
│   ├── Services/
│   │   ├── Catalog/Musa.Services.Catalog.Api.Write    :60330  productos, categorías y reserva de stock (musa_catalog, outbox)
│   │   ├── Catalog/Musa.Services.Catalog.Api.Read     :60332  solo para mirar: fichas en MongoDB, al día por eventos (musa_catalog_read)
│   │   ├── Customers/Musa.Services.Customers          :60340  Customers + Organization: dos bases, dos outbox, un proceso
│   │   ├── Sales/Musa.Services.Sales                  :60350  pedidos: saga con reserva, estados, copias locales e inbox (musa_sales)
│   │   ├── Emails/Musa.Services.Emails                :60120  POST /email
│   │   ├── Orders/
│   │   │   ├── Musa.Services.Orders                   :60220  POST /order/create (202) · GET /order/{id} · PUT markaspaid|markasdispatched|markasdelivered
│   │   │   │                                                       Event Sourcing: agregado OrderDetails + eventos en MongoDB (EventsOrders)
│   │   │   ├── Musa.Services.Orders.Consumer          :7225   consume order-domain-queue (pedidos) y order-queue (productos)
│   │   │   ├── Musa.Services.Orders.BusinessLogic             ProductNameService: nombres de producto (caché → MongoDB → HTTP)
│   │   │   └── Musa.Services.Orders.Dto                       CreateOrderRequest/Response · OrderResponse · DeliveryDetails · PaymentInformation
│   │   ├── Products/
│   │   │   ├── Musa.Services.Products.Api.Write       :60320  POST /product (201) · PUT /product/updateproductdetails/{id} → MySQL
│   │   │   ├── Musa.Services.Products.Api.Read        :60321  GET /product/{id} → MongoDB
│   │   │   ├── Musa.Services.Products.Consumer        :60322  ProductCreated/Updated → MongoDB + integración (product-queue, order.exchange)
│   │   │   ├── Musa.Services.Products.BusinessLogic           casos de uso, ProductsWriteStore (EF Core), ProductsReadStore (Mongo)
│   │   │   └── Musa.Services.Products.Dtos                    CreateProductRequest · ProductDetails · FullProductResponse · eventos
│   │   └── Subscriptions/
│   │       ├── Musa.Services.Subscriptions            :60420  POST · DELETE /subscription
│   │       ├── Musa.Services.Subscriptions.Consumer   :7073   consume subscription-queue
│   │       └── Musa.Services.Subscriptions.Dtos               SubscriptionDto · UnSubscriptionDto
│   └── Shared/
│       ├── Musa.Shared.Setup           API/ (arranque común) + Services/ (ServiceBus, SecretManager, ServiceDiscovery) + Databases/ (MySql, MongoDb) + GlobalUsings.cs
│       ├── Musa.Shared.Discovery       IServiceDiscovery / ConsulServiceDiscovery (paquete Consul)
│       ├── Musa.Shared.Logging         ConfigureSerilog(): sinks de consola y Graylog según configuración
│       ├── Musa.Shared.Secrets         ISecretManager / VaultSecretManager (VaultSharp)
│       ├── Musa.Shared.Serialization   ISerializer (Newtonsoft / System.Text.Json)
│       ├── Musa.Shared.Api             Sin código: solo el .csproj (ASP.NET Core + Swashbuckle) que referencia Setup
│       ├── Musa.Shared.EventSourcing   Aggregate · IApply<T> · AggregateRepository<T> · event store en MongoDB
│       ├── Shared.Databases/                MySql (EF Core) · MongoDb (IMongoDbConnectionProvider, EventStoreOptions)
│       └── Shared.Communication/
│           ├── Musa.Shared.Communication            Mensajes, publisher, consumer y handlers (sin broker)
│           └── Musa.Shared.Communication.RabbitMQ   Implementación con RabbitMQ.Client
│   └── Tests/                         Contracts · Services (Catalog, Customers, Orders, Sales, Subscriptions) · Shared (Communication, Discovery)
├── tools/
│   ├── rabbitmq/             rabbitmq.conf + definitions.json (topología) + enabled_plugins (rabbitmq_prometheus)
│   ├── telemetry/            Collector de OpenTelemetry, Prometheus, datasource de Grafana y dashboard de RabbitMQ
│   ├── vault/config.sh       Secretos KV (rabbitmq, mysql, mongodb), motor rabbitmq y rol musa-role
│   ├── consul/config.sh      Registro de RabbitMQ, SecretManager, MySql, MongoDb, Graylog y los microservicios
│   ├── mysql/init.sql        Tabla Products + 3 productos (escritura)
│   ├── mongodb/mongo-init.js Colección Products + 3 productos (lectura) + EventsOrders + ProductName
│   ├── sqlserver/            preparar.sh (.env, fuera de git) + crear-bases.sql (las 5 bases de Musa) + referencia, contextos y los 89 ejercicios
│   ├── verificacion/         levantar.sh · verificar.sh · flujos.sh · caos.sh · evidencia/ (archivo por corrida) y el resto de funciones de aptitud
│   ├── operacion/            cola-muertos.sh (listar y reenviar con aprobación humana) · capturar-mensajes.sh · purgar-tarjetas.sh
│   └── local-development/    up.sh (docker compose up del núcleo + config de Vault y Consul) + Musa.Tools.Aspire (AppHost, ServiceDefaults, ejemplos)
├── docs/
│   ├── musa-v2/              Musa v2: las diez estaciones del plan FDE, decisiones, contratos, pasos y evidencia
│   ├── flow/                 Guía del flujo paso a paso, un archivo por capítulo
│   ├── communication/        Documentación de Shared.Communication
│   ├── discovery/            Documentación de Shared.Discovery
│   └── secrets/              Documentación de Shared.Secrets
├── ARCHITECTURE.md           Módulos, decisiones, riesgos conocidos y funciones de aptitud
├── assets/                   Imágenes de este README
├── GlobalSettings.msbuild    Configuración común (net10.0, Nullable, TreatWarningsAsErrors, metadatos) de las librerías de src/Shared
├── docker-compose.yaml       Núcleo: RabbitMQ 4.4.2 (:5672, UI :15672) + Vault (:8200) + Consul (:8500) + MySQL (:3307) + MongoDB (:27017) + SQL Server 2022 (:1434, las 5 bases de Musa). Perfil `observabilidad`: collector (:4317) + Prometheus (:9090) + Grafana (:3000) + Zipkin (:9411). Perfil `logs`: Graylog (:9000)
└── Musa.sln             Solución (.NET 10), incluye el AppHost y ServiceDefaults de Aspire
```

* **Api**: los API Gateways. Reenvían peticiones HTTP con YARP y, en el caso del público, también **publican mensajes** (`POST /subscribe`).
* **Services**: los microservicios. Subscriptions y Orders se dividen en API, *consumer* y DTOs: el consumer es un proceso aparte que solo lee de la cola (de integración en Subscriptions, de dominio en Orders). Products aplica CQRS: una API para escribir, otra para leer y un consumer que sincroniza las dos bases de datos.
* **Shared**: código común. Los secretos y el registro de servicios también pasan por abstracciones, `ISecretManager` e `IServiceDiscovery`; solo `Shared.Secrets` sabe que detrás está Vault y solo `Shared.Discovery` que detrás está Consul. La comunicación asíncrona sigue la idea *vendor free*: los servicios solo usan `IIntegrationMessagePublisher` y `IIntegrationMessageHandler<T>`; que detrás esté RabbitMQ solo lo sabe `Shared.Communication.RabbitMQ`. Así queda el consumer:

```csharp
WebApplication app = DefaultMusaWebApplication.Create(args, x =>
{
    x.Services.AddScoped<IDependenciaTest, DependenciaTest>();
    x.Services.AddHandlersInAssembly<SubscriptionHandler>();
    x.Services.AddServiceBusIntegrationConsumer(x.Configuration);
});

DefaultMusaWebApplication.Run(app);
```

## Documentación

* **Musa v2 (Musa)** - [docs/musa-v2](docs/musa-v2/README.md): estaciones, decisiones, contratos, pasos y qué está demostrado
* **Arquitectura** - [ARCHITECTURE.md](ARCHITECTURE.md)
* **Verificación** - [tools/verificacion/README.md](tools/verificacion/README.md): cada función de aptitud y cómo correrla
* Flujo paso a paso por capítulo del curso - [docs/flow](docs/flow/README.md)
* Shared.Communication - [docs/communication/Readme.md](docs/communication/Readme.md)
* Shared.Discovery - [docs/discovery/Readme.md](docs/discovery/Readme.md)
* Shared.Secrets - [docs/secrets/Readme.md](docs/secrets/Readme.md)

## ¿Cómo ejecutar la aplicación?

Hace falta Docker y el runtime de **ASP.NET Core 10**. Un comando levanta todo desde cero: crea el `.env` con las contraseñas, los contenedores del núcleo, las bases de Musa, los secretos en Vault, el registro en Consul, compila y arranca los 13 servicios con su log en `tools/local-development/logs/`:

```bash
tools/verificacion/levantar.sh             # se puede repetir: solo arranca lo que no responde
tools/verificacion/verificar.sh            # todas las funciones de aptitud, con su resumen (≈ 2 min)
tools/verificacion/caos.sh                 # apaga RabbitMQ y servicios: 0 perdidos, 0 duplicados, stock exacto
tools/verificacion/evidencia.sh resumen    # la última corrida de cada herramienta y el límite de fallo acumulado
tools/verificacion/detener.sh              # detiene los servicios (no toca Docker)
npx -y newman@6 run tools/postman/Musa.postman_collection.json --insecure   # todos los flujos, 113 comprobaciones (ver tools/postman)

# Un pedido de punta a punta por el gateway público
curl -k -X POST https://localhost:7283/api/sales/orders -H 'Content-Type: application/json' -H 'Idempotency-Key: prueba-1' \
  -d '{"customerId":2,"branchId":1,"employeeId":1,"lines":[{"productId":1,"quantity":1}]}'
```

Para probarlo a mano hay una **colección de Postman** y una guía para hacerlo desde **Swagger** (`/swagger` en cada servicio): [tools/postman/README.md](tools/postman/README.md).

Las UIs: Consul (:8500), Vault (:8200, token `vault-musa-token`) y RabbitMQ (:15672, `MusaAdmin` / `MusaPass`). Los perfiles opcionales `logs` (Graylog) y `observabilidad` (Zipkin, Prometheus, Grafana) no se levantan por defecto, para que el núcleo quepa en 3 GB. Cómo se ejecutaba cada capítulo del curso está en su guía de [docs/flow](docs/flow/README.md).

## Cómo evoluciona este README

Cada paso de Musa v2 actualiza, en el mismo commit, la tabla **Estado** y **Qué cambió** de este archivo, el estado de su estación y la tabla **Qué está demostrado hoy** de [docs/musa-v2/README.md](docs/musa-v2/README.md), y [ARCHITECTURE.md](ARCHITECTURE.md) si cambia la estructura. Una cifra entra aquí solo si tiene su archivo de evidencia.

**Progreso del curso** no se edita a mano: lo genera `tools/docs/progress.py` desde `docs/flow/chapters.json`, y los hooks de `.githooks/` lo ejecutan en cada commit y merge (actívalos una vez con `git config core.hooksPath .githooks`). Cómo se documentaba cada capítulo del curso está en [docs/flow](docs/flow/README.md#4-documentar-y-cerrar-el-capítulo).

## Dale una estrella ⭐
Si te gusta el proyecto no dudes en darle una estrella al [proyecto original](https://github.com/ElectNewt/Distribt), hacer un fork junto a una PR o incluso apoyar económicamente al autor [donando un café](https://www.buymeacoffee.com/netmentor).
