#!/usr/bin/env bash
# Corre TODAS las funciones de aptitud que hoy existen, en orden, y resume. Sale con 1 si alguna falla.
# Supone el sistema levantado (levantar.sh). Cada una se puede correr sola; esto es para no olvidar ninguna.
#   tools/verificacion/verificar.sh
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"
DIR="tools/verificacion"
resumen=""; fallas=0
source "$DIR/evidencia.sh"; FUNCIONES=$(mktemp)   # nombre, código y resultado de cada función, para la evidencia
correr() {   # $1 nombre, resto: comando
  local nombre="$1"; shift
  echo "== $nombre"
  local salida; salida=$("$@" 2>&1); local codigo=$?
  echo "$salida" | sed 's/\x1b\[[0-9;]*m//g' | grep -E 'FALLA|VIOLACIÓN|✗|Con error|error' | head -10 | sed 's/^/  /'
  local linea; linea=$(echo "$salida" | sed 's/\x1b\[[0-9;]*m//g' | grep -E '^Resultado' | tail -1)
  if [ -z "$linea" ] && echo "$salida" | grep -qE 'Con error: +[0-9]+, Superado'; then   # dotnet test
    linea=$(echo "$salida" | grep -oE 'Con error: +[0-9]+, Superado: +[0-9]+' \
      | awk '{e+=$3; s+=$5; p++} END{printf "%d/%d pruebas en %d proyectos", s, s+e, p}')
  fi
  [ -z "$linea" ] && linea="sin resultado: $(echo "$salida" | grep -v '^\s*$' | head -1 | cut -c1-120)"   # el script ni llegó a terminar
  printf '%s\t%s\t%s\n' "$nombre" "$codigo" "$linea" >> "$FUNCIONES"
  if [ $codigo -eq 0 ]; then resumen="$resumen  OK     $nombre: $linea\n"; else resumen="$resumen  FALLA  $nombre: $linea\n"; fallas=$((fallas+1)); fi
}
correr "No disrupción (100 flujos)"         "$DIR/flujos.sh"
correr "Pruebas unitarias"                  dotnet test Musa.sln --no-build -nologo
correr "Memoria (núcleo ≤ 3 GB)"            "$DIR/memoria.sh"
correr "Datos fieles por tabla"             "$DIR/datos.sh"
correr "Datos fieles: 89 ejercicios"        "$DIR/ejercicios.sh"
correr "Fronteras de contexto"              "$DIR/fronteras.sh"
correr "Puerta exterior del gateway"        "$DIR/puerta.sh"
correr "Solo en esta Mac"                    "$DIR/puertos.sh"
correr "Cada regla con su prueba"           "$DIR/reglas.sh"
echo; echo "== Resumen"; printf "$resumen"
[ $fallas -eq 0 ] && echo "Resultado: todas las funciones de aptitud en verde" || echo "Resultado: $fallas FALLA"
guardar_evidencia verificar $([ $fallas -eq 0 ] && echo 0 || echo 1) "$(python3 -I -c 'import json,sys
print(json.dumps({"funciones": [{"nombre": a, "ok": b == "0", "resultado": c} for a, b, c in (l.rstrip("\n").split("\t", 2) for l in open(sys.argv[1]))]}, ensure_ascii=False))' "$FUNCIONES")"
rm -f "$FUNCIONES"
[ $fallas -eq 0 ]
