# Paso 2 · Datos: las 9 tablas repartidas por contexto

[← Scattered v2](README.md) · [Decisiones](04-decisiones.md)

> **Nota (29/12/2026, D19):** después de este paso, las bases y tablas de contexto pasaron a inglés (`musa_organizacion.Paises` → `musa_organization.Countries`…), con las mismas columnas, orden, tipos y datos. Este registro conserva los nombres con que se hizo cada sub-paso. Reportes y la referencia no cambiaron.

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
| 2.2 | **Hecho** | `musa_organizacion`: Paises 12, Sucursales 20, Empleados 40 = **72 filas**, iguales a la referencia (`datos.sh`). Las FK internas, los `UNIQUE` y los IDs se conservan |
| 2.3 | **Hecho** | `musa_clientes`: TiposCliente 4, Clientes 100 = **104 filas**, iguales a la referencia. `PaisID` sin FK |
| 2.4 | **Hecho** | `musa_catalogo`: Categorias 8, Productos 39 = **47 filas**, iguales a la referencia (stock 9 763). Código único, `CHECK` de precio y stock, FK a categoría: probados. Products (MySQL) sin cambios: 35/35 |
| 2.5 | **Hecho** | `musa_ventas`: esquema de la proyección, **vacío** (D18). Los 200 pedidos y 597 líneas de la historia caben (probado dentro de una transacción que se deshace) |
| 2.6 | **Hecho** | `musa_reportes`: las 9 tablas con **1 020 filas** (16/16 tablas iguales en `datos.sh`) y **89/89 ejercicios iguales a la referencia** |
| 2.7 | **Hecho** | Un usuario `musa_<contexto>_app` por base: lee y escribe datos en la suya, sin DDL; Reportes solo lee; Ventas usa sus secuencias. `fronteras.sh`: **41/41**, 0 violaciones |

**Lo que encontró el 2.1:**
- La extracción del PDF partió una cadena en el ejercicio 97 (`'2024-04-` / `01'`). Se buscaron todas las líneas con comillas desbalanceadas: solo esa estaba rota (las del 79 y el 90 son SQL dinámico de varias líneas, legítimo). Se unió y quedó anotado en el archivo.
- `sqlcmd` arranca con `QUOTED_IDENTIFIER OFF`, y así el ejercicio 80 no puede crear su índice. El arnés usa `-I` (ON, como SSMS y como se generaron las respuestas).
- La lista exacta de lectura es 1–69, 79–94, 96–98 y 100: el 99 escribe, aunque cae dentro del rango «96–100» del criterio. Son 89.

**Lo que encontró el 2.2:**
- **Cómo se crean y cargan los contextos.** Cada contexto tiene `01_esquema.sql`, que crea solo lo que falta y nunca borra, y `02_datos.sql`, que carga los CSV solo si la tabla está vacía. Se corren en cada arranque sin riesgo: cuando un servicio escriba, no pisan nada. Las restricciones llevan nombre (`FK_Sucursales_Paises`, `UQ_Empleados_Email`…) para poder cambiarlas con una migración. Cuando nazca el servicio de cada contexto, el esquema pasará a ser suyo.
- **Los IDENTITY no se devuelven.** Al probar las reglas dentro de una transacción que se deshace, las altas rechazadas consumieron IDs. Por eso `datos.sh` no exige el siguiente ID exacto: compara las filas históricas (IDs hasta el último de SQLDeep) y que el siguiente ID no quede por debajo. Probado en los dos sentidos: un alta rechazada no lo rompe; quitar una tilde (María → Maria) sí.
- La prueba de las reglas: una sucursal con un país inexistente, un email de empleado repetido y un código de país repetido se rechazan.

**Lo que dejó el 2.3:** `Clientes.PaisID` ya no tiene FK porque los países son de Organización. Probado: un `PaisID` inexistente (99) **se acepta** en la base. Es la consecuencia esperada de D3, y hoy no es un riesgo porque ningún servicio escribe clientes. **Queda como condición del paso de Clientes:** el servicio valida el país contra su copia local (D4) antes de guardar. El email repetido y el tipo de cliente inexistente se siguen rechazando.

