# Estación 5 · Spec de una página: Musa distribuido (v1)

[← Scattered v2](README.md) · [Decisiones](04-decisiones.md) · **Anexo: [contratos](05-contratos.md)**

> **Borrador para revisión, 29/12/2026.** Si no cabe en una página, el diseño todavía no está claro. Las «herramientas» de la plantilla FDE son aquí las operaciones que el sistema ofrece (rutas HTTP y eventos); el detalle de campos y versiones está en el anexo. Fecha de corte para comentarios: la puerta de esta estación.

**1 · Propósito.** Vender arte en 20 sucursales de 12 países y en línea, con catálogo, clientes, organización, pedidos, avisos y reportes repartidos en contextos que se despliegan y fallan por separado, sobre las 9 tablas de SQLDeep. Sin romper ningún flujo de Scattered que hoy funciona.

**2 · Usuario y disparador.** *Vendedor de sucursal*: crea un pedido de mostrador. *Cliente en línea*: crea un pedido con dirección de envío. *Operador de Musa*: mantiene el catálogo, los clientes y la organización, y avanza o cancela pedidos. *Sistema interno*: consulta reportes por el gateway privado. Disparadores: una petición HTTP o un evento de otro contexto. **Identidad:** hoy solo la API key del gateway privado; nadie se autentica en el público. **Riesgo aceptado con registro** *(decisor, 29/12/2026)*: sin autenticación de usuarios en la v1, con dos condiciones antes del despliegue en la nube: autenticación (JWT) y la API key fuera del repo, en Vault. Mientras tanto, el `CorrelationId` de cada evento dice qué operación causó cada cambio, aunque no quién.

**3 · Entradas.** Peticiones JSON a `/api/<contexto>/…` (y las rutas viejas de Scattered, vivas con aviso de obsolescencia). Eventos de integración versionados. La carga inicial: los 9 CSV de SQLDeep y los 200 pedidos históricos importados como eventos (D9).

**4 · Instrucciones (reglas de negocio).** Cada contexto es dueño de sus tablas y de sus reglas: código de producto único, precio y stock ≥ 0, cantidad > 0, emails únicos. Un pedido es de mostrador (sucursal + empleado) o en línea (dirección completa), nunca a medias (D15). Su total es la suma de sus líneas, con el precio de hoy como foto (D16). Los estados siguen Created → Paid → Dispatched → Completed, **siempre en ese orden: nada se despacha sin estar pagado**; Failed si la saga no se completa (D14). **Cancelled solo desde Created o Paid**, antes de que la pieza salga: devuelve el stock de inmediato. Un pedido Dispatched ya no se cancela: sigue hasta Completed, y si el cliente no lo quiere es una **devolución** (la pieza se revisa antes de volver al stock), proceso fuera de la v1. Completed tampoco se cancela *(decisor, 29/12/2026; revisado con Farfetch como referencia: con piezas únicas, devolver al stock algo que viaja sería sobreventa)*. No se valida que el empleado sea de la sucursal (A1).

**5 · Operaciones y permisos.** De lectura: todas las `GET` y Reportes. De escritura, cada una con su respuesta a **«¿qué pasa si se usa por error?»**:

| Escritura | Si se usa por error | Mitigación |
|---|---|---|
| Crear o editar producto, categoría, cliente, país, sucursal, empleado | Dato equivocado visible para todos | Reglas en la base; un cambio es un evento auditable; se corrige con otra edición. **Nunca se borra**: se retira (`IsActive = 0`) |
| Cambiar precio | Pedidos nuevos con precio errado | Los pedidos ya creados guardan su foto del precio; el cambio queda en un evento con fecha |
| Cambiar stock a mano | Sobreventa o ventas perdidas | Solo por ajuste con motivo; stock ≥ 0 en la base; la reserva es atómica (D5) |
| Crear pedido | Pedido duplicado o sin stock | Clave de idempotencia por petición; reserva atómica con compensación; el total lo calcula Ventas, no el cliente |
| Avanzar estado (pagar, despachar, completar) | Pedido en un estado que no corresponde | Máquina de estados: una transición inválida responde 409 y no escribe |
| Despachar | Una pieza sale sin estar lista | Solo desde Paid y **con el número de guía del envío**: nadie despacha «sin querer», porque necesita un dato que solo existe si la pieza salió. **Sin vuelta atrás en la v1** *(decisor, 29/12/2026)* |
| Cancelar pedido | Venta perdida | Solo desde Created o Paid; devuelve el stock; queda el evento. **Reabrir no existe**: se crea un pedido nuevo |
| Reservar o liberar stock (Ventas → Catálogo) | Stock bloqueado o liberado dos veces | Idempotente por `OrderId`; liberar algo ya liberado no hace nada |
| Importar el historial (D9) o reconstruir Reportes | Duplicar o deformar la historia | **Aprobación humana**: comando del operador, nunca un servicio; idempotente; `datos.sh` y `ejercicios.sh` lo verifican |
| Reenviar mensajes de la cola de muertos | Efecto doble | **Aprobación humana**; el inbox ignora lo ya procesado (D6) |

