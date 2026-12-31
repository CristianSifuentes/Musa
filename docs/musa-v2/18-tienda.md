# Nueva intención · Musa como tienda en línea

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La demostración en la nube](17-tunel.md) · Plan FDE v8, estaciones 1 a 3

**Estado:** estaciones 1 y 2 **firmadas** el 30/12/2026. Estación 3, auditoría **por confirmar**. Todavía no hay diseño ni código.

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

**Por confirmar.** Qué hace el visitante en cada paso, qué se le pide a Musa y qué falta. Comprobado el 30/12/2026 leyendo el código y con lecturas al gateway; no se escribió nada.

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
