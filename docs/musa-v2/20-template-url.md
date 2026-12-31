# Nueva intención · El HTML en su propio archivo

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · [Un solo diseño](19-un-solo-diseno.md) · Plan FDE v8, estación 1

**Estado:** estación 1 **propuesta**, sin firmar. No se ha cambiado código.

## Estación 1 · Intención

**La petición, en palabras del cliente (31/12/2026):** «Necesitamos poder hacer que Musa Web, la tienda funcionen en su totalidad con templateUrl.»

**Hipótesis verificable:** todos los componentes de las dos aplicaciones leen su HTML de un archivo `.html`, y quien las usa no nota ningún cambio.

| | |
|---|---|
| Para qué | Que el HTML se lea y se edite por separado de la lógica, como ya se hace en poke |
| Quién decide | Cristian Sifuentes |
| A quién le sirve | A quien lee o cambia el código. **Quien compra u opera no debe notar nada** |
| Dolor | HTML, estilos y lógica conviven en un mismo archivo; el mayor pasa de 600 líneas |

### Lo que hay hoy

Comprobado el 31/12/2026, solo leyendo.

| | Musa Web | La tienda |
|---|---|---|
| Componentes con el HTML dentro | 33 de 33 | 33 de 33 |
| Líneas de HTML | Unas 1.500 | Unas 1.400 |
| Con más de 100 líneas de HTML | 3 | 3 |
| Componentes que también llevan sus estilos dentro | 18 archivos | Ninguno: usa Tailwind |

### Criterio de éxito

1. **66 de 66** componentes usan `templateUrl`, y una comprobación falla si aparece uno con el HTML dentro.
2. **La aplicación compilada es la misma que antes.** Si algo cambia en lo compilado, se explica qué y por qué.
3. Pasan **todas** las pruebas que ya existen, sin modificarlas.
4. La tienda conserva todos sus textos en español e inglés.

### Qué no es

- No cambia el diseño, los textos ni lo que hace cada pantalla.
- No divide componentes grandes ni reescribe su lógica.
- No toca Musa, vestra ni poke.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| La comprobación de fronteras de Musa Web solo lee archivos `.ts`: con el HTML fuera, dejaría de ver una dirección absoluta escrita en una pantalla | Estación 4 |
| Las traducciones de la tienda se extraen del HTML: mover un texto podría perder el suyo | Estación 4 |
| La tienda nació como copia de vestra con su misma arquitectura (D36), y dejaría de coincidir en esto | Estación 4: se anota como cambio a D36 |
| Son más de 60 archivos: revisarlos a mano invita a descuidos | Estación 6: se hace con una herramienta y se compara lo compilado |

**Pendiente de la firma de Cristian Sifuentes**, y de una decisión: si los estilos que hoy van dentro del `.ts` en Musa Web pasan también a su propio archivo `.css`. Se propone que sí.
