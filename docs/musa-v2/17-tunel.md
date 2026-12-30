# Nueva intención · Enseñar Musa desde la Mac, a costo cero

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [Decisiones](04-decisiones.md) · Plan FDE v7, estaciones 1 a 9

**Estado:** la parte local está hecha y probada. **Nada está publicado en internet.** Publicar exige un dominio, la cuenta de Cloudflare del decisor y su confirmación.

## Estación 1 · Intención

**La petición (30/12/2026):** «¿Cuál sería la mejor forma de llevar esto a prd sin gastar dinero?» De las opciones, el decisor eligió: **la Mac con Cloudflare Tunnel**.

**Hipótesis verificable:** una persona invitada entra con su correo a una dirección pública y usa Musa Web; alguien no invitado no ve nada, y nadie llega a lo interno.

**Qué no es:** no es producción. Sin clientes ni datos reales, sin disponibilidad prometida y solo con la Mac encendida.

## Estación 2 · Lo que hay hoy

Comprobado el 30/12/2026. El gateway público no se puede exponer tal cual:

| Ruta por el gateway público | Hoy |
|---|---|
| `/swagger`, `/health-ui`, `/healthchecks-api` | `200` |
| `/order-ms/swagger`, `/order-ms/health-ui`, `/product-ms/…` | `200`: las rutas antiguas dejan pasar cualquier cosa |
| `/subscribe` | Acepta `POST` y publica un mensaje |

### Escenarios

| # | Escenario | Debe pasar |
|---|---|---|
| T1 | Alguien sin invitación abre la dirección, o llama a la API directamente | Cloudflare pide identificarse; sin sesión no recibe ni un byte de Musa |
| T2 | Un invitado pide una ruta interna | `404` o la página de la web, nunca lo interno |
| T3 | Un invitado usa la web | Todo funciona igual que en local, en la misma dirección y sin CORS |
| T4 | Hay que cortar | Un comando, y la dirección deja de responder |
| T5 | Se trabaja en local como siempre | `verificar.sh` en verde; nada cambia para `localhost` |

## Estación 6 · Decisión propuesta

**D34 · Elegida por el decisor el 30/12/2026. Musa se enseña desde la Mac con Cloudflare Tunnel, con login delante y una lista de lo permitido.**

- **El login lo pone Cloudflare Access**, con correos invitados uno a uno. `cloudflared` comprueba además la firma de cada petición: si Access se desactiva por error, no pasa nada.
- **La puerta exterior del gateway** decide por el nombre pedido. Si no es `localhost`, solo existen la web, `/health` y las cuatro APIs que usa. Es una lista de lo permitido: lo nuevo nace cerrado.
- **El gateway sirve la web**, compilada, en el mismo origen.

| Descartado | Por qué |
|---|---|
| Un túnel rápido, sin dominio | Dirección pública sin login |
| Bloquear rutas concretas en el túnel | Una lista de prohibidos olvida algo; `/Swagger` y `/order-ms/swagger` ya lo demuestran |
| Otro proceso solo para fuera | La memoria está en 2 046 de 2 560 MiB |

**Se revisa cuando** entren datos o clientes reales: entonces hace falta el login propio de Musa y un servidor.

**Consecuencias aceptadas:** los invitados pueden crear y cambiar datos, y Musa no sabe quién fue. La Mac tiene que estar encendida y sin dormir.

**Regla:** `R-puerta-exterior`, desde fuera solo existe lo permitido.

## Lo que hace cada quien

| Paso | Quién |
|---|---|
| Puerta exterior, web en el gateway, script del túnel y pruebas en local | Claude |
| Dominio, cuenta de Cloudflare, aceptar sus condiciones y crear la aplicación de Access | El decisor |
| Instalar `cloudflared` | Claude, con permiso |
| Encender el túnel | El decisor lo confirma |

### Guía para el decisor, una sola vez

1. **Dominio.** Si ya hay uno, se añade a Cloudflare (plan gratuito) y se cambian sus servidores de nombres en el registrador. Cuidado si ese dominio ya tiene correo o una web: hay que revisar que sus registros se copiaron.
2. **Zero Trust.** En el panel de Cloudflare, abrir Zero Trust, elegir el nombre del equipo y el plan gratuito.
3. **Aplicación de Access**, de tipo autoalojada, para `musa.<dominio>`, **sin ruta** (que cubra todo). Una política *Allow* con los correos invitados, uno a uno. Copiar su etiqueta **AUD**.
4. **En la Mac:** `cloudflared tunnel login`, `cloudflared tunnel create musa` y, **solo cuando el paso 3 esté hecho**, `cloudflared tunnel route dns musa musa.<dominio>`.
5. **En `.env`:** `MUSA_TUNEL=musa`, `MUSA_TUNEL_HOST`, `MUSA_ACCESS_EQUIPO` y `MUSA_ACCESS_AUD`.
6. `tools/operacion/tunel.sh comprobar` y después `encender`.

## Resultados

| Comprobación | Resultado |
|---|---|
| T2 · lo interno no se ve desde fuera | `puerta.sh`, 67 de 67, simulando el origen externo. Antes, `/swagger` y `/order-ms/swagger` respondían |
| T3 · la web funciona por la puerta exterior | Las 39 E2E de Musa Web, sobre la web compilada y servida por el gateway |
| T5 · en local nada cambia | [`verificar.sh`](../../tools/verificacion/evidencia/20261230-225312-verificar.json) en verde: 100 flujos y 270/270 pruebas |
| T1 y T4 · Cloudflare pide identificarse, y el corte | **Pendientes:** necesitan el dominio. El script los comprueba al encender y corta si alguien entra sin sesión |

**Límites.** Si la sesión de Access caduca con la web abierta, las peticiones fallan como si Musa no respondiera: se arregla recargando. Un invitado puede crear, cambiar y retirar datos.
