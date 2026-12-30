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
| **Peticiones a Vault por corrida** | **≤ 100** (añadido el 30/12/2026 con D26, antes de medirlo con `carga.sh`) | Disponibilidad (una dependencia que no debe estar en cada petición) |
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

### 1 · El código tal como estaba (`aeaef6a`): el escenario C1 no se cumple

| Corrida (evidencia) | Creados | 5xx | p95 al crear | Peticiones a Vault | Resultado |
|---|---|---|---|---|---|
| [`20261230-094635`](../../tools/verificacion/evidencia/20261230-094635-carga.json) | 1000 | 0 | 1 328 ms | sin medir | OK |
| [`20261230-094854`](../../tools/verificacion/evidencia/20261230-094854-carga.json) | 1000 | 14 | 1 457 ms | 14 040 | **FALLA** |
| [`20261230-095328`](../../tools/verificacion/evidencia/20261230-095328-carga.json) | **998** | 22 | 668 ms | 14 417 | **FALLA** |
| [`20261230-095504`](../../tools/verificacion/evidencia/20261230-095504-carga.json) | 1000 | 11 | 1 047 ms | 13 999 | **FALLA** |

Tres de cuatro corridas rompen el umbral de **0 errores de servidor**; en una, **2 clientes recibieron 502 al comprar** y su pedido no se creó. El fallo es intermitente: una corrida en verde no lo descartaba. Las invariantes de integridad se mantuvieron en todas: comprobado en las bases tras la corrida `095328`, Sales tiene 1000 pedidos del producto y Catalog 1000 reservas (801 confirmadas y 199 liberadas, una por cancelación), con el stock en 199 = 1000 − 801. Nada se vendió de más.

Antes de esta tabla hubo una corrida exploratoria, sin el escenario escrito, que también dio 500 en una lectura y no dejó evidencia; por eso no cuenta y se rehízo el ciclo en orden.

### 2 · Diagnóstico, con evidencia y no con suposiciones

- **La traza completa** del primer 500 (guardada en la evidencia de `095504`): `VaultSharp … ReadSecretAsync` ← `VaultSecretManager.Get` ← `SqlServer.GetConnectionString` ← el `AddSqlServer` de Catalog. La llamada que se corta es la lectura del secreto en Vault al crear el `DbContext`.
- **El volumen**: unas 14 000 peticiones a Vault por corrida (contador `vault_core_handle_request_count`). Cada `DbContext` —uno por petición y por mensaje— pide la dirección a Consul y la contraseña a Vault, con un `VaultClient` nuevo cada vez.
- **Lo que no lo provoca**: 3000 lecturas concurrentes a Catalog, sin escrituras ni mensajería, dieron 0 errores. Hace falta la carga mezclada para que Vault corte respuestas.
- **El 502 de las 2 compras** es coherente con la misma causa en Sales (también usa `AddSqlServer`), pero su traza no quedó registrada: es una inferencia, no un hecho comprobado.

### 3 · Defectos de la propia herramienta, encontrados en el camino

| Defecto | Cómo se vio | Corrección |
|---|---|---|
| La evidencia cortaba la traza a 160 caracteres | No se veía qué llamada fallaba | Guarda la traza completa del primer 5xx (`f1fdf4b`) |
| Contaba como sobreventa que un pedido «extra» comprara una unidad que había quedado libre porque un pedido inicial falló | Corrida `095328`, desmentido por las bases | Sobreventa = vender más de N en total (`7e64c67`) |

### 4 · La regla, vista fallar contra el código viejo

`R-cadena-de-conexion-en-cache` prueba el comportamiento a través de `AddSqlServer`, como lo usa cada servicio. Contra `aeaef6a`: **mil contextos hicieron mil lecturas a Vault** (`Expected: 1, Actual: 1000`) y la contraseña no se guardaba ni dentro de la vigencia. La prueba «un fallo no se guarda» pasa también con el código viejo, como debe: no guardaba nada. La decisión que la origina es la [D25](04-decisiones.md), pendiente de firma.

### 5 · Con D25 (`86ce7d1`)

| Corrida (evidencia) | Creados | 5xx | p95 al crear | Peticiones a Vault | Resultado |
|---|---|---|---|---|---|
| [`20261230-100300`](../../tools/verificacion/evidencia/20261230-100300-carga.json) | 1000 | 0 | **2 023 ms** | 2 820 | **FALLA** (p95) |
| [`20261230-100415`](../../tools/verificacion/evidencia/20261230-100415-carga.json) | 1000 | 0 | 1 017 ms | 2 824 | OK |
| [`20261230-100522`](../../tools/verificacion/evidencia/20261230-100522-carga.json) | 1000 | 0 | 972 ms | 2 821 | OK |

