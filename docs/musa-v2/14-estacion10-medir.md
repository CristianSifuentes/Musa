# Estación 10 · Medir y cerrar: el criterio de éxito contra la evidencia

[← Scattered v2](README.md) · [Estación 9](13-estacion9-desplegar.md) · Plan FDE v4, anexo M

La v1 se cierra con el mismo criterio con el que empezó: las [cinco condiciones firmadas](01-intencion.md#criterio-de-éxito-firmado) el 28/12/2026. Cada una se mide con una función de aptitud que deja [archivo de evidencia](12-estacion8-evaluar.md#evidencia); lo que no tiene evidencia se dice que falta.

| Condición | Cómo se mide | Línea base (paso 1.1) | Hoy | Estado |
|---|---|---|---|---|
| 1 · Un pedido de punta a punta entre al menos 4 servicios (gateway, Ventas, Catálogo y Clientes) | `flujos.sh`: pedido por el gateway público, leído por el gateway, con la reserva confirmada en Catalog y el cliente de la copia de Customers | No existía | Comprobado desde `b4b39f9` | **Cumplida** |
| 2 · Ningún pedido se pierde ni se vende dos veces aunque se apague RabbitMQ **o cualquier servicio** | `caos.sh`: RabbitMQ caído (fase A), Orders.Consumer caído (B), Sales caído y Catalog caído (C); el stock del producto vendido debe cuadrar | Sin prueba de caos | 0 perdidos, 0 duplicados y stock exacto | **Cumplida** desde la fase C (Customers caído no cambia pedidos: Sales usa su copia) |
| 3 · Los 89 ejercicios de lectura iguales contra Reportes y contra el original | `ejercicios.sh` | No existía | 89/89 | **Cumplida** |
| 4 · Ningún flujo documentado se rompe; las rutas viejas avisan su obsolescencia | `flujos.sh` | 35/35 | 100/100; `order-ms/` y `product-ms/` responden con `Deprecation` y su sucesor | **Cumplida** |
| 5 · El perfil `nucleo` cabe en 3 GB y se reconstruye desde cero con un comando | `memoria.sh`; reconstrucción en un clon vacío | Sin medir | Núcleo ≈ 2,1 a 2,3 de 3 GB; reconstrucción en 1 min 58 s sobre `abe33f8` (30/12/2026), con `verificar.sh` en verde en el clon | **Cumplida** |

## Contrapesos

Una mejora que empeora otra cosa no cuenta. Se vigilan junto al criterio: la memoria de los procesos .NET (≤ 2 560 MiB), el tiempo de `verificar.sh` (≈ 2 min) y que la cola de muertos quede en 0 tras cada corrida. Lo que **no** se mide en este laboratorio, y no se presenta como medido: rendimiento bajo carga, datos de producción y la prueba de lectura externa de la estación 6.

## Cierre

> **v1 cerrada por el decisor, Cristian Sifuentes, el 30/12/2026**, con las cinco condiciones cumplidas y su evidencia, sobre `36ad856` (develop y main). Decisión: cerrar con lo mínimo indispensable. **D24 queda para después**: Orders y Products siguen conviviendo, con sus rutas avisando la obsolescencia (escalón 1 de la estación 9). La siguiente fase, si la hay, vuelve a entrar por la estación 1.

## Lo que quedaba para cerrar la v1 (resuelto)

1. **D24 firmada o descartada** (estación 9): la v1 puede cerrarse con los servicios viejos conviviendo; retirarlos no es parte del criterio.
2. La decisión del cliente: escalar, ajustar o detener.
