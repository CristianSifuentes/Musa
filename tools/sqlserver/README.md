# SQL Server de Scattered (núcleo)

| Archivo | Qué es |
|---|---|
| `preparar.sh` | Crea o completa el `.env` de la raíz (fuera de git) con las contraseñas de `sa` y de los 5 usuarios de contexto |
| `crear-bases.sql` | Las 5 bases de Musa, una por contexto (D3) |
| `usuarios.sql` | Un usuario `musa_<context>_app` por base (`musa_sales_app`…), con permisos solo en la suya (sin DDL; Reportes solo lectura; Ventas puede usar sus secuencias). Contraseñas desde el `.env` |
| `datos/` | **Los 9 CSV de SQLDeep, copiados sin cambios** (D17): 1 020 filas |
| `referencia/` | `01_crear_tablas.sql` y `02_cargar_csv.sql` de SQLDeep **sin cambios**, y `cargar.sh`, que los corre para crear `musa_referencia` |
| `contextos/` | Una carpeta por contexto (`catalog`, `customers`, `organization`, `sales`, con nombres en inglés por D19; `reportes` en español por los ejercicios): `01_esquema.sql` (crea solo lo que falta, nunca borra) y `02_datos.sql` (carga los CSV solo si la tabla está vacía). `contextos/cargar.sh` las corre todas en cada arranque |
| `ejercicios/` | Las 100 respuestas oficiales de `respuestas_tsql_musa.pdf`. El arnés usa las 89 de lectura |

**Origen:** [SQLDeep](https://github.com/CristianSifuentes/SQLDeep), commit `9b6a525` (23/12/2026). Si SQLDeep cambia un CSV o un script, se vuelve a copiar en un commit propio y se corre `tools/verificacion/ejercicios.sh`.

`musa_referencia` es el Musa original: **no la usa ningún servicio**, solo sirve de vara para los ejercicios.
