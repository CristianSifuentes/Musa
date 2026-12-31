# Nueva intención · Enseñar Musa a costo cero

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [Decisiones](04-decisiones.md) · Plan FDE v7, estaciones 1 a 9

**Estado:** la máquina de la nube (**D35**, abajo) existe y se ensayó con la tienda el 31/12/2026. Se enciende y se abre solo para enseñarla. La vía de la Mac con Tailscale (D34) queda construida como alternativa.

## D35 · La demostración para clientes, en la nube

**La petición (30/12/2026):** «No quiero pagar nada, quiero desplegarlo en la nube para poder mostrarlo a cliente.» Tailscale no sirve para eso: el cliente tendría que instalar una aplicación.

**La solución:** una máquina de GitHub Codespaces (x86, 2 núcleos, 8 GB), que se enciende para enseñar y se apaga al terminar. El cliente abre un enlace, escribe un código y entra.

| Escenario | Debe pasar | Resultado |
|---|---|---|
| N1 · Alguien tiene el enlace y no el código | `401`: ni la web, ni la API, ni lo interno | `puerta.sh`, en verde. `demo.sh` lo repite por internet antes de darla por publicada |
| N2 · Se olvida configurar el código | La puerta queda cerrada | `R-codigo-de-acceso`; la regla se vio fallar al romperla a propósito |
| N3 · Una máquina recién creada | Musa se levanta desde cero, con datos limpios | [Ensayo en Linux limpio](https://github.com/CristianSifuentes/Musa/actions/runs/52860796077): menos de 2 minutos; 100 flujos, 87 comprobaciones de la puerta y 16 tablas iguales |
| N4 · Un invitado usa la web | Todo funciona | Las 39 E2E, entrando con el código |
| N5 · La máquina real de Codespaces, por internet | Lo mismo que N1 a N4 | N1, por internet el 30/12/2026. Lo demás, en la máquina real y en privado, el 31/12/2026: puerta 161 de 161, 18 de 18 comprobaciones de compra ([registro](../../tools/verificacion/evidencia/20261231-064455-tienda-compras.json)) y una compra con navegador. El 31/12/2026, con el enlace abierto: cada código abre solo lo suyo, y una compra completa con navegador |

**Uso**, desde la Mac: `tools/nube/demo.sh crear`, `probar` (en privado), `publicar`, `apagar` y `borrar`. Lleva la rama en la que está la carpeta, con Musa Web y la tienda ya compiladas. El enlace es uno; el código decide qué se abre (D37).

**Límites, para decirlos antes de que los descubra un cliente:**
- **GitHub enseña un aviso antes de entrar**, en inglés y con tono de alarma, la primera vez en cada navegador. No se puede quitar: hay que avisar a quien reciba el enlace.
- **No es producción.** Unas 60 horas al mes, se apaga sola tras una hora sin uso y el enlace es de GitHub, no propio.
- Quien tenga el código puede crear, cambiar y retirar datos, y Musa no sabe quién fue. Cambiar el código echa a todos.
- En la máquina de 8 GB quedan unos 2,5 GB disponibles después de 20 compras y 20 duelos. Encenderla y comprobarla tarda unos 7 minutos.
- Si nadie la usa durante 7 días, GitHub la borra con sus datos. Se vuelve a crear con `crear`.
- Los términos de Codespaces no mencionan las demostraciones a clientes: ni las permiten ni las prohíben de forma expresa.

---

# Alternativa: desde la Mac, con Tailscale (D34)

## Estación 1 · Intención

**La petición (30/12/2026):** «¿Cuál sería la mejor forma de llevar esto a prd sin gastar dinero?» El decisor eligió primero la Mac con Cloudflare Tunnel. Como exige pagar un dominio, el mismo día decidió: «no quiero gastar nada, vamos con **Tailscale**».

**Hipótesis verificable:** una persona invitada, con Tailscale instalado, abre una dirección y usa Musa Web; alguien no invitado no llega ni a la dirección, y nadie llega a lo interno.

**Qué no es:** no es producción. Sin clientes ni datos reales, sin disponibilidad prometida y solo con la Mac encendida.

## Estación 2 · Lo que hay hoy

Comprobado el 30/12/2026. El gateway público no se puede exponer tal cual:

| Ruta por el gateway público | Hoy |
|---|---|
| `/swagger`, `/health-ui`, `/healthchecks-api` | `200` |
| `/order-ms/swagger`, `/order-ms/health-ui`, `/product-ms/…` | `200`: las rutas antiguas dejan pasar cualquier cosa |
| `/subscribe` | Acepta `POST` y publica un mensaje |

**Y la infraestructura estaba abierta a la red local.** SQL Server, MySQL, MongoDB, RabbitMQ, Consul y Vault escuchaban en todas las direcciones: 20 puertos, con contraseñas de desarrollo que están en el repositorio público. Cualquiera en la misma wifi podía entrar, y un invitado de Tailscale también. Los servicios .NET ya escuchaban solo en `localhost`.

### Escenarios

| # | Escenario | Debe pasar |
|---|---|---|
| T1 | Alguien sin invitación abre la dirección | No llega: la dirección solo existe dentro de Tailscale |
| T2 | Un invitado pide una ruta interna | `404` o la página de la web, nunca lo interno |
| T3 | Un invitado usa la web | Todo funciona igual que en local, en la misma dirección y sin CORS |
| T4 | Hay que cortar | Un comando, y la dirección deja de responder |
| T6 | Un invitado, o alguien en la misma wifi, prueba otros puertos de la Mac | Ningún puerto de Musa responde |
| T5 | Se trabaja en local como siempre | `verificar.sh` en verde; nada cambia para `localhost` |

## Estación 6 · Decisión

**D34 · Musa se enseña desde la Mac con Tailscale.** Tres barreras, cada una suficiente por separado para lo interno:

- **Quién entra:** solo las personas invitadas, una a una, a esta máquina. Nunca se usa Funnel, que la abriría a internet; el script lo comprueba.
- **Qué ven:** la puerta exterior del gateway. Lo que no se pide como `localhost`, o llega reenviado, solo ve la web, `/health` y las cuatro APIs que usa. Es una lista de lo permitido: lo nuevo nace cerrado.
- **Qué más hay:** nada. Todos los puertos de `docker-compose.yaml` escuchan solo en `127.0.0.1`.

El gateway sirve la web compilada en el mismo origen, sin CORS.

| Descartado | Por qué |
|---|---|
| Cloudflare Tunnel con Access | Exige un dominio de pago |
| Tailscale Funnel, o un túnel rápido de Cloudflare | Dirección pública sin login |
| Bloquear rutas concretas | Una lista de prohibidos olvida algo; `/Swagger` y `/order-ms/swagger` ya lo demuestran |

**Consecuencias aceptadas:** cada invitado instala una aplicación; puede crear y cambiar datos, y Musa no sabe quién fue; la Mac tiene que estar encendida y con la tapa abierta. El plan gratuito de Tailscale es para uso no comercial.

**Se revisa cuando** entren clientes, uso comercial o datos reales: entonces hacen falta el login propio de Musa y un servidor.

## Guía, una sola vez

| Paso | Quién |
|---|---|
| 1. Instalar Tailscale, abrirlo e iniciar sesión; macOS pide permiso para la extensión de red | El decisor |
| 2. En el panel, dar a la máquina un nombre neutro: al activar HTTPS, ese nombre queda en un registro público de certificados | El decisor, o Claude con permiso |
| 3. En el panel, *DNS*: activar MagicDNS y HTTPS Certificates | El decisor, o Claude con permiso |
| 4. En el panel, *Access controls*: que los invitados (`autogroup:shared`) solo lleguen al puerto 443 | El decisor, o Claude con permiso |
| 5. `tools/operacion/compartir.sh comprobar` y después `encender` | El decisor lo confirma |
| 6. Invitar: en *Machines*, *Share* sobre esta Mac, y enviar el enlace | El decisor |

Para cortar: `tools/operacion/compartir.sh apagar`. Para quitar a una persona: en *Machines*, retirarle el acceso.

## Resultados

| Comprobación | Resultado |
|---|---|
| T2 · lo interno no se ve desde fuera | `puerta.sh`, 67 de 67, simulando el origen externo |
| T3 · la web funciona por la puerta exterior | Las 39 E2E de Musa Web, sobre la web compilada y servida por el gateway |
| T6 · puertos cerrados | `puertos.sh`: antes, 20 abiertos a la red; ahora, ninguno. Un sondeo desde la dirección de la red local no encontró ninguno |
| Recrear los contenedores no perdió nada | Mismas filas en Mongo, MySQL y SQL Server, con copia previa |
| Desde D35, por esta vía también se pide el código | `puerta.sh` |
| T5 · en local nada cambia | [`verificar.sh`](../../tools/verificacion/evidencia/20261230-231137-verificar.json) en verde: 100 flujos y 270/270 pruebas |
| T1 y T4 · quien no está invitado no entra, y el corte | **Pendientes:** necesitan Tailscale |
