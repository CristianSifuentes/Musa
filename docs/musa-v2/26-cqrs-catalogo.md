# Nueva intención · CQRS en el catálogo

[← Musa v2](README.md) · [Decisiones](04-decisiones.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** estaciones 1 a 6 **firmadas por Cristian Sifuentes el 01/01/2027**. Fases 1 a 6 construidas y medidas el mismo día. **[Resultado](#resultado) y ajuste de D57 aceptados por él el 01/01/2027.**

## Estación 1 · Intención

**La petición, en palabras del cliente:** separar `Catalog.Api.Read` y `Catalog.Api.Write`, «que CQRS esté definido y veamos los beneficios reales de usarlo». Eligió ir directo a la separación en procesos («3 de una vez»).

**Hipótesis verificable:** con la lectura separada, la tienda se puede mirar aunque la escritura esté apagada, y las lecturas son más rápidas mientras hay ventas, sin vender nunca una pieza agotada.

| | |
|---|---|
| Para qué | Aprender CQRS con datos reales y poder explicar cuándo conviene |
| Quién decide | Cristian Sifuentes |
| Qué **no** resuelve | Un problema de hoy. 3000 lecturas concurrentes dieron 0 errores ([15](15-carga-1000-pedidos.md)) y los pasos de la tienda responden en unos 20 a 30 ms ([18](18-tienda.md)) |

**Un resultado negativo también vale:** si no mejora, queda escrito con sus números.

**Qué no es:** no cambia rutas públicas ni pantallas, no retira los `Products` antiguos ni MySQL (es otra intención, aún en borrador) y no toca Sales.

## Estación 2 · Cómo funciona hoy

`Musa.Services.Catalog` (60330) lee y escribe en `musa_catalog`. Revisado en el código el 01/01/2027:

| Quién lo llama | Para qué | Necesita el dato exacto |
|---|---|---|
| Tienda, `TiendaEndpoints.cs:108` | Mostrar las piezas | No: basta uno reciente |
| Tienda, `Compras.cs:119` | Comprar | **Sí** |
| Sales, `Pedidos.cs:46` y `:81` | Reservar y liberar stock | **Sí** |
| Musa Web | Ver y editar productos y categorías | **Sí**: recarga la lista justo después de guardar |

### Lo que hay que resolver

1. **Los mensajes pueden aplicarse en desorden.** El consumer procesa cada mensaje en su propia tarea y no limita cuántos a la vez, y los eventos no llevan número de orden. Con dos ventas seguidas, el stock de la vista podría quedarse con el valor **anterior** para siempre. Es lo que dice el código; no se ha provocado.
2. **Quien edita espera ver su cambio.** El outbox publica como mucho una vez por segundo: si Musa Web leyera de la vista, podría recargar y ver el valor viejo.
3. **La vista empieza vacía**, y hay 940 productos.

## Estación 4 · Decisiones

| # | Decisión | Alternativa descartada | Precio | Se revisa cuando |
|---|---|---|---|---|
| **D55** | **Dos procesos.** `Catalog.Api.Write` es el servicio de hoy, renombrado, en 60330. `Catalog.Api.Read` es nuevo, en 60332, y recibe los eventos en su mismo proceso | Un tercer proceso para recibirlos, como en Distribt: más memoria sin más beneficio | Un proceso .NET más | La lectura necesite varias copias a la vez |
| **D56** | **La vista vive en MongoDB**, en una base propia (`musa_catalog_read`): un documento por producto, con el nombre de su categoría ya incluido. Se puede borrar y reconstruir | Otra base en SQL Server: más simple, pero compite por los recursos que se quieren separar | Los datos del catálogo existen dos veces | La vista no aporte una forma distinta a la tabla |
| **D57** | **Un evento con la ficha completa y su versión** (`ProductSnapshot.v1`). La versión es una columna `rowversion` de `Products`, que SQL Server aumenta en cada cambio. Read solo aplica una versión mayor que la que tiene | Aplicar los eventos actuales: en desorden dejan un dato equivocado. Procesar de uno en uno: más lento, y una reentrega lo rompe igual | Un mensaje más por cambio. Los eventos de hoy no cambian | – |
| **D58** | **Mirar lee de Read; comprar, reservar y editar van a Write.** La tienda muestra desde Read. Musa Web sigue en Write | Que Musa Web también lea de Read: vería datos viejos tras guardar | Write conserva sus consultas para el panel | El panel acepte una espera corta |
| **D59** | **Si Read no responde, la tienda lee de Write** | Sin respaldo: separar añadiría un punto de falla | Una rama más que probar | – |

**Cambia algo firmado:** [06-arquitectura](06-arquitectura.md) dice que en los maestros «un patrón más rico no aporta nada». Para Catalog pasaría a «CQRS, con objetivo de aprendizaje». Customers y Organization siguen igual.

## Estación 5 · Cómo queda

```
Musa Web ─────────────┐
Comprar · Sales ──────┴→ Catalog.Api.Write (60330) → SQL Server
                              │ relevo de fichas (por versión)
                              ↓
                          RabbitMQ: musa.catalog → catalog-read
                              ↓ ¿versión mayor? se aplica
Mirar la tienda ───────→ Catalog.Api.Read (60332) → MongoDB
```

- **Regla principal:** un dato atrasado puede *mostrarse*, nunca *venderse*. Vender lo decide el `UPDATE` condicional de Write, como hoy.
- **Categorías:** al cambiar el nombre de una, sus productos reciben una versión nueva y se anuncian.
- **Llenado inicial y reconstrucción:** `tools/operacion/vista-catalogo.sh` pide a Write que anuncie todas las fichas otra vez. Hasta que están todas, Read responde 503 y la tienda lee de Write.

## Estación 6 · Escenarios, con umbral antes de medir

Se mide **primero el Catalog de hoy**, con la misma carga, y después el nuevo.

| # | Escenario | Umbral |
|---|---|---|
| Q1 | Write apagado, se mira la tienda | 100 % de respuestas correctas |
| Q2 | Read apagado, se mira la tienda | 100 % de respuestas correctas, desde Write |
| Q3 | 3000 lecturas **mientras** entran 1000 pedidos | p95 de las lecturas al menos 30 % menor que hoy; 0 errores 5xx |
| Q4 | Tiempo entre guardar en Write y verlo en Read, sin carga | p95 ≤ 2 s |
| Q5 | Tras la carga, y tras apagar RabbitMQ en medio | Los productos de Read, **iguales** a los de Write, uno por uno |
| Q6 | La vista dice que hay stock y ya no queda | La compra se rechaza; nunca stock negativo |
| Q7 | Memoria de los procesos .NET | ≤ 2560 MiB (última anotada: 2063) |
| Q8 | `verificar.sh` y las pruebas de las dos apps | En verde |

**Cómo se decide:**

| Resultado | Qué se hace |
|---|---|
| Falla Q5, Q6, Q7 o Q8 | No se acepta: se corrige o se vuelve atrás |
| Todo pasa | Se queda |
| Solo falla Q3 | Da disponibilidad, no velocidad. Cristian decide si compensa |

**Reglas nuevas, cada una con su prueba vista fallar:** R-vista-por-version (un mensaje viejo no pisa uno nuevo), R-vender-decide-write, R-lectura-con-respaldo.

## Fases de construcción

1. Medir el Catalog de hoy (Q3).
2. Renombrar a `Catalog.Api.Write`, sin cambiar lo que hace. Q8 en verde.
3. Versión y `ProductSnapshot.v1`.
4. `Catalog.Api.Read` con su vista y su reconstrucción. Nadie lo usa todavía.
5. La tienda mira desde Read, con respaldo.
6. Medir Q1 a Q8 y escribir el resultado.

**Vuelta atrás:** hasta la fase 4 no cambia nada para nadie. En la 5, es volver a apuntar la tienda a Write; SQL Server sigue teniendo todos los datos.

## Riesgos

| Riesgo | Respuesta |
|---|---|
| Habrá **dos** lecturas y escrituras de productos: la nueva y la antigua de Distribt | Se aceptan hasta que se retire la antigua |
| Cada reserva publica una ficha completa: más mensajes con carga | Lo mide Q3 y Q4 |
| El contenedor de MongoDB no tiene un volumen con nombre y puede empezar vacío | La vista se reconstruye con un comando |
| La demostración en la nube tendrá un proceso más | Se ensaya antes de publicarla |

**Firma:** Cristian Sifuentes, 01/01/2027: D55 a D59 y los umbrales Q1 a Q8. Después de medir, el mismo día: el resultado, con sus costos, y el ajuste de D57 (las fichas no pasan por el outbox).

## Resultado

Medido el 01/01/2027 en esta Mac. Evidencia en `tools/verificacion/evidencia/20270101-*`.

| # | Umbral | Resultado | |
|---|---|---|---|
| Q1 | Write apagado: 100 % | 200 de 200 visitas correctas | Pasa |
| Q2 | Read apagado: 100 % | 200 de 200; la primera espera 2,2 s | Pasa |
| Q3 | p95 al menos 30 % menor | Antes: 971 y 389 ms. Después: 96 y 145 ms. **Comparando la peor nueva con la mejor anterior, 63 % menos** | Pasa |
| Q4 | p95 ≤ 2 s | 996 ms | Pasa |
| Q5 | Read igual a Write | Tras la carga y tras `caos.sh`: iguales, uno por uno (1037 de 1037) | Pasa |
| Q6 | La compra se rechaza | La vista decía 5; comprar respondió 409 `sold_out` | Pasa |
| Q7 | ≤ 2560 MiB | 2325 MiB, con 14 procesos (antes, 1994 a 1997 con 13) | Pasa |
| Q8 | En verde | `verificar.sh`: 101 flujos, 337 pruebas, 47 reglas. `caos.sh`: 0 perdidos, 0 duplicados | Pasa |

**Por qué mejora.** Con pedidos entrando, leer todos los productos de Write tardaba 281 ms, y leer las categorías, 10 ms. La explicación más probable es que la lectura espera a la fila que una venta tiene bloqueada en SQL Server. Read no la comparte.

**Lo que no demuestra:** que haga falta CQRS para conseguirlo. SQL Server puede leer sin esperar con una opción de la base (`READ_COMMITTED_SNAPSHOT`, hoy apagada), sin otro servicio ni otra base. **No se ha medido.** Tampoco se ha probado pedir solo las 24 piezas de la tienda en vez de todos los productos activos.

**Lo que empeoró:** crear pedidos *mientras* se lee mucho. Su p95 fue de 1231 a 2102 ms, contra 315 a 1729 antes. Casi sin lecturas, los dos diseños se solapan (439 a 1080 contra 300 a 896). Lo más probable es que, al responder antes, las lecturas compitan más por el procesador de la misma Mac. Ventas y lecturas comparten máquina: en la nube habría que medirlo otra vez.

### Lo que salió mal por el camino

| Qué | Cómo se vio | Qué se hizo |
|---|---|---|
| **El medidor medía otra cosa.** Abría una conexión segura por petición (unos 20 ms) y Q3 **falló**: 1168 ms contra 1042 | `/health`, que no consulta nada, también tardaba 22 ms | Conexiones reutilizadas y se volvieron a medir los dos diseños. El umbral no cambió. Las corridas `062146` y `064645` no sirven para comparar |
| **La ficha en el outbox lo duplicaba.** Con carga, Read iba hasta 60 s atrasado, y también los avisos de Sales | Q5 falló | Un relevo que anuncia lo que cambió desde la última versión. Mil ventas de una pieza son unas pocas fichas |
| **Volver atrás no era seguro:** el código anterior se atascaba, probablemente por no conocer el aviso nuevo en el outbox | Al arrancarlo para medir, sus avisos no salían | Lo mismo: las fichas ya no pasan por el outbox. Después se volvió atrás y adelante varias veces sin problema |
| **La columna nueva rompía la carga de datos** en cada arranque posterior | El relevo no encontraba su tabla | `02_datos.sql` corregido, `levantar.sh` se detiene si la carga falla, y una instalación desde cero probada dos veces seguidas en una base temporal |

**Hallazgo anterior a este cambio, sin corregir:** al marcar un aviso como enviado, Sales revisa todos sus eventos (77 816, unos 81 ms) porque falta un índice. Tras la carga tardó varios minutos en ponerse al día, y mientras tanto `verificar.sh` y `caos.sh` fallaron. Con la cola en cero, pasaron.
