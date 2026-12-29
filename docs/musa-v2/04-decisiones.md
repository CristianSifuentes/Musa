# Estación 4 · Tamaño justo: decisiones y riesgos

[← Scattered v2](README.md) · [Estación 3](03-auditoria.md)

**Aprobadas por el cliente el 28/12/2026: D1 a D16; el 29/12/2026: D17 y D18.** Cada decisión grande compara al menos tres alternativas (hoja K.6): **reusar o comprar**, **la propuesta de la IA** y **una simplificada**. Registra lo que se acepta y la función de aptitud que la vigila. Cada riesgo tiene respuesta y dueño (hoja K.7). Fecha de corte para comentarios: la puerta de la estación 4.

## Tamaño justo: un servicio por contexto, nunca por tabla
La auditoría mostró ≈ 0,3 pedidos al día: el volumen no pide distribuir. Lo pide el objetivo (aprender a operar un sistema distribuido que crezca en la nube), así que se distribuye **lo mínimo que el dominio justifica**:

| Contexto | Tablas | Proceso propio | Nace de |
|---|---|---|---|
| Catálogo | `Categorias`, `Productos` | Sí (API de escritura, API de lectura, consumer) | Products |
| Ventas | `Pedidos`, `DetallePedidos` | Sí (API, consumer) | Orders |
| Clientes | `TiposCliente`, `Clientes` | Sí | Nuevo |
| Organización | `Paises`, `Sucursales`, `Empleados` | Sí | Nuevo |
| Notificaciones | — | Sí (consumer) | Emails |
| Reportes | las 9, solo lectura | Sí | Nuevo, detrás de `reports/` |
| Suscripciones | — | Ya existe | Subscriptions |

## Decisiones

