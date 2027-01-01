# Estación 6 · Arquitectura: de la spec al diseño ejecutable

[← Musa v2](README.md) · [Spec](05-spec.md) · [Contratos](05-contratos.md) · **[`ARCHITECTURE.md`](../../ARCHITECTURE.md)**

> **Aprobada por el decisor, 29/12/2026:** secciones 1 a 7, ambigüedades AA1 (D20), AA2 y AA3, y la puerta (ver abajo). Traduce la [spec firmada](05-spec.md) a un diseño que se puede construir. Las siete secciones son las de la plantilla FDE, adaptadas de un agente a un sistema distribuido. `ARCHITECTURE.md` resume esto para quien llega sin contexto.

## 1 · Resumen
**Estilo:** servicios por contexto con contratos, comunicados por eventos; una sola llamada síncrona (la reserva de stock). Es el más simple que cumple la spec: Musa vende ≈ 0,3 pedidos al día, así que no hay presión de volumen. Lo que obliga a distribuir es el objetivo de aprender a operar un sistema distribuido, escrito desde la estación 1.

**Patrón por parte:**

| Parte | Patrón | Por qué ese y no otro |
|---|---|---|
| Altas y cambios de maestros (Catalog, Customers, Organization) | **CRUD con eventos**: guardar + outbox en una transacción | No hay proceso: un dato cambia y se avisa. Un patrón más rico no aporta nada |
| Mirar el catálogo en la tienda *(01/01/2027, D55 a D59)* | **CQRS**: `Catalog.Api.Read` con su vista en MongoDB | Objetivo de aprendizaje, medido en [26](26-cqrs-catalogo.md): las lecturas dejan de esperar a las ventas |
| Crear un pedido | **Saga orquestada por Sales** (D5) | Hay dos contextos que deben quedar coherentes (stock y pedido) sin 2PC |
| Ciclo del pedido | **Máquina de estados** sobre el event store (D7, D14) | Las transiciones válidas son pocas y fijas: una tabla, no un motor de flujos |
| Copias locales y Reportes | **Proyecciones** alimentadas por eventos, con inbox (D4, D6) | Leer lo ajeno sin depender de que el otro esté vivo |

**Dentro de cada servicio**, la misma forma: **Dominio** (reglas puras, sin base de datos ni red) → **Aplicación** (casos de uso: abre la transacción, llama al dominio, escribe el outbox) → **Infraestructura** (SQL Server, Mongo, RabbitMQ, HTTP). Es lo que permite la puerta de esta estación: **cada regla de negocio se prueba sin base de datos, sin RabbitMQ y sin HTTP.**

## 2 · Bucles y sus topes
Ningún bucle del sistema corre sin un tope fijado por el sistema, no por quien llama.

| Bucle | Tope | Al llegar al tope |
|---|---|---|
| Reserva de stock (Sales → Catalog) | 2 s por intento, 2 reintentos con espera creciente | La saga compensa (libera lo reservado) y el pedido queda `Failed` |
| Reserva sin confirmar | 15 min | Catalog la vence, devuelve el stock y emite `StockChanged` (`Release`) |
| Entrega de un mensaje | 5 reintentos exponenciales | Cola de muertos; una persona decide (reenviar es una escritura con aprobación humana) |
| Relevo del outbox | Lotes de N mensajes cada pocos segundos; un mensaje que falla no frena a los demás | Se reintenta en la vuelta siguiente; nunca se borra sin publicar |
| Consumer ante RabbitMQ caído | Espera 5 s y reconecta (arreglo del 29/12/2026) | Sigue intentando: no consume nada que no esté |

**Una compensación nunca se ejecuta directamente:** la decide la saga a partir de un evento (`OrderFailed`) o del vencimiento, nunca una llamada desde fuera. No hay ruta HTTP para «liberar el stock de un pedido»; `DELETE /reservations/{orderId}` solo la usa Sales dentro de su saga. **La reserva y la liberación no se publican en ningún gateway** *(aprobado el 29/12/2026)*: solo existen en la red interna, de servicio a servicio, y una prueba verifica que ninguna ruta de `Api/Public` ni `Api/Private` llega a `/api/catalog/reservations`.

## 3 · Operaciones como funciones
Cada operación de escritura es un **comando** con entrada tipada, salida y permiso. El permiso hoy es «quien llega al gateway» (sin autenticación en la v1, riesgo aceptado); el código ya recibe un `Actor` para que agregar JWT no cambie las firmas.