**Lo que decidió el 2.5:**
- **Los IDs de Ventas no son `IDENTITY`.** La proyección se deriva de los eventos (D7), así que el ID tiene que viajar en el evento: si la tabla lo generara, reconstruirla desde los eventos daría otros IDs. Ventas asigna los nuevos con dos secuencias, `PedidoID_Secuencia` (empieza en 201) y `DetalleID_Secuencia` (empieza en 598), justo después de la historia (D8).
- **Reglas nuevas en la base:**
  - el estado es uno de los seis textos de Musa (D14);
  - sucursal y empleado van los dos o ninguno;
  - la dirección de envío va completa o no va, y es obligatoria en un pedido en línea (D15);
  - el total y el precio de línea no pueden ser negativos.
- **Reglas que no caben en un `CHECK` y le tocan al servicio:** que el total de un pedido nuevo sea la suma de sus líneas (D16), las transiciones de estado válidas, y que cliente, sucursal, empleado y producto existan (con copias locales, D4).
- Probado: la historia entera cabe; las 11 pruebas de reglas dan lo esperado (3 aceptadas y 8 rechazadas).

**Lo que decidió y encontró el 2.6:**
- **Reportes copia el esquema de SQLDeep, `IDENTITY` incluido.** El ejercicio 89 inserta un pedido sin `PedidoID`; sin `IDENTITY` habría fallado por otra razón. Quien proyecte en Reportes escribirá con `IDENTITY_INSERT`. Las PK van **sin nombre**, como en SQLDeep, porque el ejercicio 80 lista los índices de `Pedidos`.
- **Sin FK, `UNIQUE` ni `CHECK`.** Es una proyección con consistencia eventual: un pedido puede llegar antes que la copia de su cliente, y las reglas ya las aplica el contexto dueño. La única diferencia de forma es la de D15: sucursal y empleado admiten `NULL`, y hay 3 columnas de envío al final de `Pedidos`. Ningún ejercicio la nota.
- **Dos normalizaciones en el arnés, y nada más:** el nombre de la base dentro de un mensaje de error (ejercicio 89) y el sufijo aleatorio de las PK sin nombre (ejercicio 80). Comprobado: sin normalizar, solo esos dos archivos difieren.
- **Prueba negativa:** sumar un centavo al total de un pedido hace fallar 8 ejercicios y `datos.sh`. Al restaurarlo, todo vuelve a verde.

**Qué significa el 89/89 hoy.** La función de aptitud «Datos fieles» está en verde **sobre la siembra**: Reportes tiene hoy los datos que se cargaron desde los CSV. La condición 3 del criterio de éxito se cumple de verdad cuando Reportes se alimente con los eventos de los contextos. Entonces este mismo `ejercicios.sh` es la prueba de que la proyección no pierde ni deforma nada.

**Lo que dejó el 2.7:**
- Las contraseñas de los usuarios van al `.env`, igual que la de `sa`. `preparar.sh` agrega las que faltan y nunca cambia ni muestra las existentes. Llegan al contenedor con `docker exec -e VAR`, sin valor en la línea de comandos, así que no aparecen en `ps`.
- Ningún usuario de contexto puede cambiar el esquema: eso queda para las migraciones. La escritura de la proyección de Reportes tendrá su propio usuario cuando exista.
- Prueba negativa: darle a Catálogo lectura en Ventas produce 1 violación; al quitarla, 41/41.

## Puerta del paso 2
| Condición | Resultado |
|---|---|
| Las tablas de cada contexto con las reglas de SQLDeep y sus mismos IDs | Organización 72, Clientes 104, Catálogo 47 filas; Ventas vacía (D18) |
| Reportes fiel al original | 1 020 filas; **89/89 ejercicios**; 16/16 tablas en `datos.sh` |
| Fronteras | `fronteras.sh` 41/41 |
| No disrupción y memoria | Línea base 35/35; núcleo dentro de 3 GB |

## Por qué el arnés no usa el SQL Server de SQLDeep
Los dos SQL Server no caben juntos en memoria (paso 1.7). La referencia vive en la misma instancia, cargada con los mismos scripts y CSV, así que la comparación es en vivo: también sirve para los ejercicios que dependen de la fecha de hoy (`GETDATE()`), que unos resultados guardados no podrían comparar.

## Por qué las respuestas oficiales
De los 100 archivos de ejercicio de SQLDeep, 71 no tienen la solución escrita: son hojas de práctica. Las respuestas oficiales son las de `respuestas_tsql_musa.pdf`.

## Fuente
SQLDeep commit `9b6a525` (23/12/2026): `cvs/` (9 CSV), `sqlserver/01_crear_tablas.sql`, `02_cargar_csv.sql`, `cargar.sh` y `ejercicios/respuestas_tsql_musa.pdf`. Se copian a Scattered (D17).
