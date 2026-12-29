#!/usr/bin/env bash
# Función de aptitud «Fronteras de contexto» (ARCHITECTURE.md, D3): ningún usuario de contexto llega a la base de otro.
# Cada usuario musa_<contexto>_app intenta, con su propia contraseña:
#   en SU base:  leer (debe poder), escribir (debe poder, salvo Reportes) y cambiar el esquema (no debe poder);
#   en las DEMÁS bases de Musa y en musa_referencia: leer (no debe poder).
# Y Ventas debe poder pedir IDs a sus dos secuencias (D8). Una violación es cualquier resultado distinto del esperado.
#   tools/verificacion/fronteras.sh        sale con 1 si hay alguna violación
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"
set -a; . ./.env; set +a   # contraseñas de los usuarios (se pasan al contenedor por entorno, nunca en la línea de comandos)

docker exec -e SCATTERED_SQL_CATALOGO_PASSWORD -e SCATTERED_SQL_VENTAS_PASSWORD -e SCATTERED_SQL_CLIENTES_PASSWORD \
            -e SCATTERED_SQL_ORGANIZACION_PASSWORD -e SCATTERED_SQL_REPORTES_PASSWORD scattered-sqlserver bash -c '
TABLA_catalogo=Productos; TABLA_ventas=Pedidos; TABLA_clientes=Clientes; TABLA_organizacion=Paises; TABLA_reportes=Pedidos
CONTEXTOS="catalogo ventas clientes organizacion reportes"
ok=0; mal=0
probar() {   # $1 contexto, $2 base, $3 descripción, $4 esperado (si|no), $5 SQL
  local var="SCATTERED_SQL_$(echo "$1" | tr a-z A-Z)_PASSWORD"
  if /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U "musa_$1_app" -P "${!var}" -d "$2" -b -Q "SET NOCOUNT ON; $5" >/dev/null 2>&1
  then pudo=si; else pudo=no; fi
  if [ "$pudo" = "$4" ]; then ok=$((ok+1)); else mal=$((mal+1)); printf "  VIOLACIÓN  musa_%s_app · %s: %s (esperado %s, obtuvo %s)\n" "$1" "$2" "$3" "$4" "$pudo"; fi
}
for c in $CONTEXTOS; do
  t=TABLA_$c; tabla=${!t}; propia=musa_$c
  escribe=si; [ "$c" = reportes ] && escribe=no
  probar $c $propia "leer"            si       "SELECT TOP (1) 1 FROM dbo.$tabla"
  probar $c $propia "escribir"        $escribe "BEGIN TRAN; DELETE TOP (0) FROM dbo.$tabla; ROLLBACK"
  probar $c $propia "cambiar esquema" no       "BEGIN TRAN; CREATE TABLE dbo.zz_frontera (x INT); ROLLBACK"
  for otro in $CONTEXTOS referencia; do
    [ "$otro" = "$c" ] && continue
    o=TABLA_$otro; otra=${!o:-Pedidos}
    probar $c musa_$otro "leer otra base" no "SELECT TOP (1) 1 FROM dbo.$otra"
  done
done
probar ventas musa_ventas "pedir IDs a las secuencias" si \
  "IF HAS_PERMS_BY_NAME(N'"'"'dbo.PedidoID_Secuencia'"'"', N'"'"'OBJECT'"'"', N'"'"'UPDATE'"'"') * HAS_PERMS_BY_NAME(N'"'"'dbo.DetalleID_Secuencia'"'"', N'"'"'OBJECT'"'"', N'"'"'UPDATE'"'"') <> 1 THROW 50000, N'"'"'sin permiso'"'"', 1"
echo "Resultado: $ok/$((ok+mal)) comprobaciones como se esperaba$( [ $mal -gt 0 ] && echo ", $mal VIOLACIÓN")"
[ $mal -eq 0 ]'