| # | Decisión | Alternativas descartadas | Lo que se acepta | Función de aptitud |
|---|---|---|---|---|
| **D1** | **Evolucionar Scattered en su lugar**, rama `features/musa-v2` desde `integration-flow` | Repo nuevo copiado (rompe el linaje: es una bifurcación). Reescribir desde cero (disruptivo; pierde 12 arreglos verificados) | Convivir un tiempo con dos dominios | Los flujos de `docs/flow/` pasan en cada paso |
| **D2** | **SQL Server** para el modelo relacional (decisión del cliente) | PostgreSQL: SQLDeep tiene sus scripts, ≈ 50–100 MiB nativo en ARM, gestionado en las tres nubes. MySQL: el que usa Scattered, sin scripts de SQLDeep | **Memoria:** el contenedor midió 637 MiB. **ARM:** en el Mac corre emulado (amd64). **Nube:** tiende a Azure (Azure SQL); en AWS va en RDS for SQL Server, con licencia más cara | Presupuesto de memoria del perfil `nucleo` ≤ 3 GB. Ninguna consulta con sintaxis exclusiva de SQL Server fuera de los repositorios |
| **D3** | **Una base por contexto dentro de una sola instancia** de SQL Server (`musa_catalogo`, `musa_ventas`, `musa_clientes`, `musa_organizacion`, `musa_reportes`); en la nube, bases separadas (o un *elastic pool*) | Una base con un esquema por contexto (más fácil, pero invita a hacer JOIN entre contextos). Una instancia por contexto (5 × 637 MiB: no cabe) | Sin FK entre contextos: las 5 FK cruzadas pasan a copias locales | **Ninguna consulta toca la base de otro contexto** (prueba de arquitectura); cada usuario de base solo tiene permisos en la suya |
| **D4** | **Copias locales alimentadas por eventos** para los datos de referencia de otro contexto (clientes, sucursales, empleados y nombres de producto en Ventas; países en Clientes) | Preguntar por HTTP en cada pedido (acopla la disponibilidad: si Clientes cae, no se vende). Base compartida (deshace la distribución) | Consistencia eventual: una copia puede ir unos segundos detrás | El retraso de las copias se mide; una alerta salta si pasa de un umbral |
| **D5** | **Saga orquestada por Ventas**: la reserva de stock en Catálogo es una llamada síncrona con compensación; todo lo demás, por eventos | Coreografía pura por eventos (el stock queda «en vuelo» y es difícil razonar sobre la sobreventa). Transacción distribuida (2PC: fuera de alcance) | Ventas depende de Catálogo **solo** para reservar | **Cero sobreventa** con N compradores simultáneos (el ejercicio 95, distribuido) |
| **D6** | **Outbox e inbox en `Shared.Communication`**: el evento se guarda en la misma transacción que el cambio y un relevo lo publica; cada consumidor ignora lo que ya procesó | Comprar (MassTransit, con outbox; su v9 pasó a licencia comercial). Dejarlo como está (crear un producto ya no es atómico hoy) | Una tabla de outbox y una de inbox por base de contexto | Apagar RabbitMQ durante la operación no pierde ni duplica nada |
| **D7** | **Ventas conserva el event sourcing** de Orders y **proyecta** `Pedidos` y `DetallePedidos` a SQL Server con las columnas exactas de SQLDeep | Abandonar el event sourcing (pierde la fortaleza de Scattered). Event sourcing sin proyección relacional (los ejercicios no tendrían dónde correr) | Dos representaciones del pedido: la de eventos manda y la relacional se deriva | La proyección coincide con los eventos; los 89 ejercicios de lectura dan la respuesta oficial |
| **D8** | **`PedidoID` entero** asignado por Ventas, conservando los IDs 1–200 del historial; el `AggregateId` del event store se deriva del entero | Solo `Guid` (rompe las comparaciones con SQLDeep). Solo entero (el event store de Scattered usa `Guid`) | Dos identificadores con una correspondencia fija | Una prueba de ida y vuelta entero ↔ `Guid` |
| **D9** | **Los 200 pedidos históricos se importan como eventos** (`OrderCreated` v2 con su fecha original más sus transiciones) | Cargarlos solo en la proyección (los eventos y la tabla no coincidirían). No importarlos (Reportes no tendría historia) | Una herramienta de importación idempotente | Conteos y totales iguales a SQLDeep tras importar |
| **D10** | **Contratos versionados**: `OrderCreated` v2 convive con v1, y los consumidores leen las dos | Cambiar el contrato en caliente (rompe a los consumidores). Un evento nuevo con otro nombre por cada cambio (multiplica tipos) | El código de lectura entiende dos versiones mientras haya mensajes v1 | Pruebas de contrato con ejemplos grabados de v1 y v2 |
| **D11** | **Plataforma de nube agnóstica, Azure de referencia**: .NET 10 LTS, imágenes por servicio, Aspire orquesta todo y publica a Azure Container Apps | Kubernetes en v1 (más operación de la que el volumen justifica). Un proveedor sin abstracciones (atadura) | Adaptadores: Consul → DNS de la plataforma, Vault → Key Vault; RabbitMQ en local y en la nube (o Service Bus como adaptador, después) | El sistema completo se levanta desde cero con un comando, en local y en la nube |
| **D12** | **Logs, métricas y trazas por OpenTelemetry**; Graylog sale del perfil `nucleo` | Mantener Graylog + Elasticsearch siempre (1 GB solo para logs). Sin observabilidad (no se puede operar) | Un presupuesto de retención para lo que se guarda | Una petición se sigue de punta a punta entre servicios (traza única) |
| **D14** | **Estados de Scattered** (A2): Created → Paid → Dispatched → Completed, más `Failed`, y se agrega `Cancelled` al final del enum (compatible). En Reportes, `Pedidos.Estado` guarda el texto de Musa: En proceso, Pagado, Enviado, Completado, Cancelado, Fallido. Al importar: En proceso → Created, Enviado → Dispatched, Completado → Completed, Cancelado → Cancelled | Los estados de Musa en el código (más fiel a SQLDeep, pero el cliente prefirió conservar Scattered). Sin `Cancelled` (los 25 cancelados no se podrían importar) | Dos vocabularios con una tabla de correspondencia fija. Los pedidos históricos nunca pasan por Pagado, así que los ejercicios no cambian | Prueba de ida y vuelta de la correspondencia; los 89 ejercicios sobre el historial |
| **D15** | **Mostrador y en línea** (A3): `SucursalID` y `EmpleadoID` opcionales, los dos o ninguno; dirección de envío opcional con el `DeliveryDetails` de Scattered (calle, ciudad, país). En Reportes, esas dos columnas admiten `NULL` y la dirección son tres columnas al final de `Pedidos` | Solo mostrador (lo que dice SQLDeep). Un «empleado web» ficticio para los pedidos en línea (datos falsos) | El esquema de Reportes se aparta de SQLDeep en eso. Los reportes por sucursal usan `LEFT JOIN` o una fila «en línea» | Los 89 ejercicios siguen dando lo mismo sobre el historial (todo él es de mostrador); una prueba rechaza «sucursal sin empleado» |
| **D16** | **El total** (A5): los pedidos nuevos lo calculan de sus líneas; el historial se importa con su total original | Recalcular el historial (cambiaría los reportes frente a SQLDeep). Confiar en el total que mande el cliente (manipulable) | Puede haber descuadres históricos, y son visibles | El ejercicio 77 detecta los descuadres del historial; ningún pedido nuevo tiene descuadre |
| **D17** | **Los 9 CSV de SQLDeep se copian a Scattered** (`tools/sqlserver/datos/`), con el commit de origen anotado | Montarlos desde la carpeta local de SQLDeep (Scattered no arrancaría en otra máquina ni en la nube) | Dos copias de los mismos datos; si SQLDeep cambia un CSV, se vuelve a copiar | Conteos por base iguales a los de SQLDeep; se reconstruye desde cero sin SQLDeep |
| **D18** | **Ventas no recibe datos en el paso 2**: los 200 pedidos entran después como eventos (D9) y la tabla se deriva de ellos (D7). Reportes sí tiene el historial desde el paso 2 | Cargar `musa_ventas` desde el CSV ya (habría dos fuentes del mismo pedido y habría que regenerar la tabla al importar los eventos) | Ventas vacía hasta su paso | Los 89 ejercicios corren contra Reportes, no contra Ventas |
| **D13** | **Los datos de pago no se guardan**: el modelo de Musa no los tiene | Guardar la tarjeta cifrada (sigue siendo un dato regulado sin necesidad). Mantenerla como hoy (en claro) | El pago real será un contexto aparte, «después», con aprobación humana | Ningún evento ni tabla contiene un número de tarjeta (prueba de escaneo) |

