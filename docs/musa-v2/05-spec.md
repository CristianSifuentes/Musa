# Estación 5 · Spec de una página: Musa distribuido (v1)

[← Scattered v2](README.md) · [Decisiones](04-decisiones.md) · **Anexo: [contratos y mitigaciones](05-contratos.md)**

**1 · Propósito.** Vender arte en 20 sucursales de 12 países y en línea, sobre las 9 tablas de SQLDeep, con contextos que se despliegan y fallan por separado. Sin romper ningún flujo de Scattered que hoy funciona.

**2 · Usuario y disparador.** Vendedor de sucursal (pedido de mostrador), cliente en línea (pedido con envío), operador de Musa (catálogo, clientes, organización; avanza o cancela pedidos) y sistema interno (reportes, por el gateway privado). Dispara una petición HTTP o un evento. **Identidad:** sin autenticación de usuarios en la v1, riesgo aceptado; antes de la nube, JWT y la API key en Vault.

**3 · Entradas.** JSON a `/api/<context>/…` (las rutas viejas siguen, con aviso de obsolescencia), eventos versionados, y la carga inicial: los 9 CSV y los 200 pedidos históricos como eventos (D9).

**4 · Reglas.** Cada contexto es dueño de sus tablas y reglas: código de producto único, precio y stock ≥ 0, cantidad > 0, emails únicos. Pedido de mostrador (sucursal + empleado) o en línea (dirección completa), nunca a medias (D15). Total = suma de las líneas, con el precio del día como foto (D16). Estados en orden estricto: `Created → Paid → Dispatched → Completed`; nada se despacha sin pagar; `Failed` si la saga no termina (D14). **Se cancela solo desde `Created` o `Paid`**, y devuelve el stock; después del despacho es una devolución, fuera de la v1. No se valida empleado contra sucursal (A1).

**5 · Operaciones de escritura y su error posible.** Detalle en el anexo.

| Escritura | Si se usa por error → mitigación |
|---|---|
| Altas y cambios de maestros | Dato equivocado → reglas en la base; evento auditable; nunca se borra, se retira |
| Precio | Precio errado → los pedidos hechos guardan su foto |
| Ajuste de stock | Sobreventa → solo con motivo; stock ≥ 0; reserva atómica (D5) |
| Crear pedido | Duplicado o sin stock → clave de idempotencia; reserva con compensación; el total lo calcula Sales |
| Pagar, completar | Estado incorrecto → máquina de estados: `409` sin escribir |
| Despachar | Pieza que sale sin estar lista → solo desde `Paid` y con número de guía; sin vuelta atrás |
| Cancelar | Venta perdida → solo desde `Created` o `Paid`; reabrir no existe |
| Reservar o liberar stock | Doble efecto o pieza bloqueada → idempotente por `OrderId`; vence a los 15 min sin confirmar |
| Importar historial, reconstruir Reportes, reenviar la cola de muertos | Historia duplicada o efecto doble → **aprobación humana**; idempotente; inbox (D6) |

**6 · Memoria.** Cada contexto guarda lo suyo (D3) y copias locales de lo ajeno, por eventos (D4). Sales guarda eventos (la verdad) y su proyección (D7); Reportes proyecta las 9 tablas; outbox e inbox por base (D6). Datos personales de SQLDeep; nunca tarjetas (D13). La retención se define antes de la nube.

**7 · Parada.** Reserva: 2 s y 2 reintentos; si falla, compensa y `Failed`. Mensajes: 5 reintentos exponenciales y luego la cola de muertos, que revisa una persona. Nada reintenta para siempre. Valores en configuración.

**8 · Criterio de éxito.** Las cinco condiciones de la [estación 1](01-intencion.md#criterio-de-éxito-firmado), medidas por `verificar.sh` y las funciones de aptitud que faltan (caos, sobreventa, contratos, datos de pago).

**9 · Fallos.** RabbitMQ caído → el outbox guarda y publica al volver. Mensaje repetido → el inbox lo ignora. Catalog caído → no se vende a ciegas; lo demás sigue. Copia local atrasada → error claro y reintento. Reportes caído → reportes viejos, ventas intactas. Versión desconocida → cola de muertos y aviso (D10). Memoria → `memoria.sh` y perfiles.

**10 · Lo que NO hace.** No cobra ni guarda tarjetas. No autentica usuarios. No borra. Sin 2PC ni JOIN entre bases. No valida empleado contra sucursal. No recalcula el historial. No gestiona devoluciones. No envía emails reales. Reportes no escribe. Sin marketplace, Kafka ni Kubernetes. **Nombres:** todo en inglés salvo Reportes (D19).

**Puerta de salida.** [x] Cabe en una página. [x] Cada escritura respondió «¿qué pasa si se usa por error?». [x] Revisada y firmada por el decisor. *Secciones 1–10 y el anexo aprobados parte por parte el 29/12/2026.*

**Firmado por Cristian Sifuentes, 29/12/2026.**
