# Nueva intención · Arquitectura por funcionalidades en Musa Web y la tienda

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · [El HTML en su propio archivo](20-template-url.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** estaciones 1 a 6 **firmadas** el 31/12/2026. **Construido** en la rama `features/feature-based` de cada proyecto ([resultados](#resultados)).

## Estación 1 · Intención

**La petición, en palabras del cliente (31/12/2026):** «Se necesita que la tienda online y musa-web tengan la arquitectura basada en funcionalidades (feature-based) […] y analiza el proyecto poke. Es para quien opera Musa Web y Musa Online; la aplicación seguirá haciendo transacciones de forma normal.»

**Hipótesis verificable:** todo lo de una funcionalidad se encuentra en su carpeta, ninguna depende de otra, y quien compra u opera sigue trabajando sin notar el cambio.

| | |
|---|---|
| Para qué | Encontrar y cambiar una funcionalidad sin tocar las demás |
| Quién decide | Cristian Sifuentes |
| Quién no debe notarlo | Quien opera Musa Web y quien compra en la tienda |
| Dolor | Las dos ya agrupan pantallas por funcionalidad, pero cada una a su manera, y las rutas de todas están en un solo archivo |

### El modelo que se pide

`core/` (lo que existe una sola vez), `shared/` (piezas visuales sin lógica de negocio) y `features/`, con esto dentro de cada una: `pages/`, `components/`, `services/`, `models/` y sus propias rutas, cargadas con `loadChildren`.

### Lo que hay hoy

Medido el 31/12/2026, sin contar las pruebas. De poke se miró lo que está en GitHub (`a3b3249`).

| Regla | poke | Musa Web | La tienda |
|---|---|---|---|
| Carpeta por funcionalidad | Sí, pero se llama `pages/` | Sí: 5 | Sí: 10 |
| Una no importa a otra | **Se cumple** | **Se cumple**, y se comprueba | 2 incumplimientos: `home` y `department` usan `listing` |
| Cada una con sus rutas y `loadChildren` | **Se cumple** | No: un archivo de rutas para todas | No: un archivo de rutas para todas |
| `pages/` y `components/` separados | Los componentes, sí | No: todo junto | Las páginas, sí; los componentes, casi nunca |
| `shared/` sin lógica de negocio | 2 piezas la tienen | 8 importaciones de `core` | 6 importaciones de `core`: favoritos, bolsa, catálogo e idioma |
| Piezas en `shared/` que usa una sola funcionalidad | – | Pocas | 7 de 14 |
| Fuera del modelo | – | Una capa `api/` con todo el acceso a Musa | Una carpeta `layouts/` con la cabecera y el pie |

**poke no es la misma arquitectura.** Usa módulos de Angular (`NgModule`) a propósito, para enseñarlos; el modelo pedido usa componentes independientes, como ya hacen las dos aplicaciones. De poke se toma el aislamiento, la carga diferida por funcionalidad y la cabecera dentro de `core/`; no los módulos.

### Criterio de éxito

1. **Las dos aplicaciones siguen el mismo modelo**, y cada funcionalidad tiene sus rutas y se carga con `loadChildren`.
2. **0 importaciones entre funcionalidades**, y `shared/` sin lógica de negocio. Una comprobación en el CI de las dos falla si se rompe.
3. **Las transacciones siguen igual:** pasan las pruebas en el navegador que ya existen (45 y 21), con compras, pagos, despachos y cancelaciones reales contra Musa. No se cambia lo que comprueban.
4. **Las direcciones no cambian:** los enlaces guardados, también los de seguimiento de un pedido, siguen abriendo.
5. La primera carga no pesa más de un 5 % que hoy.

### Qué no es

- No cambia el diseño, los textos ni lo que hace cada pantalla.
- No agrega cuentas de usuario: `auth` aparece en el modelo solo como ejemplo.
- No toca Musa, poke ni vestra.

### Riesgos que se nombran desde el primer día

| Riesgo | Dónde se resuelve |
|---|---|
| **Dos reglas del modelo chocan aquí.** Pide que cada funcionalidad guarde sus llamadas a Musa, pero el inicio, los pedidos y el catálogo usan los mismos productos. Metidas en una, las otras tendrían que importarla | Estación 4. El modelo da la salida: lo compartido va a `core/` |
| Mover un servicio puede crear dos copias suyas y, por ejemplo, dos bolsas de compra distintas | Estación 4 y prueba de la compra |
| Es un cambio grande y mecánico, igual que el anterior | Estación 6: por partes, y comparando |
| La tienda se separa más de vestra (D36) | Estación 4: se anota |

**Firmado por Cristian Sifuentes, 31/12/2026.** El cómo no se decide aquí: es la estación 4.

## Estaciones 2 y 3 · Descubrimiento y auditoría

Se siguió, clase por clase, quién usa qué. Leído el 31/12/2026.

| # | Hallazgo | Consecuencia |
|---|---|---|
| F1 | De los 7 maestros de Musa Web, **3 los usa una sola funcionalidad** (categorías, clientes y tipos de cliente). Productos, sucursales, empleados y países los usan varias | Los primeros se van con la suya; los otros, a `core/` |
| F2 | En la tienda, **todo lo de comprar** (validar, enviar, no duplicar) lo usa solo `checkout`; el seguimiento, solo `order` | Salen de `core/` a su funcionalidad |
| F3 | La bolsa, los favoritos, lo visto y el catálogo los usan entre 2 y 9 funcionalidades y la cabecera | Se quedan en `core/`: una sola copia, una sola bolsa |
| F4 | **6 componentes llaman a servicios por su cuenta:** 3 en Musa Web (fila de pedido, precio y stock) y 3 en la tienda (tarjeta de pieza, corazón y tarjeta de favorito) | El modelo pide que solo reciban y emitan. Es lo único que cambia lógica |
| F5 | La lista y el formulario comunes de los maestros navegan, preguntan y avisan, y los usan 3 funcionalidades | No caben en `shared/` ni en una sola: van a `core/` |
| F6 | En la tienda, `/art`, `/art/items` y `/art/artists` son de tres funcionalidades distintas y empiezan igual | El orden de las rutas importa: de la más larga a la más corta |

**Criticidad:** comprar, cobrar, despachar y cancelar son críticas. Ninguna cambia de lógica: sus archivos solo se mueven.

**Escalón:** ningún paso necesita inteligencia artificial.

## Estación 4 · Decisiones

### D47 · El mismo árbol en las dos aplicaciones

```
src/app/
├── core/          una sola vez en toda la aplicación
│   ├── layout/        cabecera, pie, avisos
│   ├── services/      datos y estado que usan varias
│   ├── models/        sus tipos
│   ├── guards/  interceptors/  utils/   donde los hay
├── shared/        piezas sin servicios: components/  pipes/  utils/
├── features/<nombre>/
│   ├── pages/         se conectan a los servicios
│   ├── components/    solo reciben y emiten
│   ├── services/      si los usa solo ella
│   ├── models/
│   └── <nombre>.routes.ts
└── app.routes.ts      una línea por dirección, con loadChildren
```

- Solo se crean las carpetas que tienen algo.
- Cada archivo conserva su nombre: `order-page.ts` en Musa Web y `order-page.component.ts` en la tienda. Cambiarlos sería otro cambio, y no ayuda a este.
- Desaparecen `api/` en Musa Web, y `layouts/` y los `index.ts` de paso en la tienda.

### D48 · Quién puede importar a quién

| Carpeta | Puede importar | No puede |
|---|---|---|
| `features/x` | `core`, `shared` y lo suyo | Otra funcionalidad |
| `core` | `shared` | Una funcionalidad |
| `shared` | Nada de fuera, salvo **tipos** de `core/models` | Servicios |
| `components/` de una funcionalidad | Lo mismo que ella | Pedir servicios o llamar a Musa |

Un dato que usa una sola funcionalidad vive en ella; en cuanto lo necesita otra, sube a `core/`. **Se revisa cuando** `core/services` crezca tanto que cueste encontrar algo.

Descartado: que cada funcionalidad tenga su copia de los productos (habría dos verdades sobre el stock), y permitir que una importe a otra (es justo lo que se quiere evitar).

### D49 · Seis componentes dejan de llamar a servicios

La página les da los datos y atiende lo que piden. Por ejemplo, la tarjeta de una pieza ya no agrega a la bolsa: avisa, y la página la agrega.

### Lo que se decide empeorar

- Entrar por primera vez a una sección de Musa Web con varias pantallas pide un archivo pequeño más.
- La página que enseña piezas tiene que atender el corazón y «Agregar a la bolsa»: 9 sitios en la tienda donde antes no había que hacer nada.
- La tienda se separa más de Vestra (D36): copiar una página de allí exigirá recolocarla.

## Estación 5 · Spec: dónde queda cada cosa

### Musa Web

| Hoy | Queda en |
|---|---|
| `features/home`: inicio y fila de pedido | `features/home/pages` y `components` |
| `features/home/not-found-page` | `features/not-found/pages` |
| `features/sales`: 3 páginas; reglas del pedido; `OrdersApi` | `features/sales/pages`, `models` y `services` |
| `features/catalog`: 4 páginas; precio y stock; categorías | `features/catalog/pages`, `components`, `models` y `services` |
| `features/customers`: 4 páginas; clientes y tipos | `features/customers/pages`, `models` y `services` |
| `features/organization`: 6 páginas | `features/organization/pages` y `models` |
| `api/`: productos, sucursales, empleados, países, nombres de clientes y su base | `core/services` y `core/models` |
| `shared/master`: lista y formulario comunes | `core/master` |
| `shared/form/unsaved-changes` | `core/guards` |
| `core/http/retry-reads` | `core/interceptors` |
| Cabecera, hoy en `app.html`; avisos y diálogo | `core/layout`; lo que guardan, en `core/services` |
| `shared/list`, `shared/form` y lo que solo da texto en `shared/master` | `shared/components` y `shared/utils` |

### La tienda

| Hoy | Queda en |
|---|---|
| Las 10 funcionalidades | Igual, con sus rutas. `components/` donde falta |
| `core/orders`: comprar | `features/checkout/services` y `models` |
| `core/orders`: seguimiento | `features/order/models` |
| `features/listing/listing.query`, que usan otras dos | `core/utils` |
| `shared/ui`: 2 piezas que usa solo la portada y 4 que usa solo `department` | `features/home/components` y `features/department/components` |
| `shared/ui`: las otras 8 | `shared/components`. El campo de texto se queda, aunque hoy lo use una: es un control genérico |
| `layouts/public-layout` | `core/layout` |
| `core/bag`, `catalog`, `locale`, `theme` y `services` | `core/services`, `models`, `data` y `utils` |
| Dar formato al precio, hoy en `core/locale` | `shared/utils`: lo usa el pipe |

### Se acepta cuando

| # | Condición |
|---|---|
| A1 | Las dos siguen el árbol de D47, y `app.routes.ts` solo tiene `loadChildren` y la cabecera |
| A2 | `npm run boundaries` comprueba D48 en las dos y en su CI. Cada regla se ve fallar |
| A3 | 45 y 21 pruebas en el navegador, y 73 y 35 unitarias. En las unitarias solo cambian las rutas de importación, y ninguna comprobación |
| A4 | Las mismas direcciones y los mismos títulos, comparados uno por uno antes y después |
| A5 | Primera carga: hasta 342 kB en Musa Web (hoy 326) y 411 kB en la tienda (hoy 391) |
| A6 | Una compra completa en la versión compilada, en español y en inglés, y llevada hasta la entrega desde Musa Web |
| A7 | Lo guardado en el navegador sigue ahí: bolsa, favoritos, tema y una compra a medias |

## Estación 6 · Orden de construcción

En cada proyecto, dos commits: **primero mover, después cambiar lógica.** Si algo falla, se sabe en cuál.

1. **Musa Web, mover:** carpetas, rutas y fronteras. Todas las pruebas.
2. **Musa Web, 3 componentes** (D49). Todas las pruebas.
3. **La tienda, mover.** Todas las pruebas.
4. **La tienda, 3 componentes** (D49). Todas las pruebas.
5. La compra completa en lo compilado, y la documentación.

| Riesgo | Respuesta |
|---|---|
| Una ruta de departamento tapa a otra (F6) | A4: se comparan todas |
| La cabecera de Musa Web deja de quedarse fija al pasar a su propio componente | Se comprueba en el navegador |
| Se pierde un favorito o la bolsa | Las claves guardadas no cambian; A7 |
| **No se ha ensayado en una copia**, a diferencia de `templateUrl` | Cada paso se prueba entero antes del siguiente |

**Firmado por Cristian Sifuentes, 31/12/2026.**

## Resultados

Comprobado el 31/12/2026, contra Musa real.

| # | Resultado |
|---|---|
| A1 | Las dos siguen el árbol de D47. Todas las direcciones se cargan con `loadChildren` |
| A2 | `npm run boundaries` en las dos y en su CI. Se vieron fallar las 8 reglas de Musa Web y las 7 de la tienda |
| A3 | En el navegador, 45 en Musa Web y 28 en la tienda (21 de antes y 7 nuevas). Unitarias, 73 y 35. En las de antes solo cambiaron rutas de importación |
| A4 | 30 direcciones de Musa Web y 21 de la tienda: mismo destino, mismo título del navegador y mismo encabezado |
| A5 | Primera carga: Musa Web, 328,5 kB (antes 326,3; +0,7 %). La tienda, 390,4 kB (antes 391,1) |
| A6 | En lo compilado y desde fuera: una compra en español, cobrada, despachada y completada desde Musa Web, con el comprador viéndola entregada; y otra en inglés, cancelada. Sin errores |
| A7 | Bolsa, favoritos y tema guardados antes siguen ahí. Una compra a medias, también después de recargar, devuelve el mismo pedido |

Al terminar: 24 piezas con sus unidades, 16 de 16 tablas iguales y 0 mensajes muertos.

**Lo que se añadió sobre lo firmado:** `e2e/pieces.spec.ts`. Desde D49, una página que olvide atender un botón lo dejaría sin efecto, y nada avisaba. La prueba pulsa los dos botones en cada página con piezas; se vio fallar quitando uno.

**Un tropiezo que conviene recordar.** Al mover los archivos, el servidor de desarrollo de Musa Web se quedó en la versión anterior y **todas las pruebas salieron en verde sin probar nada nuevo**. Se detectó, se reinició y se repitieron. Después de mover carpetas, hay que reiniciar `ng serve`.
