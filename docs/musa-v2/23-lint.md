# Nueva intención · Revisar el código al escribirlo (lint)

[← Musa v2](README.md) · [Una carpeta por componente](22-una-carpeta-por-componente.md) · [Arquitectura por funcionalidades](21-feature-based.md) · Plan FDE v8, estaciones 1 a 6

**Estado:** **firmada** el 31/12/2026 y **construida** en la rama `features/lint` de cada proyecto ([resultados](#resultados)). Va en una sola ficha porque es un cambio pequeño.

## Estación 1 · Intención

**La petición, en palabras del cliente (31/12/2026):** «Analiza cuál es la mejor forma de hacer esto en 2026», sobre el lint que faltaba en las dos aplicaciones. Después de ver el análisis: «sí».

**Hipótesis verificable:** un error o una mala práctica se marca mientras se escribe, y si llega a GitHub, la revisión falla. Las dos aplicaciones funcionan igual.

| | |
|---|---|
| Para qué | Enterarse antes, y que el código se mantenga como se ha ido ordenando |
| Quién decide | Cristian Sifuentes |
| A quién le sirve | A quien escribe o revisa el código. Quien compra u opera no nota nada |

**Criterio de éxito:** 0 avisos en las dos, un aviso nuevo hace fallar el CI, y todas las pruebas que ya existen siguen pasando.

**Qué no es:** no es una prueba, porque no ejecuta la aplicación. No cambia el formato ni sustituye a `npm run boundaries`. No sube la versión de Angular. No toca Musa, poke ni vestra.

## Estaciones 2 y 3 · Lo que se midió

Ensayo del 31/12/2026: reglas recomendadas de ESLint, las de `typescript-eslint` que entienden los tipos, las de `angular-eslint` y las de accesibilidad en los `.html`.

| | Musa Web | La tienda |
|---|---|---|
| Tiempo | 4,5 s | 4,3 s |
| Avisos en `src` | 12 | 12 |
| Avisos en las pruebas del navegador | 62 | 5 |

| Qué señalan | Dónde | Qué se hará |
|---|---|---|
| Datos sin tipo, sobre todo respuestas de Musa en las pruebas | Las dos | Escribir el tipo |
| Una navegación cuya promesa nadie espera | La tienda, 4 | Decirlo de forma explícita, como ya hace Musa Web |
| `Validators.required` pasado como función | Musa Web, 7 | Es la forma normal de usarlo en Angular: se ajusta la regla y se explica |
| Entradas con otro nombre en la URL (`branch`, …) | Musa Web, 3 | Son a propósito: excepción escrita en su línea |
| Clic en un elemento que no es un botón | La tienda, 2 sitios | **Comprobar con el teclado.** Si falla, se corrige; si no, excepción explicada |
| Las 5 pruebas no están en ningún proyecto de TypeScript | La tienda | Darles su `tsconfig` |

No se vio ningún error que afecte a quien usa las aplicaciones.

## Estación 4 · Decisión

### D51 · ESLint con `angular-eslint`, en las dos y en su CI

| Alternativa | En contra | ¿Se elige? |
|---|---|---|
| Oxlint | Muy rápido, pero su documentación dice que aún no admite los formatos de Angular: no vería los `.html` | No |
| Biome | Lee HTML, pero Angular no aparece entre sus lenguajes | No |
| Oxlint para `.ts` y ESLint para `.html` | Dos herramientas y dos configuraciones para ahorrar 4 segundos | No |
| **ESLint con `angular-eslint`** | Más lento que los otros | **Sí** |

- **Cada una con la versión de su Angular:** 22 en Musa Web y 21 en la tienda.
- **Reglas recomendadas**, no las estrictas: más ruido que valor para empezar.
- **Un aviso es un error.** Una regla que no aporta se apaga para todos, con su motivo escrito; una excepción suelta también lo lleva.
- **El formato no lo mira el lint.** En Musa Web lo hace Prettier.

**Se revisa cuando** Oxlint admita Angular.

**Lo que se decide empeorar:** unas 100 dependencias más de desarrollo en cada proyecto, que no llegan a quien usa la aplicación, y unos segundos más en cada revisión.

## Estación 5 · Se acepta cuando

| # | Condición |
|---|---|
| L1 | `npm run lint` da 0 avisos en las dos |
| L2 | El CI lo corre. Se lo ve fallar con un error en un `.ts` y con otro en un `.html` |
| L3 | Cada regla apagada y cada excepción lleva su motivo |
| L4 | 45 y 28 pruebas en el navegador, 73 y 35 unitarias. En las del navegador solo se añaden tipos; no cambia lo que comprueban |
| L5 | `npm audit` no empeora en lo que llega al usuario |
| L6 | El selector de idioma y el menú del celular se abren y se cierran con el teclado |

## Estación 6 · Orden

Musa Web y después la tienda, con dos commits en cada una: primero la herramienta y sus correcciones en `src`, y después los tipos de las pruebas.

**Firmado por Cristian Sifuentes, 31/12/2026.**

## Resultados

Comprobado el 31/12/2026, contra Musa real y con los servidores reiniciados.

| # | Resultado |
|---|---|
| L1 | 0 avisos en las dos, en unos 4 segundos |
| L2 | En el CI de las dos. Se vio fallar con un `any` en un `.ts` y con una imagen sin texto en un `.html` |
| L3 | Ninguna regla apagada; una ajustada, `unbound-method`, con su motivo. 5 excepciones: 3 en Musa Web y 2 en la tienda, cada una con el suyo. Una excepción que sobra también falla |
| L4 | 45 y 30 en el navegador, 73 y 35 unitarias. En las de antes solo se añadieron tipos |
| L5 | 0 vulnerabilidades en lo que llega al usuario, en las dos |
| L6 | Los dos funcionan solo con el teclado: eran falsas alarmas |

En lo compilado y desde fuera, una compra en español hasta la entrega y otra en inglés, cancelada. Lo compilado de Musa Web es idéntico, archivo por archivo.

**Diferencias con lo previsto.** Las pruebas del navegador de la tienda tenían 23 avisos y no 5: en el ensayo no se podían leer, y eso contaba como uno por archivo. Se añadieron 2 pruebas de teclado, porque las dos excepciones de la tienda dependen de que siga funcionando.

**Visto y no cambiado:** el menú del celular no se cierra con Esc, solo con su botón. No incumple nada, pero sería más cómodo.