- **Errores de servidor: de 11 a 22 por corrida a 0 en las tres.** Las invariantes se cumplen en todas: stock exacto, 20 de 20 extras rechazados, 100 de 100 reintentos idempotentes, 1000 de 1000 estados correctos, 0 en outbox y en colas de muertos.
- **Peticiones a Vault: de unas 14 000 a unas 2 820 por corrida.** No bajan a casi cero porque hay **una segunda fuente del mismo patrón**: `MongoDbConnectionProvider` está registrado como *Scoped* y lee el secreto de MongoDB en cada scope (Sales guarda ahí sus eventos). Todas las lecturas que quedan son `read_secret`. No se corrigió aquí: entra como propuesta (D26, abajo).
- **El p95 no se sostiene**: una de tres corridas lo rompe (2 023 ms frente a 2 000), y antes de D25 osciló entre 668 y 1 457 ms. La variación entre corridas en la misma Mac es grande y su causa no está diagnosticada. El umbral **no** se mueve: lo decide el decisor.
- **Contrapeso**: [`verificar.sh`](../../tools/verificacion/evidencia/20261230-100811-verificar.json) todo en verde, con 149/149 pruebas, 30/30 reglas y el núcleo en 1 855 de 3 072 MiB.

### 6 · D26: la segunda fuente, diagnosticada antes de tocarla

Las ≈ 2 820 peticiones que quedaban con D25 coinciden **exactamente** con las llamadas a Sales de una corrida: 1000 pedidos, 100 reintentos, 20 extras, 300 pagos, 100 despachos, 100 completados, 200 cancelaciones y 1000 lecturas suman 2 820 (las corridas dieron 2 820, 2 824 y 2 821; el resto son chequeos de salud). En el código: `MongoEventStoreManager` es *Transient* y crea su `MongoClient` desde `MongoDbConnectionProvider`, que es *Scoped* y lee el secreto de MongoDB en Vault. Una petición a Sales, una lectura de Vault. Decisión: [D26](04-decisiones.md). Umbral nuevo del escenario, fijado antes de medir: ≤ 100 peticiones a Vault por corrida.

Medido después de fijarlo, con D25 y sin D26 ([`20261230-101339`](../../tools/verificacion/evidencia/20261230-101339-carga.json)): **2 820 peticiones a Vault, FALLA**; todo lo demás en verde (0 errores 5xx, p95 764 ms). Las pruebas de MongoDB de `R-cadena-de-conexion-en-cache`, contra ese mismo código: **mil scopes, mil lecturas a Vault** (`Expected: 1, Actual: 1000`), y la contraseña no se guardaba dentro de la vigencia.

### 7 · Con D26 (`edb2126`)

| Corrida (evidencia) | Creados | 5xx | p95 al crear | Peticiones a Vault | Resultado |
|---|---|---|---|---|---|
| [`20261230-101959`](../../tools/verificacion/evidencia/20261230-101959-carga.json), la primera tras reiniciar | **989** | 11 (503) | 1 968 ms | 0 | **FALLA** |
| [`20261230-102054`](../../tools/verificacion/evidencia/20261230-102054-carga.json) | 1000 | 0 | 656 ms | 0 | OK |
| [`20261230-102232`](../../tools/verificacion/evidencia/20261230-102232-carga.json) | 1000 | 0 | 831 ms | 6 | OK |

- **D26 cumple su umbral: de 2 820 peticiones a Vault por corrida a 0, 0 y 6.**
- **Un fallo nuevo, distinto de Vault**: en la primera corrida tras reiniciar, 11 compras recibieron **503 «Catalog no respondió a la reserva»**. Sales espera 2 s por intento y lo intenta 3 veces; Catalog sí llegó a reservar, tarde, y Sales **no** libera la reserva cuando se rinde: el diseño confía en que venza a los 15 minutos (`R-reserva-vence`).
- **Integridad, comprobada con el tiempo**: al terminar, Catalog tenía 11 reservas `Pending` de pedidos que Sales nunca creó, y el stock en 197. A las 10:52 UTC, pasado el plazo, las 11 estaban `Expired` y el stock en **208**, el valor exacto. Ninguna unidad se perdió; quedaron retenidas 15 minutos y no se pudieron vender en ese tiempo.
- **D26 no lo causa**: Catalog no usa MongoDB, así que su camino de reserva no cambió. La hipótesis es el **arranque en frío**: la primera corrida tras reiniciar es la lenta también con D25 (p95 2 023 ms). Es una hipótesis: ninguna medición la ha comprobado todavía.
- **Contrapeso en rojo, sin diagnóstico cerrado**: [`verificar.sh` sobre `edb2126`](../../tools/verificacion/evidencia/20261230-113857-verificar.json) dio **90/100 flujos** (el resto en verde: 152/152 pruebas, 30/30 reglas) y tardó **66 minutos** en lugar de unos 3. Repetido solo, `flujos.sh` dio **100/100 en 17 min 40 s**. En ese momento la Mac tenía **7,5 de 9 GB de swap en uso** y una carga media de 10,5 en 15 minutos. Hipótesis: la presión de memoria de la máquina, no D26, explica la lentitud y los 10 flujos; no está comprobada. Por eso D26 **no** se da por buena todavía.

### 8 · D26: prueba A/B del contrapeso

Mismos flujos y misma máquina, cambiando solo `src/` (prueba hecha el 30/12/2026, de 18:11 a 18:21 UTC):

