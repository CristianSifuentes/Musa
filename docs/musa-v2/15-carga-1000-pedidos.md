# Nueva intención · 1000 pedidos a la vez: ¿todo sigue funcionando?

[← Musa v2](README.md) · [Estación 8](12-estacion8-evaluar.md) · Plan FDE v5, anexos P y Q

La v1 se cerró el 30/12/2026 diciendo, sin disimularlo, que el rendimiento bajo carga **no** estaba demostrado ([estación 8](12-estacion8-evaluar.md#puerta-de-salida), [qué está demostrado hoy](README.md#qué-está-demostrado-hoy)). Esta petición entra de nuevo por la estación 1, como manda el plan: el siguiente alcance vuelve a la intención. Este documento se escribe **antes** de medir y de tocar código, y se completa a medida que el ciclo avanza.

## Estación 1 · Intención

**La petición, en palabras del cliente (30/12/2026):** «¿Puedes crear 1000 pedidos y ver que todo funcione?»

**Hipótesis verificable:** con 1000 pedidos lanzados a la vez por el gateway público, Musa conserva todas sus invariantes (nada se vende de más ni dos veces, ningún mensaje se pierde, cada pedido termina en el estado que le corresponde) y responde en un tiempo aceptable, sin errores de servidor.

| | |
|---|---|
| Quién decide | Cristian Sifuentes, como en la v1 |
| Por qué ahora | Era lo único de la tabla «qué está demostrado» que seguía como estimado. La auditoría mide ≈ 0,3 pedidos al día: no es un requisito del volumen sino del aprendizaje y del portafolio (saber cómo se comporta bajo presión antes de la nube) |
| Qué no es | No es una prueba de capacidad máxima ni de carga sostenida durante horas. No busca un número de pedidos por segundo que vender |
| Restricción | La misma Mac de 8 GB: la carga no puede tumbar el núcleo (contrapeso: `memoria.sh`) |

## Estación 2 · Descubrimiento: el escenario, con sus umbrales fijados antes de medir

Seis partes (plan v5, anexo Q.2): **quién** lo provoca, **qué** ocurre, **en qué condiciones**, **sobre qué parte**, **qué debe pasar** y **cómo se mide**.

> **Escenario C1 · Carga concurrente.** 25 clientes a la vez (quién) crean 1000 pedidos de un mismo producto con stock exacto de 1000, reintentan 100 de ellos con la misma `Idempotency-Key` e intentan 20 más ya sin stock (qué), con el núcleo levantado en la Mac de 8 GB (condiciones), por el gateway público, Sales y Catalog con su mensajería (parte). Después se pagan 300, se despachan y completan 100 y se cancelan 200.

| Debe pasar | Umbral | Cualidad |
|---|---|---|
| Se crean todos | 1000 de 1000 con 201 | Disponibilidad |
| Nada se vende de más | Los 20 sin stock, rechazados; stock en 0 exacto | Integridad (D5) |
| Nada se vende dos veces | Los 100 reintentos devuelven el mismo pedido | Integridad (A-idempotency-key-repetida) |
| El ciclo de vida responde | Pagar, despachar, completar y cancelar: todos con 200 | Disponibilidad |
| Cada cancelación devuelve su unidad por evento | Stock final = cancelaciones (200) | Integridad (D5, D6) |
| Cada pedido queda donde debe | Los 1000 leídos coinciden con su estado esperado | Integridad |
| La mensajería queda limpia | 0 pendientes en los outbox y 0 en las colas de muertos | Entrega confiable (D6) |
| **Ningún error de servidor** | **0 respuestas 5xx** en cualquier llamada, también en las lecturas | Disponibilidad |
| Tiempo de respuesta al crear | **p95 < 2 s** (decisor, 30/12/2026) | Rendimiento |
| Contrapeso | `memoria.sh` y `verificar.sh` siguen en verde después | Lo demás no empeora |

Lo que se decide empeorar: nada todavía. Si un umbral no se cumple, se corrige la causa con un solo cambio y se repite todo; nunca se ajusta el umbral para que pase.

## Estación 4 · Tamaño justo: con qué se mide

| Alternativa | Qué da | Qué cuesta | ¿Se elige? |
|---|---|---|---|
| Comprar o reusar: k6, NBomber, JMeter | Perfiles de carga, rampas, informes | Otra herramienta y otro lenguaje; mide tiempos pero no las invariantes del negocio (stock, estados, outbox) | No, por ahora |
| La colección de Postman con Newman, en bucle | Ya existe | Secuencial: no produce concurrencia real | No |
| **Simplificada: `tools/verificacion/carga.sh`**, Python de la biblioteca estándar con hilos, como el resto de `tools/verificacion` | Concurrencia real y las invariantes del escenario, con archivo de evidencia | Sin rampas ni carga sostenida | **Sí** |

**Se revisa cuando** haga falta carga sostenida o un perfil de rampa (por ejemplo antes de la nube): entonces k6.

## Estación 8 · Evaluar: cómo se ejecuta y qué se guarda

1. Se mide **primero el código tal como está** (`aeaef6a`). Si falla, ese fallo queda con su archivo de evidencia antes de corregir nada.
2. Cada causa encontrada entra por una decisión escrita en [04-decisiones.md](04-decisiones.md) y una regla en [reglas.md](../../tools/verificacion/reglas.md), con pruebas que se ven fallar contra el código viejo antes de corregirlo.
3. Después del cambio se repiten la carga y `verificar.sh`, y se guarda la evidencia en verde.

## Resultados

*Se completa con la evidencia de cada corrida.*

## Puerta de salida

Se cruza cuando, sobre un mismo commit y con evidencia: el escenario C1 cumple todos sus umbrales, `verificar.sh` está en verde, cada fallo encontrado tiene su decisión, su regla y su prueba vista fallar, y el README dice lo que quedó demostrado y lo que no.
