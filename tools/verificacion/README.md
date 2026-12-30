# Verificación de no disrupción

La **línea base** de Musa v2 (paso 1.1 del [plan](../../docs/musa-v2/README.md)): **100 comprobaciones** de punta a punta sobre los flujos que hoy funcionan en `integration-flow`. Cada paso de la migración al dominio Musa tiene que dejarlas en verde, hasta que un flujo se retire a propósito y su comprobación se quite en el mismo commit.

```bash
tools/verificacion/levantar.sh   # infraestructura núcleo + Vault/Consul + compila + los 10 servicios con su log
tools/verificacion/flujos.sh     # las 100 comprobaciones; sale con 1 si alguna falla
tools/verificacion/verificar.sh  # TODAS las funciones de aptitud de abajo, más las pruebas unitarias, con un resumen (≈ 1,5 min)
tools/verificacion/detener.sh    # detiene los 10 servicios (no toca Docker)
tools/verificacion/memoria.sh    # función de aptitud «Memoria»: núcleo de Docker ≤ 3 GB y procesos .NET ≤ 2,5 GB; sale con 1 si no
tools/verificacion/ejercicios.sh # función de aptitud «Datos fieles»: los 89 ejercicios de lectura, referencia contra Reportes
tools/verificacion/datos.sh      # «Datos fieles» por tabla: las filas históricas de cada contexto iguales a la referencia
tools/verificacion/fronteras.sh  # «Fronteras de contexto»: ningún usuario de contexto llega a la base de otro (41 comprobaciones)
tools/verificacion/reglas.sh     # cada regla activa de reglas.md tiene al menos una prueba que la cita (R-…, A-…)
tools/verificacion/caos.sh       # «Entrega confiable»: RabbitMQ y un consumer caídos, 0 perdidos y 0 duplicados (aparte: apaga RabbitMQ)
tools/verificacion/carga.sh      # 1000 pedidos a la vez por el gateway: stock exacto, idempotencia, sin vender de más, ciclo de vida y mensajería limpia
tools/verificacion/evidencia.sh resumen  # última corrida de cada herramienta y límite de fallo acumulado del caos (estación 8)
```

### Datos por contexto (`datos.sh`)
- Compara cada tabla migrada con la de `musa_referencia`, **solo hasta el último ID de SQLDeep**: filas y checksum del contenido (distingue mayúsculas y tildes), y que el siguiente `IDENTITY` no quede por debajo de ese ID.
- Las filas nuevas que escriban los servicios no cuentan, y los huecos de `IDENTITY` tampoco: SQL Server no devuelve el ID de un alta que falla o se deshace.
- Agregar una tabla es agregar una línea a `TABLAS` en el script.

### Los 89 ejercicios (`ejercicios.sh`)
- Corre la **respuesta oficial** de cada ejercicio de lectura de SQLDeep (`tools/sqlserver/ejercicios/NNN.sql`) en dos bases y compara la salida completa: columnas, filas, orden y errores. Por defecto, `musa_referencia` (el Musa original) contra `musa_reportes`.
- Cada ejercicio corre en una transacción que se deshace: los que crean vistas, funciones o índices no dejan nada.
- Antes de comparar normaliza solo dos cosas que dependen de la base y no del resultado: el nombre de la base dentro de un mensaje (ejercicio 89) y el sufijo aleatorio de una PK sin nombre (ejercicio 80).
- Las salidas quedan en `tools/local-development/logs/ejercicios/a` y `b`; si uno difiere, el script imprime el `diff` que hay que correr.
- `tools/verificacion/ejercicios.sh musa_referencia musa_referencia` prueba el propio arnés: corre todo dos veces sobre la misma base, así que también detecta un resultado no determinista.

| Grupo | Comprobaciones |
|---|---|
| Salud | `/health` de los 10 servicios |
| Productos | Crear; la vista de lectura lo recibe con precio exacto (19.95) y stock; editar conserva stock y precio |
| Pedidos | Crear; nombre del producto; la tarjeta no vuelve en la respuesta ni queda en los eventos de la corrida (D13); Created → Paid → Dispatched → Completed; 404 si no existe; Orders.Consumer lo recibe; gateway público `order-ms/` |
| Suscripciones | Alta pública y directa, baja; el consumer recibe el alta y la baja |
| Emails | `POST /email` → `true` |
| Gateway privado | Sin API key 401, falsa 401, válida 200 |

Detalles que importan:
- **Infraestructura mínima.** `levantar.sh` solo arranca el núcleo (`rabbitmq`, `consul`, `vault`, `mysql`, `mongodb` y `sqlserver`, con sus 5 bases de Musa). La primera vez crea el `.env` con la contraseña de `sa` (fuera de git). La observabilidad y Graylog son perfiles de compose que se encienden a mano. Lo que ya responde `/health` no se vuelve a arrancar.
- **Telemetría solo si hay a dónde mandarla.** Si el collector (perfil `observabilidad`) está corriendo, `levantar.sh` define `OTEL_EXPORTER_OTLP_ENDPOINT` y un `OTEL_SERVICE_NAME` por servicio; las trazas aparecen en Zipkin (http://localhost:9411) y las métricas en Prometheus. Enciende el perfil **antes** de `levantar.sh`.
- **Nunca recompila con servicios en marcha.** Sobrescribir los binarios de un proceso vivo lo deja colgado. Para recompilar: `detener.sh` y luego `levantar.sh`.
- **Las comprobaciones de los consumers leen sus logs** (`tools/local-development/logs/`, ignorado por git). Si el servicio no lo arrancó `levantar.sh`, esas comprobaciones salen como OMITIDA, no como FALLA.
- **Cada corrida crea datos de prueba** en las bases de desarrollo: un producto, un pedido y dos suscripciones.
- **La verificación también detecta fallas:** con Emails apagado salió 32/35 con código 1.
