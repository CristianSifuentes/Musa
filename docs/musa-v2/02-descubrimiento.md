# Estación 2 · Descubrimiento: bitácora, glosario y alcance

[← Scattered v2](README.md) · [Estación 1](01-intencion.md)

## El problema, en palabras del cliente
> Scattered es distribuido pero con un dominio de juguete. Hay que usar las nuevas tablas y la organización de las 9 tablas, tomar lo mejor de los dos mundos y que el nuevo sistema pueda crecer en la nube.

## Quién hace el proceso y quién decide
Una persona: diseña, construye, opera y decide. Revisa cada cambio en VS Code antes del commit.

## Hallazgos (con datos de SQLDeep y del código de Scattered)
| # | Hallazgo | Fuente |
|---|---|---|
| H1 | Musa son 9 tablas en 4 capas con **1 020 filas**: 12 países, 8 categorías, 4 tipos de cliente, 20 sucursales, 40 empleados, 100 clientes, 39 productos, 200 pedidos y 597 líneas | `SQLDeep/cvs/`, `sqlserver/01_crear_tablas.sql` |
| H2 | Los 200 pedidos van del 2023-01-05 al 2024-12-31: 124 Completado, 30 Enviado, 25 Cancelado y 21 En proceso. Ningún pedido tiene más de 5 líneas | `08_Pedidos.csv`, `09_DetallePedidos.csv` |
| H3 | **En 190 de los 200 pedidos, el empleado que atendió pertenece a otra sucursal** (es el tema del ejercicio 89) | cruce `Pedidos` × `Empleados` |
| H4 | Los 39 productos están activos; el stock máximo es 484; un óleo «original» firmado tiene 399 unidades | `07_Productos.csv` |
| H5 | Ningún pedido tiene notas, y todos los clientes tienen teléfono | CSV |
| H6 | El pedido de Musa **no tiene dirección de envío ni datos de pago**: es una venta de mostrador (sucursal + empleado). El de Scattered lleva dirección y **tarjeta con CVV en claro** | `Pedidos` frente a `OrderCreated` |
| H7 | Los estados no coinciden: Scattered usa Created → Paid → Dispatched → Completed y no tiene cancelación; Musa usa En proceso → Enviado → Completado y Cancelado, sin un estado «pagado» | `OrderStatus`, `Pedidos.Estado` |
| H8 | El producto de Scattered es nombre + descripción + stock + precio, partido entre MySQL y Mongo. El de Musa agrega código único, categoría, `CHECK` sobre precio y stock, y `Activo` | `Products` frente a `Productos` |

## Requisitos funcionales (v1)
| Quién lo necesita | Qué resultado espera | Cómo se evalúa | Fallo aceptable |
|---|---|---|---|
| Catálogo | Alta y edición de productos con categoría, precio y stock, con las reglas de SQLDeep (código único, precio ≥ 0, stock ≥ 0) | Pruebas de los `CHECK` y del `UNIQUE` | Ninguno sobre las reglas |
| Ventas | Crear un pedido de un cliente, en una sucursal y atendido por un empleado, con líneas que guardan la foto del precio | Un pedido de punta a punta entre servicios | Notificación demorada, sí; pedido perdido, no |
| Ventas | Transiciones En proceso → Pagado → Enviado → Completado, siempre en ese orden, y Cancelado solo desde En proceso o Pagado (devuelve el stock); Enviado y Completado no se cancelan: eso sería una devolución, fuera de la v1. *Pagado agregado por A2; regla revisada en la spec el 29/12/2026* | Prueba de la máquina de estados | Ninguno |
| Maestros | Altas y cambios de países, sucursales, empleados, tipos de cliente y clientes, que llegan a quien guarda una copia | Copias locales iguales a la fuente | Retraso de segundos (consistencia eventual) |
| Notificaciones | Recibo al crear un pedido y aviso al cambiar de estado, una sola vez | Un duplicado produce un solo efecto | Retraso, sí; duplicado, no |
| Reportes | Las 9 tablas juntas, de solo lectura, para responder las preguntas de negocio | **Los 89 ejercicios de lectura dan la respuesta oficial** | Retraso de segundos |

## Requisitos no funcionales y restricciones
- **No disruptivo:** los flujos documentados en `docs/flow/` siguen funcionando mientras conviven con el dominio nuevo, y la verificación de 30/30 se vuelve la prueba de regresión.
- **Evolutivo:** contratos versionados, rutas viejas con aviso de obsolescencia, y expandir → migrar → contraer.
- **Nube sin ataduras:** el código depende de abstracciones (descubrimiento, secretos, bus); el proveedor es un adaptador.
- **Memoria:** el perfil `nucleo` cabe en 3 GB de Docker.
- **Seguridad:** ningún dato de tarjeta guardado; secretos solo en Vault o en el entorno.
- **Reproducible:** versiones fijas de imágenes y paquetes; el sistema se reconstruye desde cero con un comando.

