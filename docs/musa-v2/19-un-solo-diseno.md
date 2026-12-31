# Nueva intención · Un solo diseño para la tienda y Musa Web

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** estaciones 1 a 4 **firmadas** el 30/12/2026, con la maqueta aprobada. **Construido y aprobado por el decisor** el 31/12/2026 ([resultados](#resultados)).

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
- No cambia Musa, sus datos ni sus reglas. *Cambió el 31/12/2026: ver [el inicio](#el-inicio-solo-con-pedidos-de-la-colección).*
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

**Confirmada por Cristian Sifuentes, 30/12/2026.**

## Estación 3 · Auditoría

Qué hace quien opera, cuánto le cuesta hoy y qué cambia. Leído en el código el 30/12/2026.

| Tarea | Pasos hoy | Con el diseño nuevo | Criticidad |
|---|---|---|---|
| Saber qué hay que atender | Pedidos → filtrar por estado | Está en el inicio | Importante |
| Cobrar un pedido | Pedidos → Ver → Marcar como pagado | Igual, o un paso desde el inicio | **Crítica** |
| Despachar un pedido | Pedidos → Ver → guía → Despachar | Igual | **Crítica** |
| Cancelar un pedido | Pedidos → Ver → Cancelar | Igual | **Crítica** |
| Crear un pedido | Un formulario, con la revisión al final | Los mismos campos; el resumen acompaña al lado | **Crítica** |
| Buscar o editar un producto | Productos → buscar → Editar | Igual, y se reconoce por su foto | Importante |
| Llevar clientes, categorías, sucursales, empleados, países y tipos | Una lista y un formulario comunes | Igual | Importante |

Cobrar, despachar, completar, cancelar y retirar piden confirmación hoy, y la seguirán pidiendo. La maqueta solo la enseña al cancelar.

**Dónde está el trabajo.** La lista, el formulario y el campo comunes cubren la mayoría de las pantallas. Las que piden diseño propio son el inicio, el detalle del pedido, el pedido nuevo y la edición de un producto.

**Escalón:** ningún paso necesita inteligencia artificial.

## Estación 4 · Tamaño justo y decisiones

**Maqueta:** `musa-web/design/maqueta.html`. Tiene inicio, pedidos, detalle, pedido nuevo y productos, en claro y oscuro. Usa datos inventados y no llama a Musa.

| Comprobado en la maqueta | Resultado |
|---|---|
| Pedidos completos en 1440 × 900 | 11 (el criterio pide 10; hoy son 12) |
| Productos completos en 1440 × 900 | 10, con foto (hoy son 14, sin foto) |
| Accesibilidad automática (axe, WCAG 2.2 AA) | Sin fallos en las cinco pantallas, en claro y oscuro |
| Celular, 390 px | Sin desborde |

### D41 · Musa Web usa la misma hoja de estilos que la tienda, no una parecida

| Alternativa | En contra | ¿Se elige? |
|---|---|---|
| Cambiar a mano los colores y las formas de Musa Web | En un mes ya no son iguales | No |
| Una librería compartida entre las dos | Un tercer proyecto que publicar y versionar, para dos aplicaciones | No |
| **Tailwind en Musa Web y una copia exacta de la hoja de la tienda, con una comprobación que falla si se separan** | Hay que copiarla al cambiarla | **Sí** |

Lo propio del panel (tablas, estados y filtros) va en otro archivo y solo usa los valores de la tienda. **Se revisa cuando** haya una tercera aplicación.

### D42 · La misma identidad, más compacta

Los títulos grandes se quedan en el inicio. Las listas conservan filas de 44 px, y de 52 px donde hay foto. En los formularios, el nombre del campo siempre está visible y su línea es más oscura que en la tienda: se escribe mucho, y tiene que encontrarse rápido.

### D43 · Cada estado tiene su símbolo y su palabra

Un círculo que se llena: vacío es Creado, medio es Pagado, casi lleno es Despachado y lleno es Completado. Cancelado lleva una cruz y Fallido un triángulo. El rojo se reserva para fallos, errores y cancelar un pedido.

### D44 · Las fotos se copian de `musa-online`, por código de producto

Son las mismas 24, alrededor de 1 MB. Quien no tiene foto enseña el principio de su código. En el inicio, saber qué piezas lleva cada pedido cuesta hasta 8 lecturas más; en la lista de pedidos no se hace (U4). Descartado: pedirlas a la tienda, porque en la nube Musa Web no puede leerla (U7). **Se revisa cuando** las fotos se guarden en Musa.

### D45 · Un enlace a la tienda, solo en la Mac

Se abre en otra pestaña, y en la nube no aparece (U7). El tema de ambas empieza siendo el de la computadora. Si alguien lo cambia a mano en una, la otra no se entera: se acepta, porque unirlas pediría tocar la tienda.

### Lo que se decide empeorar

Se ve un pedido menos por pantalla y cuatro productos menos. Musa Web gana una herramienta de construcción, Tailwind, y sus fotos ocupan espacio dos veces.

### Costo

Cero en dinero.

**D41 a D45 y la maqueta, firmadas por Cristian Sifuentes el 30/12/2026.**

## Estación 5 · Spec de una página

**Objetivo:** Musa Web se ve como la tienda y se usa como hoy.

| # | Se acepta cuando |
|---|---|
| S1 | Las 39 pruebas en el navegador y las 64 unitarias pasan. Si una cambia, se dice por qué |
| S2 | Ninguna pantalla usa los colores, las esquinas ni la letra anteriores |
| S3 | En 1440 × 900 se ven al menos 10 pedidos completos |
| S4 | Axe no encuentra fallos en ninguna página, en claro y oscuro |
| S5 | Nada se sale de la pantalla en 360 px |
| S6 | La copia de la hoja y de las fotos es idéntica a la tienda, y una comprobación falla si deja de serlo |
| S7 | Fuera de la Mac no aparece el enlace a la tienda |

**Si algo falla:** sin conexión, la letra es la del sistema. Si no se puede leer un pedido del inicio, su fila sale sin las piezas. Un producto sin foto enseña el principio de su código.

## Estación 6 · Arquitectura

| Pieza | Dónde, en `musa-web` |
|---|---|
| Hoja de la tienda, copia exacta | `src/styles/shop.css` |
| Lo propio del panel | `src/styles/panel.css`, solo con los valores de la tienda |
| Fotos y la lista de cuáles hay | `public/pieces`, `src/app/core/photos.ts` |
| Copiar y comprobar | `tools/shop-sync.mjs`: `npm run shop:sync` y `npm run shop:check` |

En el CI la tienda no está, porque es otro repositorio privado. Allí la comprobación solo detecta que alguien editó la copia a mano; que las dos coincidan se comprueba en la Mac.

**Orden de construcción:** 1) la hoja y lo común: cabecera, listas, formularios, avisos y diálogo; 2) pedidos y productos; 3) el inicio; 4) pruebas y comparación con la tienda.

