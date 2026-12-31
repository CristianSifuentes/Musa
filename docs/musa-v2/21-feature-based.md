# Nueva intención · Arquitectura por funcionalidades en Musa Web y la tienda

[← Musa v2](README.md) · [Musa Web](16-musa-web.md) · [La tienda](18-tienda.md) · [El HTML en su propio archivo](20-template-url.md) · Plan FDE v8, estación 1

**Estado:** estación 1 **propuesta**, sin firmar. No se ha cambiado código.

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

**Pendiente de la firma de Cristian Sifuentes.** El cómo no se decide aquí: es la estación 4.
