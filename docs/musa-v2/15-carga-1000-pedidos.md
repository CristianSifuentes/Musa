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

## Puerta de salida

Se cruza cuando, sobre un mismo commit y con evidencia: el escenario C1 cumple todos sus umbrales, `verificar.sh` está en verde, cada fallo encontrado tiene su decisión, su regla y su prueba vista fallar, y el README dice lo que quedó demostrado y lo que no.