**6 · Memoria (estado).** Cada contexto guarda solo lo suyo en su base (D3), más **copias locales** de lo ajeno alimentadas por eventos (D4): Ventas copia clientes, sucursales, empleados y nombre y precio de producto; Clientes copia países. Ventas guarda eventos (fuente de verdad) y su proyección relacional (D7). Reportes es una proyección de las 9 tablas. Outbox e inbox por base (D6). Datos personales: los de SQLDeep (nombre, email, teléfono); **nunca datos de tarjeta** (D13). **La retención de los datos personales y de la cola de muertos se define antes de la nube** (LFPDPPP en México; GDPR si hubiera clientes europeos), junto con la autenticación *(decisor, 29/12/2026)*.

**7 · Parada.** Reserva de stock: 2 s de espera, 2 reintentos con espera creciente; si falla, la saga compensa y el pedido queda Failed. Mensajes: 5 reintentos con espera exponencial y luego la cola de muertos, que revisa una persona. Ninguna operación reintenta para siempre. *Valores iniciales aprobados por el decisor el 29/12/2026; viven en la configuración y se ajustan al medir en el paso 3.*

**8 · Criterio de éxito.** Las cinco condiciones firmadas en la [estación 1](01-intencion.md#criterio-de-éxito-firmado), medidas por `tools/verificacion/verificar.sh` y por las funciones de aptitud que faltan (caos, sobreventa, contratos, datos de pago).

**9 · Fallos y mitigaciones.** RabbitMQ caído → el outbox guarda y el relevo publica al volver. Mensaje repetido → el inbox lo ignora. Catálogo caído → no se crean pedidos (no se vende a ciegas); lo demás sigue. Copia local atrasada → el error lo explica y se reintenta. Reportes caído o atrasado → los reportes muestran datos viejos, pero ninguna venta se detiene: Reportes solo lee y se pone al día al volver con los mensajes que esperaban en su cola. Un consumidor que no entiende una versión → la deja en la cola de muertos y avisa; los contratos admiten v1 y v2 a la vez (D10). Memoria agotada → `memoria.sh` y perfiles (paso 1.6).

**10 · Lo que NO hace.** No cobra ni guarda tarjetas. No autentica usuarios finales. No borra datos: retira o cancela. No usa transacciones distribuidas ni JOIN entre bases. No valida empleado contra sucursal. No recalcula los totales del historial. No gestiona devoluciones. No envía emails reales en la v1: Notificaciones los registra. Reportes no escribe. No hay varios vendedores, ni Kafka, ni Kubernetes.

**Nombres (punto 3, D19):** todo en inglés, también las tablas de cada contexto; Reportes conserva el español de SQLDeep *(decisor, 29/12/2026)*.

**Puerta de salida.** [ ] Cabe en una página (hoy ≈ 1 290 palabras: unas dos). [x] Cada escritura respondió «¿qué pasa si se usa por error?». [ ] El decisor la revisó y la firmó, con comentarios por sección. *Secciones 1 a 10 revisadas y aprobadas una por una el 29/12/2026, con cambios en la 4 (pagar antes de despachar, cancelar solo antes del despacho), la 5 (número de guía), la 6 (retención) y la 9 (Reportes caído). Falta revisar el anexo de contratos y la firma.*
