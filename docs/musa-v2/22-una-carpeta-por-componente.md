# Nueva intención · Una carpeta por componente

[← Musa v2](README.md) · [Arquitectura por funcionalidades](21-feature-based.md) · [El HTML en su propio archivo](20-template-url.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** **firmada** el 31/12/2026 y **construida** en la rama `features/component-folders` de cada proyecto ([resultados](#resultados)). Va en una sola ficha porque es un cambio pequeño y mecánico.

## Estación 1 · Intención

**La petición, en palabras del cliente (31/12/2026):** «Se necesita que TODOS las agrupaciones de html, ts y html que pertenezcan al mismo conjunto se agrupen en carpetas, por ejemplo […] `src/app/shared/components/heart-button`. Necesitamos que Musa Web y Musa Online tengan ese grado de organización; sabremos que funcionó porque las apps siguen funcionando correctamente.»

**Hipótesis verificable:** los archivos de un componente están juntos y solos en una carpeta con su nombre, y las dos aplicaciones funcionan igual.

| | |
|---|---|
| Para qué | Abrir una carpeta y ver un componente entero, sin buscarlo entre los demás |
| Quién decide | Cristian Sifuentes |
| A quién le sirve | A quien lee o cambia el código. Quien compra u opera no nota nada |
| Referencia | poke: 30 de sus 31 componentes ya están así |

**Criterio de éxito:** 65 de 65 componentes en su carpeta, y todas las pruebas que ya existen pasan sin cambiar lo que comprueban.

**Qué no es:** no cambia nombres de archivos, diseño, textos ni lógica. No toca Musa, poke ni vestra.

## Estaciones 2 y 3 · Lo que hay hoy

| | poke | Musa Web | La tienda |
|---|---|---|---|
| Componentes en su propia carpeta | 30 de 31 | 0 de 33 | 0 de 32 |
| Archivos en la carpeta más llena | – | 15, en `shared/components` | 16, en `shared/components` |

Sin contar `app`, el componente raíz, que en los tres está suelto en `src/app`, como manda Angular.

**La tienda ya tenía esto en parte.** Sus piezas comunes, heredadas de Vestra, estaban en carpetas propias. Se perdieron al ordenar por funcionalidades (D47): aquel mapa las puso juntas, y no se señaló que era un paso atrás.

**Ensayo en una copia:** las dos compilan, pasan 73 y 35 pruebas unitarias y las fronteras. En lo compilado solo cambia cómo se reparten los archivos y los nombres internos. **No se corrieron las pruebas en el navegador:** se harán en los proyectos.

## Estación 4 · Decisión

### D50 · Un componente, una carpeta con su nombre

```
shared/components/
├── data-table/
│   ├── data-table.ts
│   ├── data-table.html
│   └── data-table.css
└── paginator/
    ├── paginator.ts
    ├── paginator.html
    └── paginator.css
```

- **Vale para todos:** páginas, piezas y lo de `core`. También los que solo tienen `.ts` y `.html`.
- **La carpeta lleva el nombre del componente**, y el archivo conserva el suyo: `product-card/product-card.component.ts` en la tienda.
- **Lo que no es un componente no cambia:** servicios, tipos, rutas y utilidades siguen como están, igual que en poke. Un solo archivo no necesita carpeta.
- **Un archivo con dos componentes se separa.** Hay uno: el formulario común de los maestros, en Musa Web.

Descartado: agrupar también cada servicio con su prueba. Son dos archivos seguidos en la lista, y poke no lo hace.

**Lo que se decide empeorar:** 65 carpetas más, y las importaciones ganan un nivel: `../order-page/order-page`.

## Estación 5 · Se acepta cuando

| # | Condición |
|---|---|
| C1 | 65 de 65, y `npm run boundaries` falla si un `.html` o un `.css` está fuera de la carpeta de su componente, o si comparte carpeta con otro. Se la ve fallar |
| C2 | 45 y 28 pruebas en el navegador, 73 y 35 unitarias |
| C3 | Las 51 direcciones y títulos, iguales que antes |
| C4 | Los 302 textos de la tienda, en su sitio |

## Estación 6 · Orden

Musa Web y después la tienda, un commit cada una. **Después de mover se reinicia `ng serve`** y se comprueba que sirve lo nuevo antes de creer una prueba.

**Firmado por Cristian Sifuentes, 31/12/2026.**

## Resultados

Comprobado el 31/12/2026, contra Musa real y con los servidores reiniciados.

| # | Resultado |
|---|---|
| C1 | 65 de 65: 33 en Musa Web y 32 en la tienda. La regla se vio fallar en las dos, con un `.html` suelto y con un archivo ajeno en la carpeta |
| C2 | 45 y 28 en el navegador, 73 y 35 unitarias. No se modificó ninguna prueba |
| C3 | 30 y 21 direcciones, con sus títulos, iguales |
| C4 | 302 de 302 |

En lo compilado y desde fuera: una compra en español llevada hasta la entrega y otra en inglés, cancelada. Sin errores.
