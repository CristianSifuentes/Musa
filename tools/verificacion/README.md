# Verificación de no disrupción

La **línea base** de Scattered v2 (paso 1.1 del [plan](../../docs/musa-v2/README.md)): **35 comprobaciones** de punta a punta sobre los flujos que hoy funcionan en `integration-flow`. Cada paso de la migración al dominio Musa tiene que dejarlas en verde, hasta que un flujo se retire a propósito y su comprobación se quite en el mismo commit.

```bash
tools/verificacion/levantar.sh   # infraestructura núcleo + Vault/Consul + compila + los 10 servicios con su log
tools/verificacion/flujos.sh     # las 35 comprobaciones; sale con 1 si alguna falla
tools/verificacion/detener.sh    # detiene los 10 servicios (no toca Docker)
```

| Grupo | Comprobaciones |
|---|---|
| Salud | `/health` de los 10 servicios |
| Productos | Crear; la vista de lectura lo recibe con precio exacto (19.95) y stock; editar conserva stock y precio |
| Pedidos | Crear; nombre del producto; Created → Paid → Dispatched → Completed; 404 si no existe; Orders.Consumer lo recibe; gateway público `order-ms/` |
| Suscripciones | Alta pública y directa, baja; el consumer recibe el alta y la baja |
| Emails | `POST /email` → `true` |
| Gateway privado | Sin API key 401, falsa 401, válida 200 |

Detalles que importan:
- **Infraestructura mínima.** `levantar.sh` solo arranca `rabbitmq`, `consul`, `vault`, `mysql` y `mongodb`, sin Graylog ni Elasticsearch, que agotan los 4 GB de Docker. Lo que ya responde `/health` no se vuelve a arrancar.
- **Nunca recompila con servicios en marcha.** Sobrescribir los binarios de un proceso vivo lo deja colgado. Para recompilar: `detener.sh` y luego `levantar.sh`.
- **Las comprobaciones de los consumers leen sus logs** (`tools/local-development/logs/`, ignorado por git). Si el servicio no lo arrancó `levantar.sh`, esas comprobaciones salen como OMITIDA, no como FALLA.
- **Cada corrida crea datos de prueba** en las bases de desarrollo: un producto, un pedido y dos suscripciones.
- **La verificación también detecta fallas:** con Emails apagado salió 32/35 con código 1.