| Comando | Entrada | Salida | Rechaza con |
|---|---|---|---|
| `CreateOrder` | `IdempotencyKey`, `CustomerId`, `BranchId?`, `EmployeeId?`, `Delivery?`, `Lines[ProductId, Quantity]`, `Notes?` | `OrderId`, `Total` | `400` regla (mostrador o en línea a medias, líneas vacías o repetidas, cantidad ≤ 0); `404` cliente, sucursal, empleado o producto que la copia local no conoce; `409` sin stock |
| `PayOrder` | `OrderId` | nuevo estado | `409` si no está en `Created` |
| `DispatchOrder` | `OrderId`, `TrackingNumber` | nuevo estado | `400` sin guía; `409` si no está en `Paid` |
| `CompleteOrder` | `OrderId` | nuevo estado | `409` si no está en `Dispatched` |
| `CancelOrder` | `OrderId`, `Reason` | nuevo estado | `409` si no está en `Created` ni en `Paid` |
| `ReserveStock` (solo Sales) | `OrderId`, `Lines` | precio del día por línea | `409` sin stock (no reserva ninguna) |
| `ReleaseStock` (solo Sales) | `OrderId` | — | nunca: idempotente |
| `CreateProduct`, `UpdateProductDetails`, `ChangePrice`, `AdjustStock`, `RetireProduct` | los campos del [anexo](05-contratos.md) | el producto | `400` regla; `409` código repetido |
| `Register/UpdateCustomer`, `Create/UpdateCountry`, `Open/UpdateBranch`, `Hire/UpdateEmployee` | ídem | la entidad | `400` regla; `409` email o código repetido |

**La `IdempotencyKey` se recuerda 24 horas** *(aprobado el 29/12/2026; valor en configuración, como Stripe y la mayoría de las pasarelas)*: un reintento legítimo nunca tarda tanto, y la tabla de claves no crece sin fin.

Las lecturas (`GET`) y Reportes no son comandos: no escriben.

## 4 · Datos de prueba
| Conjunto | Para qué | De dónde |
|---|---|---|
| **El historial** | Que todo lo nuevo convive con lo que ya existe | Los 9 CSV de SQLDeep (1 020 filas) y `musa_referencia` |
| **Casos límite** | Las orillas de cada regla | La única unidad de una obra; stock 0; precio 0; un pedido de 5 líneas (el máximo del historial); el óleo de 399 unidades (A4); un empleado de otra sucursal (A1, aceptado); fechas en el cambio de año |
| **Adversarios** | Lo que un error o un abuso intentaría | La misma `IdempotencyKey` dos veces; dos compradores por la última unidad a la vez; despachar sin pagar; cancelar un despachado; un mensaje repetido; un evento con una versión desconocida; una tarjeta escondida en `Notes`; **una reserva que vence justo cuando llega su `OrderCreated`** (la pieza no puede quedar vendida y devuelta a la vez); **una `IdempotencyKey` reusada después de 24 horas** (crea un pedido nuevo sin chocar con el viejo) |
| **Pedidos de Musa** | Que las rutas viejas siguen vivas | Los 223 eventos de hoy (`OrderCreated` v1) y los flujos de `flujos.sh` |

## 5 · Controles en código (no en la documentación)
Cada control vive en el código y tiene una prueba; ninguno depende de que alguien «lo recuerde».

| Control | Dónde | Lo prueba |
|---|---|---|
| Idempotencia al crear pedidos | Sales: tabla de claves vistas, en la misma transacción que el pedido | Repetir la petición devuelve el mismo `OrderId` |
| Mensajes ya vistos | Inbox por base (`MessageIdentifier`) | Entregar dos veces produce un solo efecto |
| Evento y cambio juntos | Outbox en la misma transacción | Apagar RabbitMQ no pierde nada |
| Estados válidos | Dominio de Sales: tabla de transiciones | Una prueba por transición, válida e inválida |
| Reserva atómica y con vencimiento | Catalog: una sola sentencia que descuenta todas las líneas o ninguna | Dos compradores por la última unidad: uno gana, el otro `409` |
| Total calculado | Dominio de Sales | Un total enviado por el cliente se ignora |
| Sin tarjetas | Contratos sin campos de pago; un escaneo de eventos y tablas | La función de aptitud «Sin datos de pago» |
| Fronteras | Un usuario de base por contexto | `fronteras.sh` (41/41) |
| Trazabilidad | `CorrelationId` y `Traceparent` en cada mensaje | Una petición se sigue en Zipkin de punta a punta |
| Confirmar y vencer son excluyentes | Catalog: una sola actualización condicional decide quién llega primero. Si `OrderCreated` llega con la reserva ya vencida, Catalog reserva de nuevo; si no hay stock, publica `ReservationLost` y Sales mueve el pedido a `Failed` *(aprobado el 29/12/2026)* | El adversario «reserva que vence justo cuando llega su `OrderCreated`»: la pieza nunca queda vendida y devuelta a la vez |

