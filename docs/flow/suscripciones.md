# Flujo de suscripciones

Cómo se da de alta y de baja un email: por la API pública (que ya funcionaba) y por la Subscriptions API directa (que no funcionaba en ninguna rama de capítulo). Describe `features/integration-flow` (capítulo 17, .NET 8) después de tres arreglos sobre bugs que vienen del original. Las respuestas de ejemplo salen de una ejecución local del 27/12/2026.

[← Índice del flujo](README.md) · [README principal](../../README.md)

## Contenido

[Los dos caminos](#los-dos-caminos) · [Mensajes y enlaces en RabbitMQ](#mensajes-y-enlaces-en-rabbitmq) · [Bugs corregidos](#bugs-corregidos) · [Por qué el arreglo no estaba en esta rama](#por-qué-el-arreglo-no-estaba-en-esta-rama) · [Ejecución real](#ejecución-real) · [Cómo reproducirlo](#cómo-reproducirlo) · [Observaciones del código](#observaciones-del-código)

## Los dos caminos

```mermaid
sequenceDiagram
    autonumber
    actor C as Cliente
    participant G as API Public :7283
    participant S as Subscriptions API :60420
    participant V as Vault
    participant X as RabbitMQ
    participant SC as Subscriptions.Consumer :7073
    Note over C,G: Camino 1 · API pública
    C->>G: POST /subscribe
    G-)X: SubscriptionDto (api.public.exchange, "subscription")
    X-)SC: subscription.exchange → subscription-queue
    Note over C,S: Camino 2 · Subscriptions API directa
    C->>S: POST /subscription
    S->>V: credenciales de RabbitMQ (VAULT-TOKEN)
    S-)X: SubscriptionDto (subscription.exchange, "subscription")
    C->>S: DELETE /subscription
    S-)X: UnSubscriptionDto (subscription.exchange, "subscription")
    X-)SC: subscription-queue
    Note over SC: el consumer despacha por tipo:<br/>SubscriptionHandler o UnSubscriptionHandler
```

1. **API pública.** `POST /subscribe` en `Scattered.API.Public` publica el `SubscriptionDto` en `api.public.exchange` con la clave `subscription`, que lo reenvía a `subscription.exchange` y de ahí a `subscription-queue`.
   `src/Api/Public/Scattered.API.Public/Program.cs`
2. **Subscriptions API directa.** `POST /subscription` y `DELETE /subscription` en `Scattered.Services.Subscriptions` publican directamente en `subscription.exchange`. Para conectarse a RabbitMQ pide la clave a Vault, y para eso necesita `VAULT-TOKEN`.
   `src/Services/Subscriptions/Scattered.Services.Subscriptions/Controllers/SubscriptionController.cs`
3. **El consumer.** `Subscriptions.Consumer` lee `subscription-queue` y elige el handler por el **tipo** del mensaje (`BasicProperties.Type`): `SubscriptionHandler` para `SubscriptionDto` y `UnSubscriptionHandler` para `UnSubscriptionDto`. Por eso la baja viaja por la misma cola y con la misma clave que el alta.
   `src/Services/Subscriptions/Scattered.Services.Subscriptions.Consumer/Handler/`

## Mensajes y enlaces en RabbitMQ

Definidos en `tools/rabbitmq/definitions.json`:

| Origen | Destino | Clave | Para qué |
|---|---|---|---|
| `api.public.exchange` | `subscription.exchange` | `subscription` | Lo que publica la API pública |
| `subscription.exchange` | `subscription-queue` | `subscription` | Lo que lee el consumer |
| `dead-letter.exchange` | `subscription-queue.dead-letter` | `subscription` | Lo que el consumer no pudo procesar |

`subscription.exchange` es de tipo `topic`: un mensaje sin la clave `subscription` no coincide con ningún enlace y **RabbitMQ lo descarta en silencio**.

## Bugs corregidos

Tres fallos del original (el código de `17-Aspire-version2023` es igual), corregidos en esta rama:

| # | Archivo | Problema | Arreglo |
|---|---|---|---|
| 1 | `Scattered.Services.Subscriptions/Properties/launchSettings.json` | Al perfil le faltaba `VAULT-TOKEN`, que los otros servicios sí tienen. Sin él, el servicio no puede pedirle a Vault la clave de RabbitMQ: **toda** petición daba `500`, incluido `/health` | Se agrega `"VAULT-TOKEN": "vault-scattered-token"` |
| 2 | `SubscriptionController.Subscribe` | `Publish(subscription)` sin routing key: RabbitMQ contaba el mensaje en `subscription.exchange` pero no lo entregaba a ninguna cola. La API respondía `202` y **nada llegaba al consumer** | `Publish(subscription, routingKey: "subscription")`, la misma clave que usa la API pública |
| 3 | `SubscriptionController.Unsubscribe` | Solo devolvía `true`, sin publicar nada: `UnSubscriptionHandler` existía pero nadie le mandaba mensajes | Publica un `UnSubscriptionDto` con la clave `subscription` |

El arreglo 1 es el mismo que `main` ya tenía (commit `1391701`). Los arreglos 2 y 3 son nuevos: tampoco están en `main`.

## Por qué el arreglo no estaba en esta rama

El bug nace en el original, en **`972c150`** (31/01/2022, «add vault service», capítulo 5). Ese commit hace que todo servicio que publica pida la clave a Vault y lance `please specify the VAULT-TOKEN env_var` si no hay token. Agrega el token a los perfiles de `API.Public` y `Subscriptions.Consumer`, pero no al de la Subscriptions API. Ningún commit posterior del original lo corrige.

En Scattered, la historia de esta rama pasa por el arreglo y después lo pierde:

```text
07eb345  11/11  Initial commit: Scattered, renamed from Distribt
1391701  11/11  Fix startup of private gateway and Subscriptions API   ← entra VAULT-TOKEN
c39bc55  16/11  Start step-by-step flow from Distribt 01-Introduccion  ← sale: se reemplaza el código por el del capítulo 1
6d8b7e3  18/11  Add flow 2
…
ffe7d3e  20/11  Add flow 16: .NET Aspire and .NET 8                    ← cada capítulo copia el original, que nunca lo tuvo
```

Por eso, hasta este arreglo, `VAULT-TOKEN` faltaba en `features/flow1` a `flow16` y en `integration-flow`, y solo estaba en `develop` y `main`.

## Ejecución real

Con los 10 servicios arrancados con sus perfiles normales (sin variables a mano):

```text
GET    :60420/health                          200
POST   :60420/subscription  {"email":"arreglo-…"}   202  {"value":true,"errors":[],"success":true}
DELETE :60420/subscription  {"email":"arreglo-…"}   202  {"value":true,"errors":[],"success":true}

Subscriptions.Consumer (consola):
  Email arreglo-…@example.com successfully subscribed. y la dependencia es 1
  the email arreglo-…@example.com has unsubscribed.

subscription.exchange → entraron 2 · salieron a colas 2
Health checks: 7283 7022 60120 60220 7225 60320 60321 60322 60420 7073 → todos 200
```

Antes de los arreglos: `/health` y `POST /subscription` daban `500`; con solo el arreglo 1, `POST /subscription` daba `202` pero el exchange registraba el mensaje sin entregarlo, y `DELETE` no publicaba nada.

## Cómo reproducirlo

Con la infraestructura levantada ([cómo ejecutarla](../../README.md#cómo-ejecutar-la-aplicación)) y los servicios arrancados:

```bash
curl -k https://localhost:60420/health
curl -k -X POST   https://localhost:60420/subscription -H 'Content-Type: application/json' -d '{"email":"tu@ejemplo.com"}'
curl -k -X DELETE https://localhost:60420/subscription -H 'Content-Type: application/json' -d '{"email":"tu@ejemplo.com"}'
curl -k -X POST   https://localhost:7283/subscribe     -H 'Content-Type: application/json' -d '{"email":"tu@ejemplo.com"}'
# En la consola de Subscriptions.Consumer: «successfully subscribed» y «has unsubscribed».
# Mensajes que entran y salen del exchange (RabbitMQ UI: ScatteredAdmin / ScatteredPass):
curl -s -u ScatteredAdmin:ScatteredPass http://localhost:15672/api/exchanges/%2F/subscription.exchange
```

`VAULT-TOKEN` lleva guion: si arrancas el servicio sin su perfil, pásalo con `env 'VAULT-TOKEN=vault-scattered-token' dotnet run …` (`export` no acepta guiones).

## Observaciones del código

- **Los handlers solo escriben en consola.** Ninguno guarda nada; `UnSubscriptionHandler` lo deja dicho con `//TODO: Full use case`. El flujo llega hasta el consumer; lo que haría con el alta o la baja no existe.
- **`IDependenciaTest`.** `SubscriptionHandler` usa una dependencia de prueba del curso (siempre devuelve 1): es la «y la dependencia es 1» del mensaje.
- **El email no se valida.** Ninguno de los dos caminos comprueba el formato.
- **El gateway privado ya responde `401` sin API key** (antes `500`). `ApiKeyMiddleware` lanzaba `UnauthorizedAccessException` y nada la convertía en `401`, y usaba el mismo mensaje si faltaba la key o si era incorrecta. Ahora responde `401` con el formato de `ResultDto`: «The API Key is missing» o «The API Key is not valid». `/health` sigue sin pedir key.
  `src/Shared/Scattered.Shared.Setup/API/Key/ApiKeyMiddleware.cs`
- **Docker con poca memoria.** El stack completo (con Graylog y su Elasticsearch) puede agotar los 4 GB de Docker Desktop y cortar las conexiones a RabbitMQ. Para estos flujos basta con `docker compose start rabbitmq consul vault mysql mongodb`.
