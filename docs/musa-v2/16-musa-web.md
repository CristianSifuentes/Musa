# Nueva intención · Musa Web: operar las 9 tablas desde Angular

[← Musa v2](README.md) · [Spec](05-spec.md) · [Contratos](05-contratos.md) · Plan FDE v7, estaciones 1 a 6

**Fase 0: intención y contrato.** Se escribió antes de construir. **Estado:** el decisor pidió seguir el 30/12/2026 y **las seis fases están completas** ([resultados](#resultados)). **D28 a D31, firmadas el mismo día** ([04-decisiones.md](04-decisiones.md)). Los precios se muestran sin símbolo, por decisión del mismo día. D32, sobre un defecto del stock, se firmó y corrigió el mismo día.

## Estación 1 · Intención

**La petición, en palabras del cliente (30/12/2026):** «Necesito poder crear una aplicación en Angular que consuma la aplicación de Musa […] las 9 tablas y todos los flujos: poder crear, actualizar, eliminar y listar.»

**Hipótesis verificable:** un operador puede mantener los datos de las 9 tablas y llevar un pedido de principio a fin desde el navegador, sin `curl` ni Swagger, y sin que Musa pierda ninguna de sus reglas.

| | |
|---|---|
| Quién decide | Cristian Sifuentes |
| Quién opera | El operador de Musa y el vendedor de sucursal ([spec §2](05-spec.md)) |
| Qué no es | No es la tienda del cliente final. Sin login, pagos, devoluciones, reportes, suscripciones, emails ni nube |
| Restricciones | La Mac de 8 GB; lo que hoy consume la API no cambia; Musa no borra ([spec §10](05-spec.md)) |

## Estación 2 · Lo que hay hoy

Comprobado el 30/12/2026 sobre `ac56117`, leyendo el código y con consultas de solo lectura al gateway público (`https://localhost:7283`) y a las bases.

| Tabla | Listar | Crear | Actualizar | Retirar |
|---|---|---|---|---|
| Countries | Sí | Sí | Sí | **No** |
| Branches | Sí | Sí | Sí | Con `isActive: false` |
| Employees | Sí | Sí | Sí | Con `isActive: false` |
| CustomerTypes | Sí | **No** | **No** | **No** |
| Customers | **No** (`405`) | Sí | Sí | Con `isActive: false` |
| Categories | Sí | Sí | **No** | **No** |
| Products | Solo activos | Sí | Sí, con precio y stock aparte | `retire`, sin vuelta atrás |
| Orders | **No** (`405`) | Sí | Solo cambios de estado | `cancel` |
| OrderLines | Dentro del pedido | Con el pedido | **Nunca:** es una foto | Con el pedido |

### Hallazgos que cambian el diseño

1. **Hay 16 163 pedidos** en `musa_sales`, casi todos de las pruebas de carga. La lista tiene que paginar en el servidor. `Orders` solo tiene índice por `OrderId`.
2. **Los 200 pedidos de SQLDeep no están en Sales.** Su primer `OrderId` es 201; el historial está en Reportes y su importación (D9) no se ha hecho. Pedir el 1 da `404`, y es correcto. Musa Web no los muestra.
3. **Editar un dato de SQLDeep rompe una función de aptitud.** `datos.sh`, que corre dentro de `verificar.sh`, compara las filas originales columna por columna. Cambiar un cliente del 1 al 100, o vender un producto del 1 al 39 (baja su stock), la pone en rojo. Hoy da 16 de 16. Es la decisión D29.
4. **Añadir `IsActive` a una tabla también la pondría en rojo**, porque compara todas las columnas. Hay que nombrar en `datos.sh` las columnas originales de esas tres tablas, como ya se hace con `Pedidos`. La comparación de los datos no se relaja.
5. **Un evento nuevo no llega a quien no lo pide.** Las colas se enlazan por clave (`ProductRetired.v1`), así que no llenará las colas de muertos. A cambio, quien lo necesite tiene que enlazarlo en `definitions.json`.
6. **La respuesta de un pedido no incluye el motivo** de una cancelación o un fallo, aunque el evento lo guarda.
7. **El gateway no tiene CORS** (el `OPTIONS` da `405`). En desarrollo se resuelve con el proxy de Angular, sin tocar Musa.

### Escenarios, con umbrales fijados antes de medir

| # | Escenario | Umbral | Cualidad |
|---|---|---|---|
| W1 | El operador pulsa dos veces «Crear pedido», o reintenta tras un corte | **1** pedido y una sola reserva | Integridad |
| W2 | Abre y filtra la lista de pedidos, con al menos 16 000 y el núcleo levantado en la Mac | p95 < 500 ms en 100 peticiones por el gateway; página ≤ 100 | Rendimiento |
| W3 | Usa un registro retirado en un alta nueva | `400` con el campo; lo que ya lo usaba se sigue leyendo y editando | Integridad |
| W4 | Se amplía la API | `verificar.sh` en verde y ninguna respuesta actual pierde ni cambia un campo | Compatibilidad |

**Lo que se decide empeorar:** la lista de pedidos sale de la proyección y puede ir unos segundos detrás. El detalle se lee del event store y siempre está al día.

## Estación 4 · Tamaño justo

| Alternativa | A favor | En contra | ¿Se elige? |
|---|---|---|---|
| Herramienta de administración ya hecha, sobre las bases | Rápida | Escribe sin pasar por las reglas ni el outbox: las copias y los eventos dejarían de ser ciertos | No |
| Angular solo con la API de hoy | No toca Musa | Sin lista de clientes ni de pedidos; dos tablas a medias | No |
| **Angular y completar la API** | Todo pasa por las reglas de Musa | Hay que cambiar tres servicios | **Sí** |

## Estación 6 · Decisiones propuestas

Al firmarse pasan a [04-decisiones.md](04-decisiones.md). Las cuatro ya están ahí.

| # | Decisión | Descartado | Consecuencia | Se revisa cuando |
|---|---|---|---|---|
| **D28** | **«Eliminar» es retirar.** Países, categorías y tipos de cliente reciben `IsActive`, `retire` y `reactivate`; los productos, `reactivate`. Clientes, sucursales y empleados usan su `isActive`. Los pedidos se cancelan | Borrado físico: contradice la spec y deja sin referencia a pedidos y copias. Borrar solo lo que nadie usa: ningún contexto puede saberlo sin preguntar a los demás | Tres columnas nuevas y sus eventos | La ley o el cliente exijan borrar datos personales |
| **D29** | **Las filas originales de SQLDeep son de solo lectura en Musa Web**, y sus productos no se ofrecen en pedidos nuevos. Llevan una marca que lo explica. El límite por tabla vive en un solo archivo de configuración | Permitir editarlas: `datos.sh` quedaría en rojo. Quitar `datos.sh`: se perdería un criterio firmado | 100 clientes y 39 productos se ven y no se editan. **La API no lo impide:** es una protección de la interfaz | Musa deje de compararse con SQLDeep |
| **D30** | **Las listas nuevas paginan en el servidor** con `{ items, total, page, pageSize }`. La de pedidos lee la proyección, con un índice por fecha | Leer el event store: tendría que reconstruir cada pedido. Paginar también las listas actuales: cambiaría su forma | Conviven arreglos y páginas | Un maestro pase de 1 000 filas |
| **D31** | **Musa Web vive en su propio repositorio** (`workspace/angular/musa-web`), con Angular 22, y solo habla con el gateway público | Dentro de Musa: mezcla dos cadenas de build. Un BFF: otro proceso en 8 GB sin una necesidad que lo pida | Un contrato entre dos repositorios | Haya login: el BFF guardaría la sesión |

## Contrato propuesto

Todo es aditivo. Errores en ProblemDetails, como hoy.

| Contexto | Ruta | Notas |
|---|---|---|
| Customers | `GET /api/customers/customers?page&pageSize&search&isActive&customerTypeId&countryId` | Busca en nombre, apellido y email |
| Customers | `POST /customer-types`, `PUT /customer-types/{id}`, `POST …/{id}/retire`, `…/reactivate` | Nombre obligatorio, ≤ 30; descripción ≤ 255 |
| Organization | `POST /api/organization/countries/{id}/retire`, `…/reactivate` | |
| Catalog | `PUT /api/catalog/categories/{id}`, `POST …/{id}/retire`, `…/reactivate` | Nombre ≤ 60; descripción ≤ 255 |
| Catalog | `GET /api/catalog/products?includeInactive=true`, `POST /products/{id}/reactivate` | Sin el parámetro, responde como hoy |
| Sales | `GET /api/sales/orders?page&pageSize&status&customerId&branchId&from&to` | De la más reciente a la más antigua; sin líneas |
| Sales | `GET /api/sales/orders/{id}` | Añade `reason` |

- `page` empieza en 1. `pageSize` es 20 por defecto y 100 como máximo; fuera de rango, `400`.
- Países, categorías y tipos añaden `isActive` a su respuesta. Sus listas siguen devolviendo todo, y la interfaz filtra.
- `retire` y `reactivate` son idempotentes, como el `retire` actual.
- La categoría, el tipo o el país retirado se rechaza **al crear o al cambiarlo**. Editar otro campo de un registro que ya lo tenía sigue permitido.

**Eventos nuevos, v1:** `CategoryUpdated`, `CategoryRetired`, `CategoryReactivated`, `ProductReactivated`, `CustomerTypeUpdated`, `CustomerTypeRetired`, `CustomerTypeReactivated`, `CountryRetired`, `CountryReactivated`. `CustomerTypeCreated` ya existe.

**Quién tiene que escucharlos:** Sales, `ProductReactivated` (sin él, el producto reactivado seguiría sin poder venderse). Customers, `CountryRetired` y `CountryReactivated`, con `IsActive` también en `CountriesCopy`. Los demás no tienen consumidor hoy.

## Reglas nuevas

Entran en [reglas.md](../../tools/verificacion/reglas.md) en la fase 1. Cada una se ve fallar antes de construirse.

| Identificador | Regla |
|---|---|
| R-maestro-retirado | Lo retirado no se acepta en un alta ni al cambiar la referencia; lo que ya lo usaba sigue siendo válido |
| R-reactivado-se-vende | Un producto reactivado vuelve a poder pedirse cuando llega su evento a Sales |
| R-lista-paginada | `total` es exacto, la página respeta el máximo y el orden no repite ni salta filas |
| R-motivo-visible | Un pedido cancelado o fallido devuelve su motivo |

## Riesgos

| Riesgo | Severidad | Frecuencia | Respuesta |
|---|---|---|---|
| Sin autenticación, cualquiera que abra Musa Web escribe | Alta | Baja en local | **Aceptar**, como en la v1: solo en local. JWT antes de la nube |
| Las pruebas E2E ensucian las bases | Media | Cierta | **Mitigar:** prefijo `E2E-`, solo filas nuevas, y al final se retiran o cancelan |
| El cliente recién creado aún no llegó a Sales | Baja | Media | **Mitigar:** el mensaje lo explica y permite reintentar con la misma clave |
| Angular, el navegador y los servicios no caben en 8 GB | Media | Media | **Mitigar:** `memoria.sh` antes de los E2E; sin contenedores opcionales |

## Fases y puertas

| Fase | Entrega | Puerta |
|---|---|---|
| 0 | Este documento | Firma de D28 a D31 |
| 1 | API ampliada, un contexto a la vez: Organization, Customers, Catalog, Sales | W2, W3 y W4 en verde |
| 2 | Base de Angular y Países completo | CRUD de Países contra Musa real |
| 3 | Sucursales, empleados, tipos y clientes | E2E de cada tabla |
| 4 | Categorías y productos | E2E con precio, stock, retiro y reactivación |
| 5 | Pedidos | W1 y el ciclo hasta `Completed` en verde |
| 6 | Accesibilidad, README, `ARCHITECTURE.md` y CI | Tabla final por tabla y operación, con evidencia |

## Resultados

### Fase 1.1 · Organization (`78faee8` y su corrección)

Construido: `retire` y `reactivate` de países, sus dos eventos, la copia de Customers y la regla `R-maestro-retirado`.

| Comprobación | Resultado |
|---|---|
| La regla, vista fallar antes de construirla | 2 casos en rojo, los que debían; en vivo, las rutas daban `404` |
| Pruebas de Customers y Organization, con las que van contra el servicio | 26 de 26 |
| W3, para países | Alta con país retirado, `400` en `CountryId`; lo que ya lo usaba se edita, `200`; el retiro llega a Customers por evento |
| W4 | [`verificar.sh`](../../tools/verificacion/evidencia/20261230-204157-verificar.json) en verde sobre `78faee8`: 100 flujos, 169 pruebas, 32 reglas |

**Un defecto propio, encontrado al reiniciar.** SQL Server comprueba un `BULK INSERT` al compilar el lote, aunque el `IF` lo salte. Con la columna nueva, `organization/02_datos.sql` fallaba en cada arranque y los scripts siguientes no corrían. `verificar.sh` no lo vio, porque las bases ya estaban cargadas. Corregido y comprobado repitiendo la carga y con una instalación desde cero en una base temporal. **CustomerTypes y Categories tienen la misma carga: su columna necesita el mismo cuidado.**

### Fase 1.2 y 1.3 · Customers, Catalog y Sales (`b8de590`, `f651d3c`)

| Comprobación | Resultado |
|---|---|
| Reglas nuevas, vistas fallar primero | 8 casos en Customers y 6 en Catalog y Sales |
| Pruebas con las que van contra el sistema levantado | Customers 44 de 44; Catalog 32 de 32; Sales 44 de 44 |
| W2 · lista de pedidos | p95 de **53 ms** en 100 peticiones con 16 190 pedidos (umbral, 500); la más lenta, 86 ms. [Evidencia](../../tools/verificacion/evidencia/20261230-210310-lista-pedidos.json), con `lista-pedidos.sh` |
| W3 · retirados | En verde para países, tipos de cliente y categorías |
| W4 · compatibilidad | [`verificar.sh`](../../tools/verificacion/evidencia/20261230-210240-verificar.json) en verde sobre `f651d3c`: 100 flujos, 232 pruebas, 36 reglas |
| Instalación desde cero | Los tres contextos con carga inicial, en una base temporal, dos veces seguidas |

**Límites.** W2 se midió con peticiones seguidas, no simultáneas, en esta Mac. Entre comprobar que un maestro está activo y usarlo cabe un retiro simultáneo: el alta pasaría con un dato recién retirado. Se acepta: no rompe ninguna referencia.

**La fase 1 está completa.** W1 (doble clic) es de la interfaz y se mide en la fase 5.

### Fase 2 · Base de Angular y Países (`musa-web`, `7cb49a5`)

| Comprobación | Resultado |
|---|---|
| Pruebas unitarias | 27 de 27 |
| E2E contra Musa real, por el gateway | 8 de 8, tres corridas seguidas, sin errores en consola |
| CRUD de Países | Crear, buscar, editar, retirar y reactivar |
| Doble clic al guardar | Un solo `POST` y un solo país. Es el control que W1 necesitará en pedidos |
| D29 | Argentina se ve y no se edita, tampoco escribiendo su dirección |
| Tamaño inicial | 82 kB transferidos (estimación de la compilación) |

**Pendiente:** la revisión de accesibilidad completa y el CI, en la fase 6. Cada corrida E2E gasta 3 de los 676 códigos de país posibles, porque Musa no borra.

### Fase 3 · Sucursales, empleados, tipos de cliente y clientes (`musa-web`, `4e3ce1c`)

| Comprobación | Resultado |
|---|---|
| Pruebas unitarias | 45 de 45 |
| E2E contra Musa real | 18 de 18, con las 8 de Países como red de la refactorización |
| Crear, editar, retirar y reactivar | Sucursales, tipos de cliente y clientes; en empleados se probó hasta retirar |
| Clientes, paginados por Musa (D30) | La búsqueda, los filtros y el total coinciden con la API |
| W3 en la interfaz | Lo retirado no se ofrece en altas y se conserva donde ya estaba; si se retira con el formulario abierto, el error sale en su campo |
| Datos de SQLDeep | `datos.sh`, 16 de 16 después de las pruebas |

**Límites.** Sucursales, empleados y clientes se retiran con un `PUT` de la fila entera. Musa Web la relee justo antes, pero dos personas que editen a la vez el mismo registro siguen pudiendo pisarse: gana la última. Evitarlo exige una versión por fila en Musa. Además, Musa acepta un empleado nuevo en una sucursal retirada: solo la interfaz lo evita.

### Fase 4 · Categorías y productos (`musa-web`, `3c6b734`)

| Comprobación | Resultado |
|---|---|
| Pruebas unitarias | 57 de 57 |
| E2E contra Musa real | 26 de 26 |
| Productos | Crear, editar, cambiar precio, ajustar stock, retirar y reactivar. Editar los detalles no toca ni el precio ni el stock |
| Doble clic al ajustar stock | Un solo ajuste |
| Moneda | Decidido el 30/12/2026: sin símbolo |
| Datos de SQLDeep | `datos.sh`, 16 de 16 después de las pruebas |

## Defecto encontrado en Musa, y corregido: dos ajustes de stock a la vez se pisaban

**Comprobado el 30/12/2026** con un producto nuevo: 100 ajustes de +1, 20 a la vez. Musa respondió `200` a los 100 y el stock quedó en **35**. Es anterior a Musa Web.

**Causa, leída en el código.** `AjustarStock` (`Escrituras.cs`) lee el producto, suma en memoria y escribe el total. Las reservas de pedidos suman dentro del propio `UPDATE`, y por eso no se pisan entre ellas. Un ajuste manual sí puede pisar una reserva que entre en medio.

**Consecuencia, demostrada por la prueba:** al ajustar mientras se reservaba, las unidades finales no cuadraban. Un ajuste podía borrar lo que descontó un pedido, y D5 promete lo contrario.

**Corrección, D32 (`da26b47`), firmada por Cristian Sifuentes el 30/12/2026:** el ajuste usa el mismo `UPDATE` atómico que las reservas, en un único sitio (`MovimientoDeStock`), y el evento lleva los valores que devuelve la base. Las rutas y las respuestas no cambian.

| `R-ajuste-atomico` | Antes | Después |
|---|---|---|
| 100 ajustes de +1 a la vez suman 100 | Falla | Pasa |
| Ajustar mientras se reserva no pierde ni inventa unidades | Falla | Pasa |
| 30 restas a la vez sobre 10 unidades: 10 aceptadas, stock en 0 | Falla | Pasa |

Repetidas tres veces. [`verificar.sh`](../../tools/verificacion/evidencia/20261230-214424-verificar.json) en verde sobre `da26b47`: 100 flujos, 235 pruebas, 37 reglas.

**También, corregido con D33 (`1ea1f63`):** Musa exigía el motivo del ajuste y lo descartaba. Ahora lo guarda con el stock de antes y el de después, y la ficha del producto enseña los últimos (`musa-web`, `fd29c74`). [`verificar.sh`](../../tools/verificacion/evidencia/20261230-221513-verificar.json) en verde: 238 pruebas, 38 reglas.

### Fase 5 · Pedidos (`musa-web`, `7b047a5`)

| Comprobación | Resultado |
|---|---|
| Pruebas unitarias | 63 de 63 |
| E2E contra Musa real | 35 de 35; 9 son de pedidos |
| **W1 · doble clic** | Una sola petición, un pedido y una unidad descontada |
| **W1 · corte de red** | Musa crea el pedido y la respuesta se pierde: al reintentar, la misma clave devuelve **el mismo pedido** y el stock baja una sola vez |
| Ciclo completo | En línea hasta `Completed`; de mostrador, cancelado con su motivo y el stock de vuelta |
| Transición inválida | Otra persona lo canceló antes: se explica y se ve el estado real |
| Sin stock | No se crea nada; al corregir la cantidad, se crea |
| Datos de SQLDeep | `datos.sh`, 16 de 16; colas de muertos vacías |

**Cambio frente al plan:** el alta es una sola página en el mismo orden (tipo, cliente, productos, envío y revisión), no un asistente por pasos. Se ve todo a la vez y hay menos clics.

**Límites.** La clave de un intento vive en la pestaña: si se recarga la página tras un corte, el formulario se pierde y conviene mirar la lista antes de repetir el pedido. La tabla de estados está copiada en la interfaz; si Musa la cambia, hay que cambiarla también allí, aunque Musa sigue teniendo la última palabra.

### Fase 6 · Cierre (`musa-web`, `7a8f1ab`)

| Comprobación | Resultado |
|---|---|
| Accesibilidad automática (axe, WCAG 2.2 A y AA) | Sin fallos en 19 páginas, en claro y oscuro; tampoco con errores, diálogo ni en móvil. Se comprobó que detecta lo roto a propósito |
| Uso solo con teclado | En verde. Antes destapó que el diálogo de confirmación se abría sin foco; corregido |
| Fronteras entre capas | `npm run boundaries`, vistas fallar en una copia alterada |
| CI | En verde en GitHub: dependencias, formato, fronteras, 63 unitarias y compilación |
| E2E contra Musa real | 39 de 39, en local |
| Arquitectura y riesgos | `ARCHITECTURE.md`, en su repositorio |

**No demostrado:** lector de pantalla, personas usándola, otros navegadores que no sean Chrome, varios operadores a la vez y cualquier entorno que no sea esta Mac.

### Tabla final: las nueve tablas

✅ comprobado con E2E contra Musa real · — no aplica

| Tabla | Listar | Crear | Actualizar | Retirar | Reactivar | Prueba, en `musa-web/e2e` |
|---|---|---|---|---|---|---|
| Countries | ✅ | ✅ | ✅ | ✅ | ✅ | `countries.spec.ts` |
| Branches | ✅ | ✅ | ✅ | ✅ | ✅ | `organization.spec.ts` |
| Employees | ✅ | ✅ | ✅ | ✅ | ✅ | `organization.spec.ts` |
| CustomerTypes | ✅ | ✅ | ✅ | ✅ | ✅ | `customers.spec.ts` |
| Customers | ✅ | ✅ | ✅ | ✅ | ✅ | `customers.spec.ts` |
| Categories | ✅ | ✅ | ✅ | ✅ | ✅ | `catalog.spec.ts` |
| Products | ✅ | ✅ | ✅ datos, precio y stock | ✅ | ✅ | `catalog.spec.ts` |
| Orders | ✅ | ✅ en línea y de mostrador | ✅ pagar, despachar, completar | ✅ cancelar | — es definitivo | `orders.spec.ts` |
| OrderLines | ✅ en el pedido | ✅ con el pedido | — es una foto | — con el pedido | — | `orders.spec.ts` |

Las filas originales de SQLDeep se listan y no se editan (D29).

## Preguntas para el decisor

Ninguna abierta. Respondidas el 30/12/2026: D28 a D33; moneda, sin símbolo.

## Estado

| | |
|---|---|
| Comprobado | La API completa de la fase 1, con W2, W3 y W4 en verde |
| Comprobado | Las nueve tablas se operan desde Angular. W1 a W4 en verde |
| Pendiente | Nada de lo acordado. Antes de publicar: autenticación, y lo que la fase 6 dice que no está demostrado |
