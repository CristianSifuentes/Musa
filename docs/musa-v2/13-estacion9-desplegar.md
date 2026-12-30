# Estación 9 · Integrar y desplegar: la contracción por escalones

[← Scattered v2](README.md) · [Estación 8](12-estacion8-evaluar.md) · Plan FDE v4, anexo O

D22 y D23 aprobaron **expandir → migrar → contraer**: Catalog y Sales nacieron al lado de Products y Orders. Expandir está hecho (pasos 4 a 6). Esta estación lleva el tráfico a los servicios nuevos y retira los viejos **por escalones**, con una condición para avanzar, otra para volver y un interruptor que cualquiera puede usar.

## Escalones

| Escalón | Qué cambia | Condición para avanzar | Estado |
|---|---|---|---|
| 1 · Rutas nuevas y aviso | El gateway público expone cada contexto (`/api/sales/orders`, `/api/catalog/products` y `/categories`, `/api/customers`, `/api/organization`). Las rutas viejas `order-ms/` y `product-ms/` siguen y responden con `Deprecation` y `Link: rel="successor-version"` (RFC 9745). La reserva y las copias locales no se exponen | `flujos.sh` en verde con las comprobaciones nuevas, incluido el **criterio de éxito 1 de punta a punta por el gateway** | **Hecho** |
| 2 · Sombra | Quien consume las rutas viejas migra a las nuevas; se mide cuánto tráfico sigue llegando a `order-ms/` y `product-ms/` | Tráfico a las rutas viejas en 0 durante una ventana acordada | Pendiente: en este laboratorio no hay consumidores externos, así que la ventana se reduce a comprobarlo en el gateway |
| 3 · Limitado | Las rutas viejas responden 410 Gone con el enlace al sucesor; los servicios viejos siguen vivos detrás, sin tráfico | Una semana de operación sin incidencias; estación 8 cruzada | Requiere D24 |
| 4 · Completo | Se retiran Products (API de escritura, lectura y consumer, MySQL y la vista de Mongo) y Orders (API, consumer y su event store tras exportarlo); sus flujos salen de la línea base **en el mismo commit**, como manda la regla | Escalón 3 sostenido; exportación del event store verificada | Requiere D24 |

## Interruptor de apagado

Volver al escalón anterior es revertir la configuración del gateway (`src/Api/Public/Scattered.API.Public/appsettings.json`) y reiniciarlo. Hasta el escalón 3 inclusive, los servicios viejos siguen corriendo, así que volver no pierde datos. Se usa si una comprobación de `flujos.sh` falla tras un cambio de escalón o si aparece en la cola de muertos un mensaje de un contexto nuevo.

## D24 · propuesta, pendiente de firma

| Decisión | Alternativas descartadas | Por qué | Consecuencia que se acepta | Cómo se comprueba |
|---|---|---|---|---|
| **Retirar Products y Orders por escalones (3 y 4 de arriba)** una vez cruzada la estación 8, exportando antes el event store de Orders (223 eventos) | Retirarlos de golpe. Mantenerlos para siempre (dos modelos de pedido y de producto, MySQL solo para Products, más memoria en el Mac de 8 GB) | Cada escalón se puede deshacer hasta el 4; la memoria y la carga cognitiva bajan al retirar 5 procesos y MySQL | Los flujos de `integration-flow` sobre pedidos y productos dejan la línea base; la referencia histórica es el event store exportado | `flujos.sh` en verde en cada escalón; `memoria.sh` muestra el ahorro; el export se vuelve a leer completo |
