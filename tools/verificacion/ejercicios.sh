#!/usr/bin/env bash
# Función de aptitud «Datos fieles» (ARCHITECTURE.md, criterio de éxito 3): los 89 ejercicios de LECTURA de SQLDeep dan el
# mismo resultado en dos bases. Corre la respuesta oficial de cada uno (tools/sqlserver/ejercicios/NNN.sql) en las dos y
# compara la salida completa: nombres de columnas, filas, orden y errores.
#   tools/verificacion/ejercicios.sh                                   musa_referencia contra musa_reportes
#   tools/verificacion/ejercicios.sh musa_referencia musa_referencia   prueba del propio arnés
#   SOLO="5 29 61" tools/verificacion/ejercicios.sh                    solo esos
# sqlcmd con -I (QUOTED_IDENTIFIER ON, como SSMS): sin él, crear un índice (80, 97) falla.
# Cada ejercicio corre dentro de una transacción que se deshace (ROLLBACK): los que crean vistas o funciones (61–69) no
# dejan nada. Los 11 que escriben (70–78, 95 y 99) no entran: su intención la cubren las condiciones 1 y 2.
# Sale con 1 si alguno difiere o falla en cualquiera de las dos bases.
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"
A="${1:-musa_referencia}"; B="${2:-musa_reportes}"
LECTURA="$(seq 1 69) $(seq 79 94) 96 97 98 100"
LISTA="${SOLO:-$LECTURA}"
OUT="$LOGS/ejercicios"; rm -rf "$OUT"; mkdir -p "$OUT/a" "$OUT/b"

# Sin base no hay comparación: si SQL Server no responde, es FALLA. (El 29/12/2026 este script dio 89/89 con el contenedor
# muerto por falta de memoria: las dos «salidas» eran el mismo error de Docker y salían iguales.)
if ! docker exec scattered-sqlserver bash -c '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -b -Q "SELECT 1" -o /dev/null' 2>/dev/null; then
  echo "Resultado: FALLA, SQL Server (scattered-sqlserver) no responde"; exit 1
fi   # a = primera base, b = segunda (pueden ser la misma)

correr() {   # $1 = base, $2 = carpeta (a o b). Corre la lista dentro del contenedor y trae las salidas a $OUT/<carpeta>/NNN.txt
  docker exec -e BASE="$1" -e LISTA="$LISTA" scattered-sqlserver bash -c '
    rm -rf /tmp/ej && mkdir -p /tmp/ej
    for n in $LISTA; do
      f=$(printf "%03d" "$n")
      printf "SET NOCOUNT ON;\nBEGIN TRANSACTION;\nGO\n:r /scripts/ejercicios/%s.sql\nGO\nIF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;\nGO\n" "$f" > /tmp/ej/envoltura.sql
      /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -d "$BASE" -I -W -s "|" -i /tmp/ej/envoltura.sql > /tmp/ej/$f.txt 2>&1
    done
    tar -C /tmp/ej -cf - --exclude envoltura.sql .' | tar -C "$OUT/$2" -xf -
}
correr "$A" a; correr "$B" b   # con A = B corre dos veces: así también se ve si un resultado no es determinista

# Normalización: SOLO lo que depende de la base y no del resultado. (1) El nombre de la base en los mensajes («The
# conflict occurred in database "musa_referencia"…», ejercicio 89). (2) El sufijo que SQL Server inventa para una PK sin
# nombre (PK__Pedidos__09BA1410DBD7F1B3, ejercicio 80): SQLDeep no nombra sus PK y el sufijo cambia en cada base.
normalizar() { sed -E -e "s/($A|$B)/<base>/g" -e 's/PK__([A-Za-z]+)__[0-9A-F]{16}/PK__\1__<auto>/g' "$1" > "$1.norm"; }
ok=0; mal=0
for n in $LISTA; do
  f=$(printf "%03d" "$n"); normalizar "$OUT/a/$f.txt"; normalizar "$OUT/b/$f.txt"; a="$OUT/a/$f.txt.norm"; b="$OUT/b/$f.txt.norm"
  if [ ! -s "$OUT/a/$f.txt" ] || [ ! -s "$OUT/b/$f.txt" ]; then
    echo "  FALLA  ejercicio $n: sin salida en alguna de las dos bases (¿se cayó SQL Server a mitad?)"; mal=$((mal+1))
  elif grep -qE '^(Msg [0-9]+, Level (1[1-9]|2[0-9])|Sqlcmd: Error)' "$a" "$b"; then
    echo "  FALLA  ejercicio $n: error de SQL → $(grep -h -m1 -A1 -E '^Msg [0-9]+, Level' "$a" "$b" | tail -1 | cut -c1-140)"; mal=$((mal+1))
  elif ! diff -q "$a" "$b" >/dev/null; then
    echo "  FALLA  ejercicio $n: el resultado difiere → diff $a $b"; mal=$((mal+1))
  else ok=$((ok+1)); fi
done
total=$((ok+mal))
echo "Resultado: $ok/$total iguales ($A contra $B)$( [ $mal -gt 0 ] && echo ", $mal FALLA")"
[ $mal -eq 0 ]
