# Nueva intención · Todos los formularios con Signal Forms

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · [Lint](23-lint.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** estaciones 1 a 6 **firmadas** el 31/12/2026. **Construido** en la rama `features/signal-forms` de cada proyecto ([resultados](#resultados)).

## Estación 1 · Intención

**La petición, en palabras del cliente (31/12/2026):** «Hay que abrir la intención, vamos a hacer todos los formularios con signals forms.»

**Hipótesis verificable:** los 13 formularios de las dos aplicaciones usan Signal Forms, y quien opera o compra escribe, corrige y envía igual que hoy.

| | |
|---|---|
| Para qué | Una sola forma de manejar el estado en todo el código: señales, también en los formularios |
| Quién decide | Cristian Sifuentes |
| A quién le sirve | A quien lee o cambia el código. **Quien opera o compra no debe notar nada** |
| Dolor | Los formularios clásicos no son señales. Musa Web lo compensa con conversiones y con un `effect` en 7 pantallas para llenar los campos |

### Los formularios que hay

| Aplicación | Formularios | Hoy |
|---|---|---|
| Musa Web | **12**, en 11 archivos: país, sucursal, empleado, categoría, producto, cliente, tipo de cliente, precio, stock, pedido nuevo, despachar y cancelar | Reactivos (`FormGroup`, `FormControl`, `Validators`) |
| La tienda | **1**: los datos de quien compra | Señales escritas a mano, sin librería de formularios |

De los dos tipos clásicos de Angular, basados en plantillas y reactivos, solo se usan los reactivos. **Las búsquedas y los filtros no cuentan:** no guardan nada, y su estado es la dirección de la página.

### Lo que se comprobó antes de proponerlo

En la versión instalada, y con una prueba en una copia ya borrada.

| Hallazgo | Qué significa |
|---|---|
| Signal Forms es estable desde Angular 22.0, y experimental en la 21 | Musa Web puede usarlo ya. **La tienda está en la 21: antes hay que subirla a la 22** |
| **Si el envío falla y se devuelve como error del formulario, volver a pulsar no envía nada** hasta que se edite un campo. Se reprodujo: 1 envío en 2 intentos. Está reportado y abierto en Angular (#67882) | Rompería «reintentar es seguro» en los pedidos, que es crítico. Hay que tratar aparte los fallos que no son de un campo |
| Una lista desplegable devuelve texto, aunque el valor sea un número | Sucursal, cliente o país se identifican con números: hay que convertirlos, o se guardaría mal |
| El límite de largo pasa al campo, y el navegador deja de aceptar letras | Hoy se deja escribir y se explica el error. Se conserva lo de hoy |
| Añadir una línea al pedido no cuenta como cambio | Al salir no avisaría de que se pierde |
| Dos envíos a la vez hacen uno solo; un número vacío sigue siendo vacío; lo desactivado no se valida | Funciona como se necesita |

### Criterio de éxito

1. **13 de 13** formularios con Signal Forms, y ninguna importación de los clásicos. Una comprobación falla si vuelve una.
2. **Las transacciones siguen igual:** pasan las 45 y 30 pruebas en el navegador sin cambiar lo que comprueban, incluidas las de doble clic, corte de red, pieza agotada y salir sin guardar.
3. **Reintentar funciona** después de cada tipo de fallo, sin tener que editar nada.
4. **Los mismos mensajes, en el mismo campo**, comparados uno por uno.
5. Desaparecen los 7 `effect` que llenan formularios.

### Qué no es

- No cambia el diseño, los campos, las reglas ni los textos.
- No toca los filtros ni las búsquedas.
- No toca Musa, poke ni vestra.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| **Toca crear, cobrar y despachar pedidos**, y comprar en la tienda | Estación 6: del formulario más simple al más delicado, con todas las pruebas en cada paso |
| El reintento bloqueado de Angular | Estación 4, y una prueba para cada formulario que envía |
| Subir la tienda de versión puede traer cambios ajenos a los formularios | Estación 6: va antes, por separado y en su propio commit |
| Es una librería nueva: puede haber otros fallos sin descubrir | Se empieza por País. Si algo no se puede resolver bien, se para y se decide |

**Firmado por Cristian Sifuentes, 31/12/2026.** El cómo no se decide aquí: es la estación 4.

## Estaciones 2 y 3 · Descubrimiento y auditoría

**Prototipo, en una copia y contra Musa real:** se convirtieron País y Sucursal, y convivieron con los demás formularios clásicos.

| Prueba | Resultado |
|---|---|
| Toda la aplicación, con los dos formularios nuevos | 46 de 46: las 45 de siempre y una de reintento |
| Reintentar sin editar nada, tras una caída de Musa y tras un rechazo de un campo | Se envía otra vez |
| La tienda, subida a Angular 22 | 30 de 30, 35 unitarias, lint, fronteras y 302 textos. Primera carga: 389,9 kB (hoy 390,4) |

**Lo que el prototipo enseñó, y ya está resuelto en el diseño:**

| Tropiezo | Qué se hace |
|---|---|
| Lo que guardaba los rechazos había que declararlo en cada página; olvidarlo la dejaba en blanco | Es un servicio común: no hay nada que recordar |
| El foco iba al error un instante tarde y podía quitárselo a quien ya se había movido. Fallaba solo a veces | Se enfoca al momento. La prueba pasó 20 de 20 veces |
| Angular 22 no compila la tienda por una opción de TypeScript obsoleta | Se quita `baseUrl`, que no se usa |

**Criticidad**, de menos a más: maestros · precio y stock · despachar y cancelar un pedido · **crear un pedido** · **comprar en la tienda**.

## Estación 4 · Decisiones

### D52 · La tienda sube a Angular 22

Antes que los formularios y en su propio commit. Las dos aplicaciones quedan en la misma versión, y `httpResource`, que la tienda ya usa, deja de ser experimental.

### D53 · Todos los formularios con Signal Forms, y las piezas comunes una sola vez

- **Las reglas** (obligatorio, largo, correo, dinero…) son funciones en `shared/utils/rules.ts`, con los mensajes de hoy. No se usa el límite de Angular donde impediría escribir.
- **Los datos se llenan solos** cuando llega su fila, sin `effect`. Si la fila cambia mientras alguien escribe, no se pisa lo escrito, como hoy.
- **Lo que se elige en una lista viaja como texto en el formulario** y se convierte en número en un solo sitio: al enviar.
- **En la tienda,** el campo de texto propio se conecta directamente: ya tiene la forma que Signal Forms pide.

| Alternativa | En contra | ¿Se elige? |
|---|---|---|
| Quedarse con los reactivos | Funcionan, pero no son señales y necesitan conversiones | No: es lo que se pidió cambiar |
| `compatForm`, el puente oficial | Deja los dos sistemas mezclados, y tiene un fallo abierto con los números (angular#71633) | No |
| **Uno por uno, conviviendo** | Durante la obra hay dos maneras | **Sí**: al terminar se borran las clásicas |

### D54 · Lo que Musa rechaza no se le devuelve a Angular

Se guarda aparte: el mensaje se ve en su campo mientras el campo siga igual, y desaparece al editarlo. Así **reintentar siempre envía**, tras cualquier fallo.

Descartado: devolverlo como dice la guía de Angular. Bloquea el siguiente envío hasta editar algo (angular#67882). **Se revisa cuando** Angular lo corrija.

**Esto mejora un caso de hoy:** si Musa rechaza un campo, hay que cambiarlo para poder reenviar, aunque el motivo ya no exista. Dejará de hacer falta.

### Lo que se decide empeorar

Una librería más nueva y con menos recorrido que la clásica. Mientras dure la obra, Musa Web carga las dos.

## Estación 5 · Se acepta cuando

| # | Condición |
|---|---|
| G1 | 13 de 13 con Signal Forms. El lint falla si se importa `FormGroup`, `FormControl`, `ReactiveFormsModule` y demás. Se lo ve fallar |
| G2 | 45 y 30 pruebas en el navegador, sin cambiar lo que comprueban |
| G3 | **Una prueba nueva de reintento** para maestros, pedido nuevo, despachar y tienda: caída de Musa y rechazo de un campo, sin editar nada |
| G4 | Una prueba unitaria por regla, con los mismos casos y mensajes que las de hoy |
| G5 | 0 `effect` para llenar formularios |
| G6 | Una compra completa en lo compilado, en los dos idiomas y hasta la entrega |
| G7 | Primera carga, como mucho un 5 % más |

## Estación 6 · Orden de construcción

Cada paso es un commit y no se sigue sin todas las pruebas en verde.

1. **La tienda, a Angular 22.**
2. **Musa Web:** piezas comunes, País y Sucursal.
3. Empleado, categoría, cliente, tipo de cliente y producto.
4. Precio y stock.
5. Despachar y cancelar un pedido.
6. **Pedido nuevo**, el más complejo: líneas que se agregan y quitan, y campos que dependen del tipo de pedido.
7. **La tienda:** los datos de quien compra.
8. Borrar lo clásico, la regla del lint y la documentación.

**Dónde se pararía:** si en el paso 6 o en el 7 algo no puede quedar igual que hoy, se deja ese formulario como está y se decide.

**Firmado por Cristian Sifuentes, 31/12/2026.**

## Resultados

Comprobado el 31/12/2026, contra Musa real. Cada paso fue un commit con todas las pruebas en verde.

| # | Resultado |
|---|---|
| G1 | 13 de 13: 12 en Musa Web y 1 en la tienda. El lint falla en las dos si se importa `@angular/forms`; se vio fallar |
| G2 | Las 45 y 30 de antes pasan sin tocarlas. Con las nuevas son **55 y 32** |
| G3 | Reintentar sin editar nada, tras una caída y tras un rechazo: maestros, despachar, cancelar, pedido nuevo y tienda |
| G4 | Los mismos casos y mensajes. Unitarias: 85 y 35 (antes 73 y 35) |
| G5 | 0 `effect` para llenar formularios (eran 7) |
| G6 | En lo compilado y desde fuera: una compra en español hasta la entrega y otra en inglés, cancelada. Sin errores |
| G7 | Musa Web, 326,5 kB (antes 328,5). La tienda, 399,4 kB (antes 390,4; +2,3 %) |

Al terminar: 24 piezas con sus unidades, 16 de 16 tablas iguales y 0 mensajes muertos. La tienda está en Angular 22.3, como Musa Web.

**Cómo se cuidó lo delicado.** Antes de convertir el pedido nuevo y la compra, se escribieron pruebas de sus rincones y se corrieron contra el formulario **viejo**. En el pedido, 6 de 7 pasaron; la séptima falló donde hoy se bloquea el reintento. Después, las 7 tenían que pasar con el nuevo.

**Lo que esas pruebas atraparon:**

| Fallo | Causa |
|---|---|
| El foco iba al Cliente en vez de a la Sucursal | Tres errores compartían un mismo objeto, y Angular escribe en él a qué campo pertenece: todos apuntaban al último. No está en la guía |
| 13 pruebas pasaron con código que no compilaba | El servidor seguía con la versión anterior. Desde entonces se compila y se reinicia antes de cada prueba |

**Lo que cambia para quien opera:** si Musa rechaza un campo, el botón vuelve a enviar aunque no se cambie nada. Antes no hacía nada y no lo decía. Y un número a medio escribir, como «1e», ahora se explica como no válido.

Los tropiezos de Signal Forms quedan escritos en la `ARCHITECTURE.md` de Musa Web.
