# Nueva intención · Musa como tienda en línea

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La demostración en la nube](17-tunel.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** estaciones 1 a 6 **firmadas** el 30/12/2026. En construcción: **fases 1 a 5 de 6 completas**; la 6, probada en la nube y a falta de [la prueba con tres personas](18-tienda-prueba.md) ([resultados](#resultados)).

## Estación 1 · Intención

**La petición, en palabras del cliente (30/12/2026):** «Lo que necesitamos es poder ampliar Musa como plataforma a que sea una tienda online.»

**Hipótesis verificable:** una persona que no conoce Musa abre un enlace, encuentra una obra, confía en ella y la compra en menos de 5 minutos, sin preguntar nada.

| | |
|---|---|
| Para qué | Demostrar el perfil de FDE del decisor: un sistema completo, desde la necesidad hasta la compra |
| Quién decide | Cristian Sifuentes |
| Quién la usa | Una persona invitada que hace de cliente |
| Quién opera | El decisor, desde Musa Web: ve el pedido, lo marca como pagado y lo despacha |
| Dolor | Hoy Musa solo se puede enseñar desde el panel interno. Quien la ve no puede vivirla como cliente |
| Qué vende | Solo lo de Musa |

### Criterio de éxito

1. **Tres personas que no conocen Musa** completan la compra, **las tres**, en menos de 5 minutos desde que abren el enlace y sin ayuda. El decisor observa sin intervenir; donde se atoren queda anotado.
2. Cada pedido aparece en Musa Web con el stock descontado.
3. Ningún pedido confirmado se cancela por falta de stock.

### Qué no es

- No vende de verdad: el pago es simulado, y la tienda lo dice claramente.
- No es un marketplace ni tiene vendedores.
- No pide datos de tarjeta ni datos personales reales.
- No es producción: el enlace funciona mientras la demostración esté encendida.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| Las obras no tienen fotos, y sin fotos cuesta confiar en una obra | Estación 2 |
| El código de acceso (D35) gasta parte de los 5 minutos | Estación 2 |
| Los 39 productos de SQLDeep no se ofrecen en pedidos nuevos (D29) | Estación 4 |
| Los productos de prueba aparecerían en la tienda | Estación 4 |

### De dónde sale

Reseñas públicas de Farfetch y de tiendas de arte, leídas a través de un buscador el 30/12/2026. Son una muestra, no una medición, y los sitios de quejas atraen a los más molestos.

| Lo que se repite | Qué significa para Musa |
|---|---|
| Pedidos cancelados por falta de stock después de confirmarlos | Musa ya reserva el stock antes de confirmar (D5) |
| Atención lenta o sin respuesta | El cliente debe poder ver su pedido sin preguntar |
| Dudas sobre la autenticidad; en arte, certificados que no llegan y obras dañadas | La ficha de la obra tiene que dar confianza |
| Reembolsos que no llegan | Musa no cobra ni gestiona devoluciones: aquí queda fuera |

**Firmado por Cristian Sifuentes, 30/12/2026.** El cómo no se decide aquí: es la estación 4.

## Estación 2 · Descubrimiento

**Bitácora confirmada el 30/12/2026.** Lo que dijo el decisor el 30/12/2026: «Sí, las 24 piezas, quiero web e invitado, Vestra respeta con los estilos, y las imágenes las vamos a tomar del proyecto web nuevo de Angular llamado musa-online, solo para estas 24 piezas; el llamado sí se realizará a Musa, pero las imágenes se tomarán del nuevo proyecto.»

### Lo que hay hoy

Comprobado el 30/12/2026, solo leyendo.

| # | Hallazgo | Por qué importa |
|---|---|---|
| T1 | Un producto de Musa tiene código, nombre, categoría, precio, stock y descripción. No tiene foto, artista ni moneda | Es lo primero que se mira para confiar en una obra |
| T2 | Los 39 productos de SQLDeep no se ofrecen en pedidos nuevos (D29: los datos originales se comparan fila por fila). Los otros 280 no son de SQLDeep, y casi todos vienen de pruebas | La tienda necesita su propia colección, y no puede enseñar todo el catálogo |
| T3 | Para comprar, Musa exige un cliente registrado: nombre, apellido, correo único, ciudad, país y tipo | Comprar como invitado tiene que resolverlo por dentro |
| T4 | Un correo repetido se rechaza | Un invitado que vuelve a comprar no puede toparse con un error |
| T5 | Los países originales son 12, todos de América Latina | Un invitado de otro país no podría dar su dirección |
| T6 | **Quien pasa el código de acceso puede pedir la lista de todos los clientes y pedidos** | En el panel interno es normal; en una tienda, un comprador vería datos de otros |

### Requisitos

| Quién | Qué espera | Fallo aceptable |
|---|---|---|
| Comprador | Ver las 24 piezas con su foto, precio y si quedan unidades | Ninguno: solo se muestran esas 24 |
| Comprador | Saber si una pieza es original, edición numerada o lámina; su artista, técnica y medidas | Ninguno: es lo que da confianza |
| Comprador | Comprar como invitado, sin contraseña: nombre, correo y dirección | Ninguno |
| Comprador | Seguir su pedido con un enlace propio | Segundos de retraso |
| Comprador | **Ver solo lo suyo**, nunca clientes ni pedidos de otros | Ninguno |
| Decisor | Ver el pedido en Musa Web y avanzarlo | Segundos de retraso |

### Restricciones del decisor

- **Web:** pensada primero para computadora. En celular tiene que poder usarse, pero no es la prioridad.
- **Aplicación nueva:** `musa-online`, en Angular. **Prioridad del decisor: que sea una copia de Vestra**, con su misma arquitectura, estilos y diseño. Lo que cambie respecto a Vestra tiene que justificarse.
- **De dónde sale cada cosa:** productos, precios, stock y pedidos, de Musa. Las imágenes, de `musa-online`, y solo para estas 24 piezas.

### La colección: 24 piezas nuevas

Nombres y artistas inventados. Precios en la escala actual de Musa, sin símbolo de moneda.

| Categoría | Pieza | Precio | Unidades |
|---|---|---|---|
| Pintura | Óleo *Lluvia sobre Coyoacán* | 1 450 | 1 |
| Pintura | Óleo *Barrio Alto de noche* | 980 | 1 |
| Pintura | Acrílico *Desierto en rojo* | 620 | 1 |
| Pintura | Acuarela *Jacarandas* | 240 | 1 |
| Escultura | Bronce *Ave en reposo* | 890 | 5 |
| Escultura | Madera *Raíz* | 540 | 1 |
| Escultura | Piedra *Luna partida* | 380 | 3 |
| Fotografía | *Niebla en el Ajusco* | 320 | 15 |
| Fotografía | *Sal y cielo* | 280 | 15 |
| Fotografía | *Mercado al amanecer* | 190 | 25 |
| Fotografía | *Azotea azul* | 140 | 25 |
| Cerámica | Vasija *Barro oscuro* | 260 | 1 |
| Cerámica | Jarrón *Marea* | 180 | 8 |
| Cerámica | Cuenco *Arena* | 75 | 20 |
| Cerámica | Par de tazas *Humo* | 58 | 30 |
| Grabado y Serigrafía | Linograbado *Colibrí negro* | 120 | 30 |
| Grabado y Serigrafía | Serigrafía *Sol de papel* | 95 | 50 |
| Grabado y Serigrafía | Xilografía *Monte* | 150 | 20 |
| Grabado y Serigrafía | Litografía *Tranvía* | 170 | 20 |
| Ilustración y Láminas | Lámina *Plantas de patio* | 38 | 100 |
| Ilustración y Láminas | Lámina *Ciudad de agua* | 42 | 100 |
| Hogar y Diseño (categoría nueva) | Tapiz tejido *Horizonte* | 460 | 2 |
| Hogar y Diseño (categoría nueva) | Manta *Telar gris* | 210 | 10 |
| Hogar y Diseño (categoría nueva) | Espejo *Cobre* | 330 | 4 |

### Alcance

| Primera versión | Después | Fuera |
|---|---|---|
| Portada, listado, ficha, bolsa, compra como invitado con pago simulado y seguimiento del pedido | Cuentas, favoritos guardados, devoluciones, correos reales, varios idiomas y monedas | Vendedores, cobro real, ropa y tallas |

### Lo que la copia trae y hay que decidir en la estación 4

| En Vestra | La pregunta |
|---|---|
| Mujer, Hombre y Niños; tallas; diseñadores | A qué corresponden en una tienda de arte |
| Cuentas simuladas, favoritos y rebajas | Qué se queda y qué se oculta, si se compra como invitado |
| Seis idiomas y 12 monedas | Musa no dice su moneda, y cada texto nuevo pide cinco traducciones |
| Fotos anchas en la portada | Las 24 imágenes son verticales: hay que recortarlas o hacer alguna más |
| Defectos medidos el 30/12/2026: 13 dependencias con vulnerabilidades, el catálogo guardado un año en el navegador, páginas inexistentes que responden 200 | No se copian: se corrigen al nacer |

### Respondido

**Las 24 imágenes** se generan con una IA de imágenes, todas con el mismo estilo: [fichas y textos](18-tienda-imagenes.md).

### Falta por responder

| Pregunta | Quién |
|---|---|
| ¿Quiénes serán las tres personas de la prueba? | El decisor, antes de la estación 8 |

**Confirmada por Cristian Sifuentes, 30/12/2026.**

## Estación 3 · Auditoría

**Confirmada por Cristian Sifuentes el 30/12/2026**, con los 12 países originales de Musa como destino. Qué hace el visitante en cada paso, qué se le pide a Musa y qué falta. Comprobado el 30/12/2026 leyendo el código y con lecturas al gateway; no se escribió nada.

### El recorrido, paso a paso

El reparto del tiempo es una estimación, no una medición: suma unos 4 minutos y deja 1 de margen.

| # | Paso | Tiempo | Qué se pide a Musa | ¿Existe hoy? | Criticidad |
|---|---|---|---|---|---|
| 1 | Abre el enlace y escribe el código de acceso | 20 s | La puerta exterior (D35) | Sí | Importante |
| 2 | Ve la portada y elige una categoría | 30 s | Productos y categorías | Sí. La foto la pone `musa-online` | Importante |
| 3 | Recorre el listado y filtra | 45 s | Nada más: ya tiene los productos | Sí | Importante |
| 4 | Abre una pieza y decide si confía en ella | 50 s | Precio y stock del momento | Sí. **Faltan** artista, técnica, medidas y tipo | **Crítica** |
| 5 | La agrega a la bolsa | 10 s | Nada: la bolsa vive en su navegador | No hace falta | Importante |
| 6 | Escribe sus datos: nombre, apellido, correo, calle, ciudad y país | 60 s | Países activos | Sí | Importante |
| 7 | Confirma la compra, con el aviso de que no se cobra | 15 s | Cliente y pedido | **Solo por partes** (ver huecos 2 y 3) | **Crítica** |
| 8 | Ve su confirmación y abre su seguimiento | 10 s | Su pedido, y solo el suyo | **No** (ver hueco 1) | **Crítica** |

Los pasos 2 a 4 se responden en unos 20 a 30 ms de mediana en esta Mac (10 lecturas por ruta, una a la vez). **La espera no será de Musa, sino de las decisiones de la persona.**

### Volumen

Tres personas en la prueba, una compra cada una, y visitas sueltas en las demostraciones. No hay un problema de carga: el escenario C1 ya probó 1 000 pedidos a la vez ([15](15-carga-1000-pedidos.md)).

### Escalón

**Ningún paso necesita inteligencia artificial.** Todas las entradas se pueden ordenar con listas, filtros y un formulario, así que todo se resuelve con reglas fijas. Un asistente que recomiende obras sería otra intención.

### Lo que le falta a Musa

| # | Hueco | Consecuencia si no se resuelve | Gravedad |
|---|---|---|---|
| 1 | **Las rutas del panel son las mismas que usaría la tienda.** Quien pasa el código puede leer todos los clientes y pedidos, y también **cambiar precios, stock o retirar productos**. Los pedidos llevan números seguidos: con el 16 930 se adivina el 16 931 | Un comprador vería datos de otros, o cambiaría un precio antes de comprar | **Alta** |
| 2 | Comprar exige crear antes el cliente, y Ventas lo conoce por un evento que sale como mucho una vez por segundo | Comprar enseguida puede dar «Sales no conoce: cliente» | **Alta** |
| 3 | El correo es único: el segundo pedido del mismo invitado se rechaza al crear el cliente | Quien repite no puede comprar | Media |
| 4 | Un producto no guarda artista, técnica, medidas ni tipo | Falta lo que da confianza | Media |
| 5 | El listado de Musa devuelve los 319 productos | La tienda tiene que mostrar solo sus 24 | Media |
| 6 | Las 24 piezas y la categoría Hogar y Diseño no existen | No hay qué vender | Media: se crean con las rutas de hoy |

El hueco 1 existe desde la demostración de Musa Web, donde se aceptó porque quien entra hace de operador (D35). **Con compradores deja de ser aceptable.**

### Lo que dice la auditoría

- La mayor parte del recorrido ya existe: navegar no necesita nada nuevo.
- El trabajo de verdad está en los pasos 7 y 8: **una compra en una sola petición y un seguimiento que solo enseñe lo propio.**
- La tienda necesita su propia puerta, con lo mínimo permitido, separada de la del panel.

## Estación 4 · Tamaño justo y decisiones

**D36 a D40, firmadas por Cristian Sifuentes el 30/12/2026.** Están también en [04-decisiones.md](04-decisiones.md).

### D36 · `musa-online` es una copia de Vestra, adaptada solo donde el arte lo exige

| En Vestra | En `musa-online` | Por qué |
|---|---|---|
| Estilos, componentes, carpetas, bolsa, favoritos, tema oscuro y filtros en la dirección | **Igual** | Es la prioridad del decisor |
| Mujer, Hombre, Niños | **Arte** (pintura, escultura, fotografía: 11), **Ediciones** (grabado, ilustración: 6) y **Hogar** (cerámica, hogar y diseño: 7) | Conserva los tres departamentos y su navegación |
| Diseñadores | Artistas | Misma página, otro dato |
| Tallas y edades | Se quitan; la ficha enseña técnica, medidas y tipo | Una obra no tiene talla |
| Cuentas simuladas y rebajas | Se ocultan | Se compra como invitado, y no hay piezas rebajadas |
| Seis idiomas | Español, que abre primero, e inglés | Cada texto nuevo pediría cinco traducciones |
| 12 monedas con conversión fija | Una sola moneda (D40) | Musa no convierte precios |
| Servidor propio que arma las páginas | Se compila como archivos y la sirve el gateway, igual que Musa Web | Los procesos .NET ya usan 2 063 de 2 560 MiB, y una demostración con código no necesita buscadores |

Descartado: una tienda desde cero (contradice la prioridad) y añadirla dentro de Musa Web (mezcla operador y comprador). **Se revisa cuando** la tienda se publique sin código: ahí sí importan los buscadores y vuelve el servidor.

### D37 · La tienda tiene su propia puerta: `/api/shop`, en el gateway público

| Alternativa | A favor | En contra | ¿Se elige? |
|---|---|---|---|
| Ocultar botones en la web y usar las rutas del panel | Nada que construir | No protege: cualquiera puede llamar a la ruta | No |
| Un servicio nuevo para la tienda | Separación completa | Un proceso 14 en una Mac al límite de memoria | No |
| **Un módulo pequeño en el gateway público** | Sin proceso nuevo, y una lista corta de lo permitido | El gateway deja de ser solo un paso | **Sí** |

Solo cinco cosas: ver la colección, ver una pieza, los países de envío, comprar y ver el pedido propio. **El código que se escribe decide qué se abre:** el de comprador, la tienda y `/api/shop`; el de operador, Musa Web como hoy (D35). Con el de comprador, las rutas del panel responden `404`.

**Se revisa cuando** haya cuentas o la tienda necesite guardar datos propios: entonces merece su servicio.

### D38 · Comprar es una sola petición, y se puede repetir sin comprar dos veces

La puerta busca al cliente por su correo o lo crea, espera a que Ventas lo conozca y crea el pedido con la misma `Idempotency-Key` del comprador. Resuelve los huecos 2 y 3.

- **Solo vende las 24 piezas**, comprobado en el servidor. Así D29 (los datos originales de SQLDeep no se tocan) se cumple también si alguien llama a la ruta a mano.
- Máximo 10 unidades por pieza, como en Vestra.
- Si el correo ya existe, usa ese cliente sin cambiarlo ni mostrar sus datos.

Descartado: que lo haga el navegador en dos pasos (tendría que poder leer clientes) y permitir pedidos sin cliente (rompe el modelo de las 9 tablas).

### D39 · El seguimiento es un enlace que no se puede adivinar

El enlace lleva el número del pedido y una firma que solo el servidor puede hacer. Sin la firma correcta responde `404`, igual que si el pedido no existiera. No guarda nada nuevo.

Descartado: pedir número y correo (los números son seguidos, y un correo se conoce) y obligar a crear una cuenta. **Consecuencia aceptada:** quien tenga el enlace ve ese pedido.

### D40 · Las fichas y las imágenes viven en `musa-online`; los precios se muestran en USD

- Artista, técnica, medidas, tipo e imagen, por código de producto. Nombre, precio y stock, siempre de Musa.
- Descartado: columnas nuevas en Musa. Las usaría una sola pantalla, para 24 piezas. **Se revisa cuando** haya más piezas o quien las edite no toque código.
- En Musa Web se decidió no poner moneda. En una tienda, un precio sin moneda resta confianza: se muestra **USD**, solo en la tienda. Las cifras no se convierten.

### Lo que se decide empeorar

La demostración necesita dos códigos en vez de uno, y el gateway gana responsabilidad. Las piezas únicas se agotan: después de cada prueba, el decisor cancela los pedidos en Musa Web y las unidades vuelven.

### Costo

Cero en dinero: sin servicios de pago ni procesos nuevos.

## Estación 5 · Spec de una página

**Firmada por Cristian Sifuentes el 30/12/2026.** Lo que no está aquí queda fuera.

**1 · Propósito.** Que alguien que no conoce Musa encuentre una obra, confíe en ella y la compre en menos de 5 minutos, sin ayuda.

**2 · Usuario y disparador.** Un comprador invitado que abre el enlace y escribe el código de comprador. El operador sigue en Musa Web, con el suyo.

**3 · Entradas.** Nombre, apellido, correo, calle, ciudad, país (los activos de Musa) y las piezas de la bolsa. Nada más: ni teléfono, ni tarjeta, ni contraseña. La tienda pide usar datos inventados.

**4 · Pantallas.** Las de Vestra: portada, departamento, listado con filtros, artistas, ficha, bolsa y favoritos. Nuevas: el formulario de compra y el seguimiento. En español e inglés, con precios en USD.

**5 · Contrato.** Todo aditivo; errores en ProblemDetails, como hoy.

| Ruta | Devuelve | Si falla |
|---|---|---|
| `GET /api/shop/products` | Las piezas de la colección: código, nombre, categoría, precio y unidades | `503` si Catálogo no responde |
| `GET /api/shop/products/{code}` | Una pieza | `404` si no es de la colección, aunque exista en Musa |
| `GET /api/shop/countries` | Países activos: id y nombre | |
| `POST /api/shop/orders`, con `Idempotency-Key` | Número, total, estado y enlace de seguimiento | `400` con el campo; `409` si se agotó o cambió el precio; `503` si no se pudo, y repetir es seguro |
| `GET /api/shop/orders/{id}/{firma}` | Estado, piezas, total, ciudad y número de guía. **Nunca** el correo ni la calle | `404` si la firma no es correcta |

El comprador envía el total que vio. Si el precio cambió entretanto, no se compra: se le enseña el nuevo.

**6 · Reglas nuevas.** Cada una se verá fallar antes de construirse.

| Identificador | Regla |
|---|---|
| R-coleccion | La tienda enseña y vende solo las piezas de su colección; una sin ficha o sin imagen no se muestra |
| R-puerta-de-la-tienda | Con el código de comprador solo existen la tienda y `/api/shop`; lo del panel es `404`. Si falta un código o los dos son iguales, la puerta de la tienda está cerrada |
| R-compra-de-invitado | Repetir la compra con la misma clave da el mismo pedido; un correo conocido no falla ni revela datos |
| R-seguimiento-propio | Sin la firma correcta, un pedido ajeno responde igual que uno inexistente |

**7 · Escenarios, con umbral fijado antes de medir.**

| # | Escenario | Umbral |
|---|---|---|
| O1 | Tres personas que no conocen Musa compran sin ayuda | 3 de 3, cada una en menos de 5 minutos |
| O2 | Un comprador nuevo pulsa «Comprar» | p95 < 4 s en 20 compras, y ninguna falla porque Ventas aún no lo conozca |
| O3 | Dos compradores confirman a la vez la misma pieza única | 1 pedido y 1 «se agotó», en 20 de 20 intentos |
| O4 | Un comprador prueba las rutas del panel, un pedido ajeno o un producto fuera de la colección | 0 respuestas con datos |
| O5 | Musa sigue igual para todo lo demás | `verificar.sh` en verde y `datos.sh`, 16 de 16 |

**8 · Parada.** La compra espera a Ventas 5 segundos como mucho; si no llega, responde `503` y la bolsa no se vacía. Repetir usa la misma clave.

**9 · Fallos.** Catálogo caído: se dice y se puede reintentar. Una pieza se agota en la bolsa: se señala y no se cobra. Se corta la red al comprar: al reintentar, el mismo pedido. Falta una imagen: la pieza no se muestra.

**10 · Lo que NO hace.** No cobra ni pide tarjeta. No envía correos: el enlace de seguimiento se ve en pantalla. Sin cuentas, devoluciones, cancelación por el comprador, rebajas, cupones, reseñas, recomendaciones con IA, otras monedas ni otros vendedores. No vende los productos de SQLDeep. No es producción.

## Estación 6 · Arquitectura

**Firmada por Cristian Sifuentes el 30/12/2026.**

### Cómo se conecta

```mermaid
flowchart LR
    C[Comprador] -->|código de comprador| P[Puerta exterior del gateway]
    O[Operador] -->|código de operador| P
    P -->|comprador| T[musa-online, en archivos]
    P -->|comprador| S["/api/shop"]
    P -->|operador| W[Musa Web y las rutas del panel]
    S -->|colección, precio y stock| K[Catalog]
    S -->|busca o crea al cliente| U[Customers]
    S -->|crea y lee el pedido| V[Sales]
    U -.->|evento| V
    V -->|reserva| K
```

### Dónde vive cada cosa

| Pieza | Lugar | Contiene |
|---|---|---|
| La puerta y sus dos códigos | `Musa.API.Public`, junto a la actual | Qué abre cada código |
| `/api/shop` | `Musa.API.Public/Tienda` | Reglas puras (colección, firma, qué responder) separadas de las llamadas a los servicios, para probarlas sin levantar nada |
| La lista de los 24 códigos que se venden | Configuración del gateway | Lo que el servidor permite |
| Fichas e imágenes | `musa-online` | Lo que la web enseña. Una comprobación compara las dos listas |
| La colección en Musa | Un guion que usa las rutas de hoy y se puede repetir | La categoría y las 24 piezas, también en una máquina nueva |

Catalog y Customers no cambian. **Sales gana un campo:** hoy responde `409` tanto si no hay stock como si la misma compra está en curso, y solo se distinguen por el texto. Se añade un código al error; nadie pierde nada.

### La compra, por dentro

1. Se validan los datos y que todas las piezas sean de la colección.
2. Se busca al cliente por su correo exacto; si no está, se crea. Si dos peticiones lo crean a la vez, la segunda usa el de la primera.
3. Se pide el pedido a Sales con la clave del comprador. Si aún no conoce al cliente, se repite cada 250 ms, 5 segundos como mucho.
4. Sales reserva el stock y guarda el pedido, como hoy.
5. Si el total no es el que vio el comprador, se cancela al momento, el stock vuelve y se responde `409` con el precio nuevo.
6. Se devuelve el número y el enlace firmado.

**Aclaración a la spec:** los 5 segundos son la espera a que Ventas conozca al cliente. La compra entera tiene un tope de 15, porque la reserva tiene sus propios reintentos.

### Comprobado antes de decidir

En una copia temporal de Vestra, el 30/12/2026:

| Duda | Resultado |
|---|---|
| ¿Compila sin su servidor, solo como archivos? | Sí: 1,3 MB en total, 117 kB transferidos al abrir (estimación de la compilación) |
| ¿Español al abrir e inglés aparte? | Sí: español en `/` e inglés en `/en/` |
| ¿Qué pasa con las 13 dependencias vulnerables? | Sin el servidor quedan 7. Hay versión corregida; se suben al crear `musa-online` |

Al leer cómo el gateway sirve Musa Web aparecieron dos cosas que hay que cambiar para la tienda:
- Guarda un año todo archivo con un guion en el nombre. `PINT-101.webp` lo tiene: si se cambia una foto, no se vería. Solo deben guardarse los que llevan huella.
- Devuelve siempre la misma página de inicio. En `/en/` tiene que ser la inglesa.

### Orden de construcción

Una fase no empieza sin cruzar la puerta de la anterior.

| Fase | Se construye | Puerta |
|---|---|---|
| 1 | La colección: categoría y 24 piezas en Musa | Repetir el guion no duplica nada; `datos.sh`, 16 de 16 |
| 2 | Los dos códigos y las lecturas de `/api/shop` | R-coleccion y R-puerta-de-la-tienda, vistas fallar y en verde; O4 para lecturas |
| 3 | La compra y el seguimiento | R-compra-de-invitado y R-seguimiento-propio; O2, O3 y O5 |
| 4 | `musa-online`: la copia de Vestra con el catálogo de Musa | Las 24 piezas se ven; mismo diseño, comparado pantalla por pantalla |
| 5 | Formulario de compra y seguimiento | Una compra completa en el navegador, en español e inglés; accesibilidad |
| 6 | La demostración en la nube, con un enlace y dos códigos | O1: tres personas, las tres en menos de 5 minutos |

Las imágenes hacen falta en la fase 4. Hasta entonces, las piezas sin foto usan un recuadro gris **solo en desarrollo**.

### Riesgos

| Riesgo | Severidad | Respuesta |
|---|---|---|
| La puerta de la tienda deja pasar algo del panel | Alta | Lista de lo permitido, como en D34, y `puerta.sh` con el código de comprador |
| Las imágenes no llegan o no combinan | Alta | Tres de prueba antes de las 24 |
| La Mac se queda sin memoria al levantar todo | Media | No hay procesos nuevos; no se tiene Musa Web y la tienda en desarrollo a la vez |
| La máquina de la nube no aguanta | Media | Ya levantó los 13 servicios; se vuelve a medir en la fase 6 |
| Dos aplicaciones parecidas se separan | Baja | Aceptado: Vestra es una muestra y `musa-online`, un producto |

## Resultados

### Fase 1 · La colección en Musa

Construido: [`tools/tienda/coleccion.sh`](../../tools/tienda/coleccion.sh), con sus datos en `coleccion.json`. Usa las rutas de Catalog de siempre; ningún servicio cambió.

| Comprobación | Resultado |
|---|---|
| Vista fallar antes de crear nada | 25 fallas: la categoría y las 24 piezas |
| Después de crearla | 24 piezas, 0 fallas |
| Repetir el guion | 0 creadas, 0 fallas; la categoría sigue una sola vez |
| Ventas las conoce | Las 24, por evento |
| Datos de SQLDeep (D29) | `datos.sh`, 16 de 16 |
| Colas de muertos | 0 mensajes |

**Límites.** El guion no corrige precio ni stock de una pieza que ya existe: solo avisa, porque pueden haber cambiado al vender. Se probó en esta Mac; en una máquina nueva, en la fase 6.

### Fase 2 · La puerta de la tienda y sus lecturas (`4a06516`)

Construido: los dos códigos (`MUSA_CODIGO_ACCESO`, el de operador, y `MUSA_CODIGO_TIENDA`, el de comprador, en `.env`) y las lecturas de `/api/shop`: piezas, una pieza y países de envío.

| Comprobación | Resultado |
|---|---|
| La puerta en vivo, vista fallar antes de construir | 28 fallas, las nuevas; las anteriores, en verde |
| La puerta después | `puerta.sh`, 161 de 161. Con el código de comprador, todo lo del panel responde `404`, al leer y al escribir |
| Las reglas, rotas a propósito | 5 de 5 detectadas: el comprador llega al panel, códigos iguales, falta un código, vende todo, envía a cualquier país |
| O4, para lecturas | 0 respuestas con datos del panel |
| O5 | [`verificar.sh`](../../tools/verificacion/evidencia/20261231-043059-verificar.json) en verde: 100 flujos, 304 pruebas, 42 reglas y 16 de 16 tablas |
| El operador sigue igual | Las 39 E2E de Musa Web, entrando desde fuera con su código |
| Catálogo caído | `503` con un mensaje claro, en unos 5 segundos |
| Tiempo de las 24 piezas | p95 de 44 ms en 20 peticiones seguidas, en esta Mac |

**Encontrado al comprobar:**
- La lista de países de envío incluía nombres que dejaron otras pruebas. Ahora son los 12 originales, por su código, en la configuración.
- Cinco E2E de Musa Web fallaron: buscaban un campo que contuviera «Ciudad», y coincidía con la pieza *Ciudad de agua*. Era un defecto de la prueba, corregido en `musa-web`; la aplicación no cambió.

**Decidido al construir:** desde fuera, `/entrar` se puede abrir siempre, para cambiar de un código al otro en el mismo navegador.

**Límites.** La tienda todavía no tiene web: se comprobó con páginas de mentira que cada código abre la suya y que `/en/` da la inglesa. `demo.sh` aún no conoce el segundo código: es de la fase 6.

### Fase 3 · La compra y el seguimiento (`1eb3520`)

Construido: `POST /api/shop/orders` y `GET /api/shop/orders/{id}/{firma}`. Sales añade `code` a sus rechazos al crear un pedido. La clave que firma los enlaces (`MUSA_CLAVE_SEGUIMIENTO`) se crea sola en `.env`; sin ella la tienda no vende.

| Comprobación | Resultado |
|---|---|
| O2 · un comprador nuevo pulsa «Comprar» | [p95 de 1 137 ms](../../tools/verificacion/evidencia/20261231-044111-tienda-compras.json) en 20 compras seguidas (umbral, 4 000); ninguna falló |
| O3 · dos a la vez por la misma pieza única | 20 de 20: uno la obtiene y al otro se le dice cuál se agotó |
| O4 · datos ajenos | Con la firma de otro pedido, `404`, igual que uno inexistente. Un original de SQLDeep no se vende |
| O5 | [`verificar.sh`](../../tools/verificacion/evidencia/20261231-044337-verificar.json) en verde: 100 flujos, 326 pruebas, 44 reglas |
| Cuatro clics a la vez de alguien nuevo | Un pedido y una unidad |
| El mismo correo, otra vez | Compra, y es el mismo cliente |
| El precio cambió | No queda pedido vivo, y se dice el nuevo |
| Las reglas, rotas a propósito | 6 de 6 detectadas |
| Después de probar | Las unidades volvieron; colas de muertos en 0 |

En vivo lo comprueba [`tools/tienda/compras.py`](../../tools/tienda/compras.py), desde fuera y con el código de comprador.

**Decidido al construir:** la clave que llega a Sales une la del comprador con lo que compra. La misma clave con otra bolsa es otra compra, y no puede coincidir con una del panel.

**Límites.**
- O2 se midió con compras seguidas, no simultáneas, en esta Mac.
- Cada corrida deja pedidos cancelados y clientes `e2e-tienda-…` retirados: Musa no borra.
- **Sin comprobar, anterior a la tienda:** si MongoDB guarda un pedido pero su respuesta se pierde, Sales libera el stock y olvida la clave. Leído en el código de `Pedidos.cs`; no se ha provocado.

### Fase 4 · `musa-online`, la copia de Vestra

Construida en `workspace/angular/musa-online`, solo en esta Mac. **Puerta cruzada el 30/12/2026:** el decisor revisó la tienda en su Mac y aprobó el diseño.

| Comprobación | Resultado |
|---|---|
| Las 24 piezas, con el nombre, el precio y el orden de Musa | Sí, en desarrollo y compilada, todas con su foto |
| Departamentos | Arte 11, Ediciones 6, Hogar 7 |
| Pruebas | 27 unitarias y 12 en el navegador contra Musa real |
| Accesibilidad (axe, WCAG 2.2 A y AA) | Sin fallos en 10 páginas, en claro y oscuro |
| Celular (360 px) | Nada se desborda en esas 10 páginas |
| Desde fuera, con el código de comprador | Entra a la tienda; español en `/` e inglés en `/en/` |
| Dependencias que llegan a la tienda | 0 vulnerabilidades (Vestra tenía 13). Quedan 24 avisos en las herramientas de compilación |
| Defectos medidos en Vestra | No se copiaron: ver su `ARCHITECTURE.md` |

**Las 24 imágenes** se generaron con Gemini y combinan entre sí; se comprobó una por una que corresponden a su pieza. Miden 864 × 1 152 px, menos de lo pedido: se ven bien, pero no admiten ampliarse.

**Límites.** No se ha probado con un lector de pantalla ni en otro navegador que Chrome.

### Fase 5 · El formulario de compra y el seguimiento (`musa-online`)

Se adelantó a la puerta de la fase 4, por decisión del decisor (30/12/2026): no depende de las imágenes.

| Comprobación | Resultado |
|---|---|
| Compra completa en el navegador, contra Musa real | De la pieza al pedido, en español. En inglés, desde fuera y con el código de comprador |
| El operador avanza el pedido | La página abierta del comprador lo muestra sola, en unos 10 segundos |
| Doble clic | Una petición, un pedido y una unidad |
| Se corta la red después de comprar, y se recarga la página | Al reintentar, el mismo pedido |
| Alguien se lleva la única pieza | Se dice cuál, y no hay pedido |
| Cambia el precio | No hay pedido y se enseña el nuevo total |
| Falta un dato | Se dice en su campo, el foco va ahí y no se envía nada |
| Pedido ajeno | «No encontramos ese pedido» |
| Pruebas | 35 unitarias y 21 en el navegador; accesibilidad en claro y oscuro, y 360 px |
| Después de probar | 24 piezas con sus unidades; `datos.sh`, 16 de 16; colas de muertos en 0 |

**Encontrado al probar:** si se agotaba la única pieza de la bolsa al confirmar, la página decía que la bolsa estaba vacía y no el motivo. Corregido, con su prueba.

**Añadido al construir, por decidir:** un botón «Poner datos de ejemplo». La spec pide datos inventados, y así nadie tiene que escribir los suyos. Acorta la compra, y eso influye en O1: conviene decidir si se queda antes de la prueba con las tres personas.

### Fase 6 · La demostración en la nube

Ensayada el 31/12/2026 en la máquina real de Codespaces (2 núcleos, 8 GB), **en privado**, y después con el enlace abierto.

| Comprobación | Resultado |
|---|---|
| Desde una base sin colección | Las 24 piezas se crean solas al encender |
| O2 · 20 compradores nuevos | p95 de 1.165 ms (límite: 4.000) |
| O3 · dos compradores, una pieza única | 20 de 20 |
| O4 · el código de comprador no abre el panel | `puerta.sh`, 161 de 161 |
| Una compra con navegador, por un túnel privado | La portada, en 2,8 s; confirmar, en 0,8 s; el comprador ve el pago al marcarlo el operador |
| Memoria | Unos 2,5 GB disponibles después de todo lo anterior |
| Al terminar | 24 piezas con sus unidades; `datos.sh`, 16 de 16 |

**Encontrado al ensayar:** la máquina trae un Python recortado y la prueba de compras no arrancaba; además, el guion seguía adelante aunque fallara. Corregidos los dos.

**Con el enlace abierto,** el mismo día y con permiso del decisor: sin código, `401`; el de comprador no abre el panel; la portada tardó 2,1 s, y confirmar una compra, 2,2 s. GitHub enseña antes un aviso propio, en inglés.

**Pendiente:** **O1**, la prueba con tres personas.
