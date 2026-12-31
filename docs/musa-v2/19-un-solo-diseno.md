# Nueva intención · Un solo diseño para la tienda y Musa Web

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · Plan FDE v8, estaciones 1 y 2

**Estado:** estación 1 **firmada** el 30/12/2026; estación 2 **propuesta**. No se ha cambiado código.

## Estación 1 · Intención

**La petición, en palabras del cliente (30/12/2026):** «Quiero que musa-web tenga TODO los estilos de musa-online, quiero que sea transparente para el usuario, quiero que al ver las dos aplicaciones se vea homogénea. Sé experto en diseño web, UX/UI y crea algo impresionante.»

**Hipótesis verificable:** quien ve la tienda y después Musa Web cree que son partes del mismo producto, y quien opera trabaja igual de rápido que hoy.

| | |
|---|---|
| Para qué | Que la demostración del perfil de FDE se vea como un solo producto, de la compra a la entrega |
| Quién decide | Cristian Sifuentes |
| Quién lo usa | Quien opera Musa Web, y quien ve la demostración |
| Dolor | Hoy parecen de dos empresas distintas |
| De dónde sale el diseño | De `musa-online`, ya aprobado. Musa Web se adapta a la tienda, no al revés |

### Lo que se ve hoy

Comprobado el 30/12/2026 en el código y en seis pantallas de Musa Web.

| | La tienda | Musa Web |
|---|---|---|
| Color | Blanco y negro | Verde sobre gris verdoso |
| Letra | Inter, con títulos grandes y ligeros | La del sistema, con títulos pequeños y gruesos |
| Forma | Esquinas rectas | Esquinas redondeadas |
| Botones | Rectos, en mayúsculas; se invierten al pasar el cursor | Redondeados, verdes |
| Campos | Una línea inferior | Una caja |
| Marca | MUSA, centrada y amplia | «Musa», pequeña, a la izquierda |
| Fotos | En casi todas las páginas | Ninguna, tampoco de las 24 piezas |
| Inicio | Portada | Una lista de enlaces |

### Criterio de éxito

1. **El decisor ve las dos, una junto a la otra, y aprueba** que parecen el mismo producto, en tema claro y oscuro.
2. **Todas las pantallas** de Musa Web usan los colores, la letra, las formas y los controles de la tienda. No queda ninguna con el estilo anterior.
3. **Nada deja de funcionar:** pasan las pruebas en el navegador que ya existen, incluida la de accesibilidad.
4. **Operar no cuesta más:** las tareas de siempre no necesitan más clics, y en una pantalla de 1440 × 900 la lista de pedidos enseña al menos 10 filas.

### Qué no es

- No une las dos aplicaciones ni sus permisos: un comprador sigue sin poder entrar a Musa Web (D36 a D40).
- No cambia Musa, sus datos ni sus reglas.
- No cambia el diseño de la tienda.
- No agrega funciones de negocio.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| El diseño de la tienda es amplio, y un panel necesita ver muchos datos. Copiarlo sin adaptarlo haría más lento el trabajo | Estación 4 |
| En blanco y negro, los estados de un pedido y las acciones peligrosas se distinguen menos | Estación 4 |
| Los campos de una sola línea se reconocen peor en formularios largos | Estación 4 |
| Si cada aplicación guarda su copia de los estilos, con el tiempo volverán a separarse | Estación 6 |
| Solo 24 productos tienen foto | Estación 4 |

**Firmado por Cristian Sifuentes, 30/12/2026.** El cómo no se decide aquí: es la estación 4.

## Estación 2 · Descubrimiento

**«Transparente»** significa que al pasar de una aplicación a la otra no se note el cambio. Lo propuso el equipo y el decisor lo aceptó con su firma.

### Lo que hay hoy

Comprobado el 30/12/2026, solo leyendo.

| # | Hallazgo | Por qué importa |
|---|---|---|
| U1 | Los colores y las formas de Musa Web salen de un solo archivo; además, 15 componentes tienen estilos propios | Buena parte del cambio se hace en un sitio, pero hay que revisar los 15 |
| U2 | La tienda usa Tailwind 4 y Angular 21; Musa Web, CSS propio y Angular 22 | Los componentes de la tienda no se pueden copiar sin adaptarlos |
| U3 | En 1440 × 900 hoy caben 12 pedidos completos, 14 productos y 16 clientes | El criterio pide al menos 10 pedidos: el título puede crecer, pero poco |
| U4 | La lista de pedidos no dice qué productos lleva cada uno; el detalle, sí | La foto puede ir en el detalle. En la lista exigiría una consulta más por fila o cambiar Musa |
| U5 | Las fotos están en `musa-online` y se nombran con el código del producto | Musa Web puede enseñarlas en productos y en el detalle, si tiene acceso a ellas |
| U6 | Musa ya cuenta los pedidos por estado | El inicio puede decir qué hay que atender sin cambiar Musa |
| U7 | **Fuera de la Mac, cada código abre una sola aplicación en la misma dirección** (D37): con el de operador siempre se ve Musa Web | Un enlace a la tienda funcionaría en la Mac, pero no en la demostración en la nube |
| U8 | Cada aplicación recuerda el tema claro u oscuro por su cuenta | Al pasar de una a otra podría cambiar el tema, y se notaría |
| U9 | La tienda carga su letra desde Google Fonts | Musa Web necesita la misma, y sin conexión se vería otra |
| U10 | Hay 8.148 pedidos por cobrar y 3.208 por despachar, muchos más de los que alguien atendería a mano | Enseñar el total en el inicio no ayuda: conviene mostrar los más recientes |

### Requisitos

| # | Requisito | Prioridad |
|---|---|---|
| RU1 | Los mismos colores, letra, formas, botones, campos y marca en todas las pantallas, en claro y oscuro | Imprescindible |
| RU2 | Los estados y las acciones peligrosas se distinguen sin depender solo del color | Imprescindible |
| RU3 | Las tablas y los formularios conservan su densidad y sus pasos | Imprescindible |
| RU4 | Un inicio con las obras y lo que hay que atender | Importante |
| RU5 | La foto de la pieza, en productos y en el detalle del pedido. Quien no tiene foto se ve cuidado, no roto | Importante |
| RU6 | El detalle del pedido enseña el mismo avance que ve el comprador | Importante |
| RU7 | Un enlace de Musa Web a la tienda, solo donde funciona | Deseable |

### Lo que no se sabe

- Si las dos juntas convencen: lo decide el decisor al verlas.
- Si quien opera a diario lo nota más lento: hoy no hay más operador que el decisor.

**Pendiente de la confirmación de Cristian Sifuentes.**