## 6 · Casos de prueba ejecutables
| Nivel | Qué cubre | Cómo corre |
|---|---|---|
| **Dominio** | Cada regla de la sección 4 de la spec y cada transición | `dotnet test`, en milisegundos, sin contenedores |
| **Contrato** | Los ejemplos grabados de cada evento (v1 y v2) se leen | `dotnet test` |
| **Integración** | Repositorios, outbox, inbox contra SQL Server real | `dotnet test` con la base del núcleo |
| **Punta a punta** | Los flujos de hoy y los nuevos | `flujos.sh` (crece con cada paso) |
| **Funciones de aptitud** | Datos fieles, fronteras, memoria, y las que faltan: caos, sobreventa, contratos, sin tarjetas | `verificar.sh` |

**Cada regla tiene su prueba, y eso se verifica** *(aprobado el 29/12/2026)*. Cada regla de la sección 4 de la spec y cada adversario de la sección 4 de este documento llevan un identificador (`R-cancelar-solo-antes-de-despacho`, `A-reserva-vence-al-confirmar`…), y al menos una prueba lo cita en su nombre. Un script compara las dos listas y falla si una regla se queda sin prueba; corre dentro de `verificar.sh`.

## 7 · Fuera de alcance
Lo que la spec dejó fuera sigue fuera: pagos reales, autenticación de usuarios, borrado de datos, devoluciones, emails reales, validar empleado contra sucursal, recalcular el historial, varios vendedores, Kafka, Kubernetes y transacciones distribuidas. Atender clientes reales tampoco: esta arquitectura es la del laboratorio firmado en la estación 1; si Musa pasa a ser un negocio, se reabre la estación 1 y esta lista crece (tienda, cobro, requisitos legales).

## Ambigüedades encontradas (no se inventa respuesta)
| # | Ambigüedad | Por qué importa | Quién decide |
|---|---|---|---|
| AA1 | **¿Cuántos procesos?** La spec pide contextos que «se despliegan y fallan por separado». Hoy hay 10 procesos .NET; Customers, Organization y Reportes suman 3 más, y el Mac tiene 8 GB | Memoria del Mac. Alternativa: un host para los contextos pequeños (Customers y Organization), cada uno con su base y su usuario, separable después | **Resuelta: D20** (29/12/2026). Medido: ≈ 162 MB por proceso .NET, 1,6 GB los 10 de hoy. Opción B: un host para Customers y Organization; 12 procesos; `memoria.sh` vigila los procesos .NET |
| AA2 | **¿Dónde viven los comandos de Reportes?** Reconstruir Reportes es una escritura con aprobación humana | Si es un comando de `tools/`, no hay ruta que alguien pueda llamar por error | **Resuelta** (29/12/2026): un script del operador en `tools/`, nunca una ruta de un servicio. Hay que estar en la máquina y correrlo a mano: la aprobación humana la garantiza la construcción, no la disciplina |
| AA3 | **¿Qué ve el operador de la cola de muertos?** Reenviar exige aprobación humana, pero hoy solo existe la UI de RabbitMQ | Sin una vista clara, la aprobación es a ciegas | **Resuelta** (29/12/2026): un script en `tools/` con dos pasos. *Listar* muestra tipo, versión, clave de negocio (`OrderId`…), motivo del error, intentos y antigüedad de cada mensaje. *Reenviar* recibe un `MessageIdentifier` concreto y pide confirmación escrita; el inbox ignora lo ya procesado. Sin pantalla: es poco frecuente, y un script se versiona y se prueba |

## Puerta de salida
- [x] Cada operación tiene entradas y salidas; ninguna compensación se ejecuta directamente; los datos cubren cada caso; los topes y la identidad los controla el sistema; lo que la spec dejó fuera sigue fuera.
- [x] Las reglas de negocio se prueban sin base de datos ni red: lo garantiza la forma Dominio → Aplicación → Infraestructura, y ya hay una primera muestra (las 3 pruebas `R_sin_datos_de_pago`, sin contenedores). Se comprueba del todo con el código del paso 3.
- [x] Prueba de lectura con `ARCHITECTURE.md`, **hecha por el diseñador** (Claude) a pedido del decisor, el 29/12/2026. **Pendiente: repetirla con un lector que no haya participado**, cuando lo haya.
  - *«Un pedido en línea con teléfono de contacto»*: se responde combinando tres filas de «Dónde va un cambio» (regla, contrato, columna). **Encontró un hueco:** el teléfono es un dato personal y la tabla no lo decía; se agregó la fila «Agregar un dato personal» y un ejemplo de cambio que toca varias filas.
  - *«Reportes necesita el país de cada empleado»*: no consulta la base de Organización (lo impiden «Conceptos clave» y `fronteras.sh`); es un JOIN dentro de `musa_reportes`, alimentada por eventos, que vigila `ejercicios.sh`.

**Estación 6 cerrada por el decisor, Cristian Sifuentes, el 29/12/2026**, con la prueba de lectura externa pendiente.
