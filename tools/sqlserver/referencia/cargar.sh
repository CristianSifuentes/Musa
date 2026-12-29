#!/bin/bash
# Carga musa_referencia: el Musa ORIGINAL de SQLDeep, con sus propios scripts (01_crear_tablas.sql y 02_cargar_csv.sql,
# copiados sin cambios) y sus 9 CSV (../datos). Es la vara de medir de los 89 ejercicios de lectura: no la usa ningún
# servicio. Solo cambia el nombre de la base (Musa → musa_referencia) al vuelo.
# Corre DENTRO del contenedor (levantar.sh lo llama así):
#   docker exec scattered-sqlserver bash /scripts/referencia/cargar.sh
# Idempotente: si la base ya tiene sus 1 020 filas, no hace nada. Con FORZAR=1 la vuelve a crear.
set -euo pipefail
sql() { /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -b "$@"; }

filas=$(sql -h -1 -Q "SET NOCOUNT ON; IF DB_ID(N'musa_referencia') IS NULL SELECT 0 ELSE EXEC(N'SELECT (SELECT COUNT(*) FROM musa_referencia.dbo.Paises)+(SELECT COUNT(*) FROM musa_referencia.dbo.Categorias)+(SELECT COUNT(*) FROM musa_referencia.dbo.TiposCliente)+(SELECT COUNT(*) FROM musa_referencia.dbo.Sucursales)+(SELECT COUNT(*) FROM musa_referencia.dbo.Empleados)+(SELECT COUNT(*) FROM musa_referencia.dbo.Clientes)+(SELECT COUNT(*) FROM musa_referencia.dbo.Productos)+(SELECT COUNT(*) FROM musa_referencia.dbo.Pedidos)+(SELECT COUNT(*) FROM musa_referencia.dbo.DetallePedidos)')" 2>/dev/null | tr -d ' \r' | grep . || echo 0)
if [ "$filas" = "1020" ] && [ "${FORZAR:-0}" != "1" ]; then echo "musa_referencia: ya cargada (1020 filas)"; exit 0; fi

# Igual que cargar.sh de SQLDeep: quita BOM y \r y pasa a UTF-16LE con BOM (lo que BULK INSERT entiende en Linux).
mkdir -p /tmp/csv16
for f in /scripts/datos/*.csv; do
  out="/tmp/csv16/$(basename "$f")"
  printf '\xff\xfe' > "$out"
  sed -e '1s/^\xEF\xBB\xBF//' -e 's/\r$//' "$f" | iconv -f UTF-8 -t UTF-16LE >> "$out"
done
for s in 01_crear_tablas.sql 02_cargar_csv.sql; do
  sed -e "s/N'Musa'/N'musa_referencia'/g" -e 's/DATABASE Musa;/DATABASE musa_referencia;/' -e 's/^USE Musa;/USE musa_referencia;/' \
    "/scripts/referencia/$s" > "/tmp/ref_$s"
  sql -i "/tmp/ref_$s" > /tmp/ref_$s.log
done
sql -h -1 -d musa_referencia -Q "SET NOCOUNT ON; SELECT CONCAT('musa_referencia: ', (SELECT COUNT(*) FROM Paises)+(SELECT COUNT(*) FROM Categorias)+(SELECT COUNT(*) FROM TiposCliente)+(SELECT COUNT(*) FROM Sucursales)+(SELECT COUNT(*) FROM Empleados)+(SELECT COUNT(*) FROM Clientes)+(SELECT COUNT(*) FROM Productos)+(SELECT COUNT(*) FROM Pedidos)+(SELECT COUNT(*) FROM DetallePedidos), ' filas cargadas')"