## Resultados

Comprobado el 30/12/2026 contra Musa real, en la rama `features/un-solo-diseno` de `musa-web`.

| # | Resultado |
|---|---|
| S1 | 45 pruebas en el navegador (39 de antes y 6 nuevas) y 73 unitarias (eran 64) |
| S2 | Las medidas de la letra, los colores, los botones y los enlaces del inicio son idénticas en las dos aplicaciones. No queda ningún color anterior en el código |
| S3 | 11 o 12 pedidos completos, según el tema |
| S4 | Axe sin fallos en 19 páginas, en claro y oscuro, y con errores, diálogo y avisos a la vista |
| S5 | Sin desborde en 360 px en las páginas que se prueban |
| S6 | La comprobación falla si la copia se edita a mano y si la tienda cambia; se vio fallar en los dos casos |
| S7 | Probado con una prueba unitaria, no en la nube |

Compilada y desde fuera, con el código de operador: el inicio, sus fotos y sus pedidos cargan sin errores.

**Dos pruebas de antes cambiaron.** El botón del tema es ahora un icono que se llama siempre igual y dice si está activado. Y el contraste se mide con las animaciones terminadas, porque a media transición daba un color que nadie llega a leer.

**Dos diferencias con la maqueta.** En «Nuevo pedido», las piezas se quedan junto al buscador y el recuadro lateral las resume: en el celular, si no, aparecerían lejos de donde se eligen. Y el inicio solo dice «lo último que se compró» cuando esa pieza tiene foto.

**Límites.** No lo ha usado otra persona ni se ha probado con un lector de pantalla. Quien opera ve en el inicio solo los pedidos con alguna de las 24 piezas; los demás están en Pedidos.

### El inicio, solo con pedidos de la colección

El decisor lo pidió el 31/12/2026: los pedidos de pruebas anteriores, como «Idempotencia» o «Carga 123033887», se verían mal en una demostración.

La lista de pedidos de Musa no dice qué productos lleva cada uno, y revisarlos uno por uno desde el navegador serían miles de lecturas. Se añadió a esa lista **un filtro opcional por producto** (`productId`, repetible). Es la única excepción a «no cambia Musa»: solo lee, y sin él la lista responde como antes. No se borró ningún pedido.

Antes del cambio, pedir un producto inexistente devolvía los 16.478 pedidos; ahora, ninguno.
