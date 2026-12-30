#!/usr/bin/env bash
# Función de aptitud «Solo en esta Mac» (D34): la infraestructura y los servicios de Musa solo escuchan en localhost. Sus contraseñas de desarrollo
# están en el repositorio: abiertos a la red, cualquiera en la misma wifi (o invitado por Tailscale) podría entrar.
#   tools/verificacion/puertos.sh        sale con 1 si algún puerto se ofrece a la red
set -uo pipefail
source "$(dirname "$0")/servicios.sh"; cd "$RAIZ"; mal=0; ok=0
for id in $(docker compose --profile '*' ps -q 2>/dev/null); do
  while read -r nombre puerto; do [ -z "$puerto" ] && continue
    case "$puerto" in 127.0.0.1:*|::1:*|\[::1\]:*) ok=$((ok+1)) ;; *) mal=$((mal+1)); echo "  FALLA  $nombre ofrece a la red $puerto" ;; esac
  done < <(docker inspect -f '{{$n := .Name}}{{range $p, $l := .NetworkSettings.Ports}}{{range $l}}{{$n}} {{.HostIp}}:{{.HostPort}}{{"\n"}}{{end}}{{end}}' "$id")
done
while read -r dir; do case "$dir" in 127.0.0.1:*|\[::1\]:*) ok=$((ok+1)) ;; *) mal=$((mal+1)); echo "  FALLA  un servicio de Musa ofrece a la red $dir" ;; esac
done < <(lsof -nP -iTCP -sTCP:LISTEN 2>/dev/null | awk '/^Musa/ {print $9}')
[ $ok -gt 0 ] || { echo "Resultado: no hay nada levantado que comprobar"; exit 1; }
echo "Resultado: $ok puertos solo en esta Mac$( [ $mal -gt 0 ] && echo ", $mal FALLA")"; [ $mal -eq 0 ]