## Riesgos (hoja K.7)
| Riesgo | Impacto | Severidad | Frecuencia | Respuesta | Dueño |
|---|---|---|---|---|---|
| Un evento se pierde entre la base y RabbitMQ | Pedido sin recibo; copias desactualizadas | Alta | Media | **Resolver antes** (D6, outbox) | Plataforma |
| Un evento llega dos veces | Stock o avisos duplicados | Alta | Alta (entrega «al menos una vez») | **Resolver antes** (D6, inbox) | Plataforma |
| Sobreventa por dos compradores simultáneos | Venta de algo que no hay | Alta | Baja | **Resolver antes** (D5, reserva atómica) | Catálogo |
| Una copia local atrasada (cliente recién creado que Ventas aún no ve) | Un pedido rechazado por un cliente que sí existe | Media | Media | **Mitigar**: el error lo explica; se reintenta | Ventas |
| La migración del historial sale distinta de SQLDeep | Reportes con números falsos | Alta | Media | **Resolver antes**: conteos, totales y los 89 ejercicios de lectura como verificación | Ventas y Reportes |
| SQL Server agota la memoria de Docker (637 MiB más el resto; **medido en el paso 1.7: 1,14 GiB**, núcleo 1 990 MiB) | Caídas como las de Graylog | Media | Media | **Mitigar**: una sola instancia, perfiles, presupuesto medido | Plataforma |
| Deriva de contratos entre servicios | Un consumidor que deja de entender | Media | Media | **Mitigar**: D10 y pruebas de contrato | Todos |
| Eventos viejos con tarjeta en claro en el event store de Orders | Dato regulado guardado | Alta | Cierta (ya existen) | **Resolver antes de la nube**: purgar los pedidos de prueba de Scattered al migrar | Ventas |
| Atadura a Azure | Costo de salida | Media | Baja | **Aceptar con registro** (D11, adaptadores) | Arquitectura |
| Sin autenticación de usuarios: cualquiera que llegue al gateway público crea, edita o cancela; la API key del privado está en el repo | Cambios no autorizados, sin saber quién los hizo | Alta | Baja en local, cierta en la nube | **Aceptar con registro** en la v1 (decisor, 29/12/2026). **Antes de la nube:** autenticación (JWT) y la API key en Vault. Mientras tanto, el `CorrelationId` de cada evento traza qué operación causó el cambio | Plataforma |
| Los registros de Consul no persisten | Servicios que no arrancan tras reiniciar | Media | Media | **Mitigar**: registro automático al arrancar el servicio | Plataforma |

## Puerta de salida
- [x] Cada contexto tiene su escalón (proceso propio) y su porqué.
- [x] El decisor revisó y aprobó las decisiones D1–D16 (D7–D9 explicadas una por una).
- [x] Cada riesgo tiene respuesta y dueño.

**Aprobado por Cristian Sifuentes, 28/12/2026.**
