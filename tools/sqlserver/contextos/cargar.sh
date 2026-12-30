#!/bin/bash
# Crea las tablas de cada contexto y carga sus datos iniciales. Corre DENTRO del contenedor (levantar.sh lo llama así):
#   docker exec scattered-sqlserver bash /scripts/contextos/cargar.sh
# Recorre contextos/<contexto>/ en orden alfabético y corre sus .sql en orden (01_esquema, 02_datos…). Cada script es
# idempotente y no destructivo, así que se puede correr en cada arranque.
set -euo pipefail
mkdir -p /tmp/csv16
for f in /scripts/datos/*.csv; do   # igual que SQLDeep: sin BOM ni \r, en UTF-16LE con BOM (lo que BULK INSERT lee en Linux)
  out="/tmp/csv16/$(basename "$f")"; printf '\xff\xfe' > "$out"
  sed -e '1s/^\xEF\xBB\xBF//' -e 's/\r$//' "$f" | iconv -f UTF-8 -t UTF-16LE >> "$out"
done
for dir in /scripts/contextos/*/; do
  for s in "$dir"*.sql; do
    /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -b -I -i "$s" > /dev/null \
      || { echo "falló $s"; exit 1; }
  done
  echo "$(basename "$dir"): listo"
done
# Las copias locales arrancan con una foto de cada dueño (D4): después de cargar TODOS los contextos.
/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -b -I -i /scripts/contextos/copias.sql > /dev/null \
  || { echo "falló copias.sql"; exit 1; }
echo "copias locales: listo"
