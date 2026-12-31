# Nueva intención · Todos los formularios con Signal Forms

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · [Lint](23-lint.md) · Plan FDE v8, estación 1

**Estado:** estación 1 **propuesta**, sin firmar. No se ha cambiado código.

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

**Pendiente de la firma de Cristian Sifuentes.** El cómo no se decide aquí: es la estación 4.
