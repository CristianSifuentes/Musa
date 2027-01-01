#!/usr/bin/env bash
# Función de aptitud «Datos fieles» (la otra mitad de ejercicios.sh): las filas que vinieron de SQLDeep siguen iguales en
# cada contexto. Por tabla compara, SOLO hasta el último ID de musa_referencia (el Musa original):
#   - filas y checksum del contenido (BINARY_CHECKSUM: distingue mayúsculas y tildes);
#   - que el siguiente IDENTITY no quede por debajo del último ID histórico (un alta nueva nunca choca con la historia).
# Las filas nuevas que escriban los servicios (IDs mayores) no cuentan, y los huecos de IDENTITY tampoco: SQL Server no
# devuelve un ID cuando un alta falla o se deshace, así que exigir el siguiente ID exacto fallaría con el uso normal.
#   tools/verificacion/datos.sh        sale con 1 si alguna tabla difiere
# Agregar una tabla migrada es agregar una línea a TABLAS. Si su esquema se aparta del de SQLDeep (D15), la línea dice
# qué columnas comparar.
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"

# base|tabla|clave|columnas|tabla en la referencia|clave en la referencia|columnas en el contexto
# Las tablas de contexto están en inglés (punto 3 de la spec) con las MISMAS columnas, en el mismo orden y con los mismos
# tipos que SQLDeep: el checksum compara por posición. Columnas vacías = todas; tabla y clave de la referencia, vacías = mismo nombre.
# La última nombra las columnas ORIGINALES cuando el contexto agregó alguna suya (D28: IsActive); la referencia se compara entera.
TABLAS=(
  "musa_organization|Countries|CountryId||Paises|PaisID|CountryId, CountryCode, Name, Continent"   # + IsActive (D28)
  "musa_organization|Branches|BranchId||Sucursales|SucursalID"
  "musa_organization|Employees|EmployeeId||Empleados|EmpleadoID"
  "musa_customers|CustomerTypes|CustomerTypeId||TiposCliente|TipoClienteID|CustomerTypeId, Name, Description"   # + IsActive (D28)
  "musa_customers|Customers|CustomerId||Clientes|ClienteID"
  "musa_catalog|Categories|CategoryId||Categorias|CategoriaID|CategoryId, Name, Description"   # + IsActive (D28)
  "musa_catalog|Products|ProductId||Productos|ProductoID|ProductId, ProductCode, Name, CategoryId, Price, Stock, Description, IsActive"   # + RowVersion (D57)
  "musa_reportes|Paises|PaisID||"
  "musa_reportes|Categorias|CategoriaID||"
  "musa_reportes|TiposCliente|TipoClienteID||"
  "musa_reportes|Sucursales|SucursalID||"
  "musa_reportes|Empleados|EmpleadoID||"
  "musa_reportes|Clientes|ClienteID||"
  "musa_reportes|Productos|ProductoID||"
  "musa_reportes|Pedidos|PedidoID|PedidoID, ClienteID, SucursalID, EmpleadoID, FechaPedido, Estado, Total, Notas||"   # + 3 columnas de envío (D15)
  "musa_reportes|DetallePedidos|DetalleID||"
)

sql() { docker exec musa-v2-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d $1 -h -1 -W -Q \"SET NOCOUNT ON; $2\"" 2>&1 | tr -d '\r' | head -1; }
consulta() {   # $1 base, $2 tabla, $3 clave, $4 columnas, $5 último ID histórico → "filas|checksum"
  sql "$1" "SELECT CONCAT(COUNT(*), '|', ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(${4:-*})), 0)) FROM dbo.$2 WHERE $3 <= $5"
}

ok=0; mal=0; resumen=""   # bash 3.2 (macOS): sin arreglos asociativos
for t in "${TABLAS[@]}"; do
  IFS='|' read -r base tabla clave cols tref cref cctx <<< "$t"
  tref=${tref:-$tabla}; cref=${cref:-$clave}
  ultimo=$(sql musa_referencia "SELECT MAX($cref) FROM dbo.$tref")
  ref=$(consulta musa_referencia "$tref" "$cref" "$cols" "$ultimo"); ctx=$(consulta "$base" "$tabla" "$clave" "${cctx:-$cols}" "$ultimo")
  siguiente=$(sql "$base" "SELECT CAST(IDENT_CURRENT(N'dbo.$tabla') AS INT)")
  if [ "$ref" = "$ctx" ] && [ "${siguiente:-0}" -ge "$ultimo" ] 2>/dev/null; then
    ok=$((ok+1)); filas=${ctx%%|*}; resumen="$resumen$base $filas\n"
    printf "  OK     %-18s %-14s %5s filas (IDs 1–%s)\n" "$base" "$tabla" "$filas" "$ultimo"
  else
    mal=$((mal+1)); printf "  FALLA  %-18s %-14s contexto: %s · referencia: %s (filas|checksum|siguiente id)\n" "$base" "$tabla" "$ctx" "$ref"
  fi
done
printf "$resumen" | awk 'NF{s[$1]+=$2} END{for(b in s) printf "  %s: %d filas\n", b, s[b]}' | sort
echo "Resultado: $ok/$((ok+mal)) tablas iguales a la referencia$( [ $mal -gt 0 ] && echo ", $mal FALLA")"
[ $mal -eq 0 ]