## Glosario del lenguaje común (hoja K.5)
| Término en el código (inglés, D19) | Término de Musa | Qué significa aquí | No confundir con |
|---|---|---|---|
| Product | **Producto** (también «obra») | Lo que se vende: código único, categoría, precio de hoy y stock | El precio de la línea |
| Category | **Categoría** | Agrupa productos: Pintura, Escultura, Libros de Arte… | — |
| Order | **Pedido** | Una venta: cliente + sucursal + empleado + líneas + estado + total | El «carrito» (no existe) |
| OrderLine | **Detalle del pedido** | Producto × cantidad × **precio unitario al momento de la venta** | `Productos.Precio`, que es el precio de hoy |
| Created | **En proceso** | Recién creado | — |
| Paid | **Pagado** | Pagado y pendiente de despacho. Musa no lo tenía; se conserva de Scattered (A2) | El pago en sí (no se guardan datos de tarjeta) |
| Dispatched | **Enviado** | Salió de la sucursal o del almacén | — |
| Completed | **Completado** | Entregado | — |
| Cancelled *(nuevo)* | **Cancelado** | Anulado **antes de despacharse** (desde En proceso o Pagado); devuelve el stock. Después del despacho no es cancelación sino devolución, fuera de la v1. Se agrega porque el historial tiene 25 | Un pedido borrado (nunca se borra) |
| Failed | **Fallido** | Estado técnico de Scattered: el pedido no pudo completarse | Cancelado (decisión de negocio) |
| DeliveryDetails | **Dirección de envío** | Calle, ciudad y país de un pedido en línea (A3) | La sucursal (pedido de mostrador) |
| Local copy (hoy `ProductName` en Orders) | **Copia local** o **foto de referencia** | Lo que un contexto guarda de otro para no depender de él en cada operación | Una caché (la copia es parte del modelo) |
| Customer | **Cliente** | Quien compra: nombre, email único, país, ciudad y tipo | Un suscriptor (puede no ser cliente) |
| Country | **País** | Uno de los 12 de Musa, con su código de dos letras | La ciudad (texto libre) |
| Subscription | **Suscripción** | Un email que pidió novedades | Un cliente (puede no serlo) |
| Branch / Employee | **Sucursal** / **Empleado** | Dónde y quién vendió | Vendedor de una plataforma (eso es «después») |
| CustomerType | **Tipo de cliente** | Regular, Premium, Corporativo, VIP | — |

## Alcance (hoja K.4 · urgente e importante)
| v1 (importante y urgente) | Después (importante, no urgente) | Fuera |
|---|---|---|
| Las 9 tablas repartidas por contexto, con sus datos de SQLDeep | Varios vendedores (marketplace) | Kafka |
| Venta de mostrador **y en línea** con dirección de envío (A3) | | |
| Catálogo, Ventas, Clientes, Organización, Notificaciones y Reportes | Pago con pasarela (con aprobación humana) | Transacciones distribuidas (2PC) |
| Outbox e inbox idempotente | Kubernetes | Microservicio por tabla |
| .NET 10 LTS, imágenes, versiones fijas | Autenticación de usuarios (JWT) | |
| Los 89 ejercicios de lectura contra Reportes | Otro broker (Service Bus, SQS) | |
| Despliegue de referencia en Azure | Varios países con equipos propios | |

## Ambigüedades (se marcan; no se inventan respuestas)
Respondidas por el cliente el 28/12/2026.

| # | Ambigüedad | Decisión del cliente | Consecuencia en el diseño |
|---|---|---|---|
| A1 | En 190 de los 200 pedidos el empleado es de otra sucursal (H3) | **No se valida**; Reportes lo muestra | El historial se importa tal cual; los pedidos nuevos tampoco exigen la regla. El ejercicio 89 sigue mostrando el caso |
| A2 | Scattered tiene «Pagado» y Musa no (H7) | **Se conservan los estados de Scattered** | Ventas usa Created → Paid → Dispatched → Completed, más `Failed`, y **se agrega `Cancelled`**, porque el historial tiene 25 cancelados (D14). `markaspaid` sigue siendo una ruta válida |
| A3 | El pedido de Musa no tiene dirección ni pago (H6) | **Mostrador y en línea** | Sucursal y empleado pasan a ser opcionales, **los dos o ninguno**; se reutiliza `DeliveryDetails` de Scattered como dirección de envío opcional. La tarjeta sigue sin guardarse (D13, D15) |
| A4 | ¿El óleo «original» con 399 unidades es un original o una reproducción? (H4) | Se respeta el dato | Pregunta de negocio; ninguna regla en el código |
| A5 | `Pedidos.Total` es un dato derivado de las líneas | **Pedidos nuevos: las líneas; historial: tal cual** | Un pedido nuevo calcula su total; el historial conserva el suyo, y el ejercicio 77 sigue detectando descuadres (D16) |

## Criterio de éxito
El de la [estación 1](01-intencion.md#criterio-de-éxito-firmado), firmado el 28/12/2026.

## Puerta de salida
- [x] El cliente revisó esta bitácora y confirma que refleja su realidad.
- [x] Las ambigüedades A1 a A5 tienen respuesta del cliente (28/12/2026).
- [x] El alcance v1 es pequeño a propósito, y el criterio de éxito se puede medir sin interpretación.

**Confirmado por Cristian Sifuentes, 28/12/2026.**
