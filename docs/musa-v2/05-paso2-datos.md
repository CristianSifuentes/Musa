# Paso 2 · Datos: las 9 tablas repartidas por contexto

[← Scattered v2](README.md) · [Decisiones](04-decisiones.md)

**Aprobado por el cliente el 29/12/2026**, con D17 y D18. El objetivo es que cada contexto tenga sus tablas con las reglas de SQLDeep y sus datos con los mismos IDs, y que la función de aptitud «Datos fieles» se active: los 89 ejercicios de lectura dan lo mismo contra Reportes que contra el Musa original.

## Sub-pasos
Cada uno es un commit atómico; la línea base (35/35) y `memoria.sh` corren en todos.

| # | Qué | Puerta |
|---|---|---|
| **2.1** Referencia y arnés | El Musa original se carga en la instancia de Scattered como `musa_referencia`, con los scripts de SQLDeep. Las 89 respuestas **oficiales** (`respuestas_tsql_musa.pdf`) pasan a archivos `.sql`. `ejercicios.sh` corre cada una contra dos bases y compara | Referencia contra sí misma: 89/89 (el arnés funciona antes de medir con él) |
| **2.2** Organización | `Paises`, `Sucursales`, `Empleados` en `musa_organizacion`, mismas reglas e IDs | 72 filas |
| **2.3** Clientes | `TiposCliente`, `Clientes` en `musa_clientes`; `PaisID` sin FK (otro contexto, D3) | 104 filas |
| **2.4** Catálogo | `Categorias`, `Productos` en `musa_catalogo`; Products (MySQL) convive sin cambios | 47 filas; 35/35 |
| **2.5** Ventas | Esquema de la proyección con D14 (`Cancelled`), D15 (sucursal y empleado los dos o ninguno, dirección de envío) y sin FK a otros contextos; **sin datos** (D18) | Esquema y reglas probados |
| **2.6** Reportes | Las 9 tablas, solo lectura, con las 1 020 filas | **89/89 contra la referencia** |
| **2.7** Usuarios por contexto | Un usuario por base con permisos solo en la suya; contraseñas en `.env` | Cada usuario intenta leer las otras bases y no puede: 0 violaciones |

## Avance
| # | Estado | Resultado |
|---|---|---|
| 2.1 | **Hecho** | `musa_referencia` con 1 020 filas (stock 9 763, 25 cancelados, tildes bien). Referencia contra sí misma: **89/89** en ≈ 33 s |

**Lo que encontró el 2.1:**
- La extracción del PDF partió una cadena en el ejercicio 97 (`'2024-04-` / `01'`). Se buscaron todas las líneas con comillas desbalanceadas: solo esa estaba rota (las del 79 y el 90 son SQL dinámico de varias líneas, legítimo). Se unió y quedó anotado en el archivo.
- `sqlcmd` arranca con `QUOTED_IDENTIFIER OFF`, y así el ejercicio 80 no puede crear su índice. El arnés usa `-I` (ON, como SSMS y como se generaron las respuestas).
- La lista exacta de lectura es 1–69, 79–94, 96–98 y 100: el 99 escribe, aunque cae dentro del rango «96–100» del criterio. Son 89.

## Por qué el arnés no usa el SQL Server de SQLDeep
Los dos SQL Server no caben juntos en memoria (paso 1.7). La referencia vive en la misma instancia, cargada con los mismos scripts y CSV, así que la comparación es en vivo: también sirve para los ejercicios que dependen de la fecha de hoy (`GETDATE()`), que unos resultados guardados no podrían comparar.

## Por qué las respuestas oficiales
De los 100 archivos de ejercicio de SQLDeep, 71 no tienen la solución escrita: son hojas de práctica. Las respuestas oficiales son las de `respuestas_tsql_musa.pdf`.

## Fuente
SQLDeep commit `9b6a525` (23/12/2026): `cvs/` (9 CSV), `sqlserver/01_crear_tablas.sql`, `02_cargar_csv.sql`, `cargar.sh` y `ejercicios/respuestas_tsql_musa.pdf`. Se copian a Scattered (D17).