| Vuelta | Código | Tiempo | Swap en uso | Flujos |
|---|---|---|---|---|
| A | D26 (`386ac0c`) | 51 s | 7,3 GB | **100/100** |
| B | D25 (`86ce7d1`) | 105 s | **9,27 GB, lleno** | 86/100: el gateway no llegó a escuchar en su puerto |
| C | D26 otra vez | 65 s | 7,5 GB | **100/100** |

D26 pasa los 100 flujos en tiempo normal, dos de dos. El rojo anterior (90/100 en 66 minutos) no se reprodujo. La vuelta B no sirve para comparar: con el swap lleno el gateway no arrancó, que es un fallo del entorno y no del código, y apoya la hipótesis de la presión de memoria sin demostrarla.

**Contrapeso cumplido:** [`verificar.sh` sobre `85acb86`](../../tools/verificacion/evidencia/20261230-182451-verificar.json) (código de D26, árbol limpio) todo en verde: 100/100 flujos, 152/152 pruebas, 30/30 reglas, en 2 min 22 s, con 7,7 GB de swap en uso. **D26 cumple sus condiciones** (Vault de 2 820 a 0–6 peticiones por corrida, regla vista fallar, contrapeso en verde) y queda **pendiente de la firma del decisor**.

### 9 · D27: liberar la reserva al rendirse

Decisión [D27](04-decisiones.md) y regla `R-reserva-liberada-al-rendirse`, con tres pruebas sobre un Catalog simulado (determinista: no depende de que la máquina esté lenta). **Vistas fallar contra `132474a`**: con Catalog sin responder a tiempo y con Catalog respondiendo 5xx, la última llamada de Sales es otro `POST` de reserva y nunca un `DELETE` (`Expected: DELETE /api/catalog/reservations/4242, Actual: POST …`). La tercera, «con 409 no se libera nada», pasa también con el código viejo, como debe.

Con D27 (`4c5e805`), tras reiniciar los servicios:

| Corrida (evidencia) | Creados | 5xx | p95 al crear | Vault | Resultado |
|---|---|---|---|---|---|
| [`20261230-182931`](../../tools/verificacion/evidencia/20261230-182931-carga.json), la primera tras reiniciar | 1000 | 0 | 1 153 ms | 0 | OK |
| [`20261230-183032`](../../tools/verificacion/evidencia/20261230-183032-carga.json) | 1000 | 0 | 582 ms | 0 | OK |
| [`20261230-183145`](../../tools/verificacion/evidencia/20261230-183145-carga.json) | 1000 | 0 | 705 ms | 0 | OK |

Contrapeso: [`verificar.sh` sobre `4c5e805`](../../tools/verificacion/evidencia/20261230-183412-verificar.json) todo en verde, con 155/155 pruebas y 31/31 reglas.

**Lo que esto no demuestra:** en estas corridas Catalog no llegó a tardar más de lo que Sales espera, así que la liberación de D27 no se ejercitó bajo carga. D27 está demostrada por sus pruebas deterministas, no por la carga. Tampoco queda demostrado que el arranque en frío esté resuelto: esta vez la primera corrida fue rápida.

### Propuestas que quedan para el decisor

| # | Propuesta | Por qué |
|---|---|---|
| D25 | **Firmada y cerrada por Cristian Sifuentes el 30/12/2026**, sobre `86ce7d1` con evidencia (secciones 4 y 5) | Hecho |
| D26 | **Firmada y cerrada el 30/12/2026** | Hecho |
| D27 | **Firmada y cerrada el 30/12/2026** | Hecho |
| Arranque en frío | Diagnosticar por qué la primera corrida tras reiniciar es lenta (medir Catalog por separado, calentar antes de abrir el tráfico) | Explica, como hipótesis, el 503 de D26 y el p95 de D25 |
| p95 y 5xx en frío | Decidir si el escenario C1 se mide con el sistema recién arrancado o tras un calentamiento declarado | Las dos corridas en rojo con D25 y D26 son las primeras tras reiniciar |

## Puerta de salida

> **Cruzada el 30/12/2026 sobre `4c5e805`**, con D25, D26 y D27 firmadas y cerradas por Cristian Sifuentes: el escenario C1 cumple todos sus umbrales en 3 de 3 corridas (también la primera tras reiniciar), `verificar.sh` está en verde (155/155 pruebas, 31/31 reglas) y cada fallo encontrado tiene su decisión, su regla y su prueba vista fallar. Queda abierto, y escrito para no confundirlo: la causa del arranque lento no está diagnosticada y la liberación de D27 no se ejercitó bajo carga.

Antes de cruzarla, no cruzada: Cumple: 0 errores de servidor e integridad en todas las corridas con D25, `verificar.sh` en verde, el fallo encontrado tiene su decisión, su regla y su prueba vista fallar. Falta: el p95 en todas las corridas y D26 (contrapeso en rojo, sección 7). **D25, cerrada el 30/12/2026.**

Se cruza cuando, sobre un mismo commit y con evidencia: el escenario C1 cumple todos sus umbrales, `verificar.sh` está en verde, cada fallo encontrado tiene su decisión, su regla y su prueba vista fallar, y el README dice lo que quedó demostrado y lo que no.
