#!/usr/bin/env bash
# Función de aptitud «Memoria» (ARCHITECTURE.md, criterio de éxito 5): el núcleo de Docker cabe en 3 GB.
# Mide con docker stats los contenedores del núcleo (los servicios de docker-compose.yaml SIN perfil) y, aparte, lo que
# esté corriendo de los perfiles opcionales. Sale con 1 si el núcleo pasa del presupuesto o si falta alguno.
#   tools/verificacion/memoria.sh            presupuesto por defecto: 3072 MiB
#   PRESUPUESTO_MIB=2560 tools/verificacion/memoria.sh
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"
PRESUPUESTO_MIB="${PRESUPUESTO_MIB:-3072}"

# «246.3MiB / 3.825GiB» → 246.3 (en MiB)
a_mib() { awk '{ v=$1; u=v; gsub(/[0-9.]/,"",u); gsub(/[^0-9.]/,"",v);
  f = (u=="GiB"?1024 : u=="MiB"?1 : u=="KiB"?1/1024 : u=="B"?1/1048576 : 0); printf "%.1f", v*f }'; }

medir() {   # $1 = lista de servicios de compose; imprime una línea por contenedor y deja el total en $TOTAL
  TOTAL=0; FALTAN=0
  for s in $1; do
    id=$(docker compose ps -q "$s" 2>/dev/null)
    if [ -z "$id" ]; then printf "  %-28s %10s\n" "$s" "apagado"; FALTAN=$((FALTAN+1)); continue; fi
    nombre=$(docker inspect -f '{{.Name}}' "$id" | tr -d /)
    mib=$(docker stats --no-stream --format '{{.MemUsage}}' "$id" | a_mib)
    printf "  %-28s %8s MiB\n" "$nombre" "$mib"
    TOTAL=$(awk -v t="$TOTAL" -v m="$mib" 'BEGIN{printf "%.1f", t+m}')
  done
}

nucleo=$(docker compose config --services 2>/dev/null)
todos=$(docker compose --profile '*' config --services 2>/dev/null)
opcionales=$(comm -13 <(echo "$nucleo" | sort) <(echo "$todos" | sort))

echo "== Núcleo (sin perfil)"
medir "$nucleo"; total_nucleo=$TOTAL; faltan=$FALTAN
printf "  %-28s %8s MiB   presupuesto %s MiB\n" "TOTAL" "$total_nucleo" "$PRESUPUESTO_MIB"

echo "== Perfiles opcionales en marcha"
encendidos=""
for s in $opcionales; do [ -n "$(docker compose ps -q "$s" 2>/dev/null)" ] && encendidos="$encendidos $s"; done
if [ -n "$encendidos" ]; then medir "$encendidos"; printf "  %-28s %8s MiB\n" "TOTAL" "$TOTAL"; else echo "  ninguno"; fi

otros=$(docker ps --format '{{.Names}} {{.Label "com.docker.compose.project"}}' | awk -v p="$(basename "$RAIZ" | tr 'A-Z' 'a-z')" '$2!=p{print $1}')
[ -n "$otros" ] && { echo "== Fuera de este compose"; for c in $otros; do printf "  %-28s %8s MiB\n" "$c" "$(docker stats --no-stream --format '{{.MemUsage}}' "$c" | a_mib)"; done; }

if [ "$faltan" -gt 0 ]; then echo "Resultado: FALLA, $faltan contenedor(es) del núcleo apagados"; exit 1; fi
if awk -v t="$total_nucleo" -v p="$PRESUPUESTO_MIB" 'BEGIN{exit !(t>p)}'; then
  echo "Resultado: FALLA, el núcleo usa $total_nucleo MiB (> $PRESUPUESTO_MIB)"; exit 1
fi
echo "Resultado: OK, el núcleo usa $total_nucleo de $PRESUPUESTO_MIB MiB"
