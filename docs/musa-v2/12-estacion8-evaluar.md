# Estación 8 · Evaluar y blindar: la suite, sus invariantes y su evidencia

[← Scattered v2](README.md) · [Estación 6](06-arquitectura.md) · Plan FDE v4, anexo P

Antes de retirar nada viejo (estación 9) se evalúa el camino, no solo la respuesta, y se deja **evidencia con fecha y commit** de cada corrida. Un resultado sin archivo no se presenta como resultado.

## La suite: funciones de aptitud

| Función | Qué protege | Umbral | Cuándo corre |
|---|---|---|---|
| No disrupción (`flujos.sh`) | Lo que funcionaba en `integration-flow` y lo construido en los pasos 2 a 6 | 90/90 | Cada commit de paso (`verificar.sh`) |
| Pruebas unitarias | Reglas de negocio y contratos, sin base ni broker | Todas en verde (hoy 141) | Cada commit y en el CI |
| Memoria (`memoria.sh`) | Que quepa en la Mac de 8 GB | Núcleo ≤ 3 072 MiB, .NET ≤ 2 560 MiB | Cada commit de paso |
| Datos fieles (`datos.sh`, `ejercicios.sh`) | Que la distribución no altere los datos de Musa | 16/16 tablas, 89/89 ejercicios | Cada commit de paso |
| Fronteras (`fronteras.sh`) | Que cada contexto solo llegue a su base | 41/41 | Cada commit de paso |
| Reglas (`reglas.sh`) | Que cada regla activa tenga prueba | Todas (hoy 29/29) | Cada commit de paso |
| Entrega confiable (`caos.sh`) | Ni pérdida ni duplicado con RabbitMQ o un consumer caídos | 0 perdidos, 0 duplicados, 0 en outbox y en colas de muertos | Cada cambio de mensajería |
| La prueba de la prueba (`caos.sh --autoprueba`) | Que `caos.sh` detecte de verdad una pérdida | La pérdida provocada se detecta | Cada cambio de `caos.sh` |

## Invariantes: una sola rota bloquea

Son las [reglas activas](../../tools/verificacion/reglas.md) más tres propiedades de plataforma: ningún mensaje perdido ni duplicado, ningún contexto en la base de otro y los datos de Musa intactos. No se negocian por fecha: si una se rompe, se corrige la causa con un solo cambio y se repite la suite completa. Nunca se ajusta una prueba para que pase.

## Evidencia

`verificar.sh`, `caos.sh` y la autoprueba escriben al terminar `tools/verificacion/evidencia/<AAAAMMDD-HHMMSS>-<herramienta>.json`: fecha UTC, commit, rama, si el árbol estaba limpio, SDK y el detalle de cada función o los conteos del caos. Se versionan: son el historial. `tools/verificacion/evidencia.sh resumen` muestra la última corrida de cada herramienta y el **límite de fallo acumulado** del caos.

**Cero fallos no es cero riesgo.** Si ningún mensaje falló entre *n* verificados, una tasa de fallo de hasta 1 − 0,05<sup>1/n</sup> sigue siendo compatible con lo observado (95 % de confianza): 8 % con 36 mensajes, 1 % con 300. Supone mensajes independientes; dentro de una corrida comparten la misma caída, así que el límite es optimista y por eso cuentan solo corridas sobre un árbol limpio.

## Puerta de salida

Se cruza cuando, **sobre un mismo commit y con evidencia limpia**:
1. `verificar.sh` está todo en verde;
2. la autoprueba de `caos.sh` detecta la pérdida provocada;
3. el caos acumula al menos **300 mensajes** sin pérdida ni duplicado (límite de fallo ≤ 1 %), en varias corridas.

Lo que esta estación **no** demuestra, y queda escrito para no confundirlo: rendimiento bajo carga (no hay prueba de carga; la auditoría mide ≈ 0,3 pedidos al día), comportamiento con datos de producción y la prueba de lectura externa de la estación 6.
