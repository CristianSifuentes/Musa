# Nueva intención · El HTML en su propio archivo

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · [Un solo diseño](19-un-solo-diseno.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** estaciones 1 a 6 **firmadas** el 31/12/2026. **Construido** en la rama `features/template-url` de cada proyecto ([resultados](#resultados)).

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

**Firmado por Cristian Sifuentes, 31/12/2026**, con los estilos de Musa Web también en su propio archivo `.css`.

## Estaciones 2 y 3 · Descubrimiento y auditoría

Se convirtió una copia de cada proyecto y se comparó lo compilado antes y después, en la misma carpeta. Compilar dos veces lo mismo da 0 diferencias, así que la comparación es fiable; en carpetas distintas no lo es, porque el compilador elige nombres internos según la ruta.

| | Musa Web | La tienda |
|---|---|---|
| Archivos nuevos | 33 `.html` y 19 `.css` | 33 `.html` |
| Archivos compilados iguales, sin contar los nombres internos | 64 de 69 | **115 de 116** |
| Lo que cambia | En 3, un espacio al final de un texto, que el navegador no pinta. En 2, cinco clases de Tailwind y su variable, que nadie usaba | La dirección de la letra que Google entrega en cada compilación. No es por este cambio |
| Pruebas unitarias en la copia | 73 de 73 | 35 de 35 |
| Textos | – | 302 de 302 traducciones, iguales |

Las cinco clases sobraban porque Tailwind leía los estilos escritos dentro del `.ts` y los tomaba por clases.

**Faltan por ensayar** las pruebas en el navegador: 45 y 21.

## Estación 4 · Decisiones

### D46 · Cada componente, en sus propios archivos

El HTML va en un `.html` junto a su `.ts` y con el mismo nombre. En Musa Web, los estilos van igual, en un `.css`. Si un `.ts` tiene dos componentes, cada `.html` lleva el nombre de su componente.

| Alternativa | En contra | ¿Se elige? |
|---|---|---|
| Solo los componentes grandes | Dos formas de hacer lo mismo en un proyecto | No: se pidió en su totalidad |
| Dividir de paso los componentes grandes | Mezcla dos cambios, y ya no se podría comparar lo compilado | No, es otra intención |
| **Todos, con una herramienta** | Los componentes de pocas líneas pasan a tener dos o tres archivos | **Sí** |

**Cambia D36:** la tienda deja de compartir con vestra esta parte de su arquitectura. Copiar un componente de una a otra ya no será directo. **Se revisa cuando** Angular recomiende otra cosa.

### Lo que se decide empeorar

Más archivos: 52 en Musa Web y 33 en la tienda. Para entender un componente pequeño habrá que abrir dos o tres.

## Estación 5 · Spec

| # | Se acepta cuando |
|---|---|
| P1 | 66 de 66 componentes con `templateUrl`, y ningún `styles` dentro de un `.ts` |
| P2 | Una comprobación en el CI de cada proyecto falla si aparece un `template` o un `styles` dentro. Se la ve fallar |
| P3 | La comprobación de fronteras de Musa Web también lee los `.html`. Se la ve fallar con una dirección absoluta en uno |
| P4 | Lo compilado, igual que en el ensayo |
| P5 | 45 y 21 pruebas en el navegador, 73 y 35 unitarias, sin modificarlas |
| P6 | 302 de 302 textos en español |

## Estación 6 · Orden de construcción

1. Musa Web, en su propia rama: convertir, ampliar las comprobaciones, comparar y probar.
2. La tienda, igual.
3. Documentar en la `ARCHITECTURE.md` de cada una.

Cada proyecto es un solo commit: si algo sale mal, se deshace entero. La herramienta se usa una vez y no se guarda en los proyectos.

**Firmado por Cristian Sifuentes, 31/12/2026.**

## Resultados

Comprobado el 31/12/2026.

| # | Resultado |
|---|---|
| P1 | 66 de 66 componentes con `templateUrl`: 33 y 33. Ningún `styles` dentro de un `.ts` |
| P2 | `npm run boundaries` en Musa Web y `npm run templates` en la tienda, las dos en su CI. Vistas fallar |
| P3 | Una dirección absoluta escrita en un `.html` hace fallar las fronteras |
| P4 | Musa Web, como en el ensayo: 64 de 69 iguales, y las diferencias ya explicadas. La tienda, **116 de 116**, sin contar los nombres internos, la huella del archivo de traducciones ni la dirección de la letra de Google |
| P5 | 45 y 21 en el navegador, 73 y 35 unitarias. **No se modificó ninguna prueba** |
| P6 | 302 de 302 |

El mayor archivo de lógica, `order-form-page.ts`, pasa de 658 líneas a 313.
