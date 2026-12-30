#!/usr/bin/env bash
# Enseñar Musa desde la Mac con Tailscale (D34, docs/musa-v2/17-tunel.md). No es internet abierto: solo entra quien tú
# invitas desde Tailscale. Nunca usa Funnel, que sí la abriría a cualquiera.
#   tools/operacion/compartir.sh comprobar    dice qué falta; no comparte nada
#   tools/operacion/compartir.sh encender     comparte, comprueba lo que se ve y, si algo sobra, corta
#   tools/operacion/compartir.sh apagar       corta
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"; cd "$RAIZ"; mkdir -p "$LOGS"
TS=$(command -v tailscale || echo /Applications/Tailscale.app/Contents/MacOS/Tailscale)
dato() { "$TS" status --json 2>/dev/null | python3 -I -c "import json,sys; d=json.load(sys.stdin); print($1)" 2>/dev/null; }

funnel() {   # ¿hay algo abierto a internet? Si no se puede saber, se da por abierto
  "$TS" serve status --json 2>/dev/null | python3 -I -c 'import json,sys
t=sys.stdin.read().strip(); d=json.loads(t) if t else {}
def abierto(x): return any((x.get("AllowFunnel") or {}).values()) or any(abierto(f) for f in (x.get("Foreground") or {}).values())
sys.exit(0 if abierto(d) else 1)'; local r=$?; [ $r -ne 1 ]; }

apagar() {
  [ -x "$TS" ] || { echo "Tailscale no está instalado: no hay nada compartido."; return; }
  "$TS" serve --https=443 off >/dev/null 2>&1; pkill -f "caffeinate -is -w $(cat "$LOGS/compartir.pid" 2>/dev/null || echo ninguno)" 2>/dev/null; rm -f "$LOGS/compartir.pid"
  if "$TS" serve status 2>/dev/null | grep -q 7283; then echo "✗ Sigue compartida: $TS serve reset"; exit 1; fi
  echo "Apagado: nadie de fuera llega a Musa."
}

comprobar() {
  local falta=0; f() { echo "  ✗ $1"; falta=1; }
  if [ ! -x "$TS" ]; then f "Tailscale no está instalado"
  elif [ "$(dato 'd["BackendState"]')" != Running ]; then f "Tailscale no tiene la sesión iniciada: abre la aplicación"
  else
    [ -n "$(dato '(d.get("CertDomains") or [""])[0]')" ] || f "falta activar HTTPS en el panel de Tailscale (DNS → HTTPS Certificates)"
    funnel && f "Funnel está activo: abre a internet sin login. Córtalo con: $TS funnel reset"
  fi
  if tools/verificacion/puertos.sh > "$LOGS/puertos.log" 2>&1; then echo "  ✓ $(tail -1 "$LOGS/puertos.log" | sed 's/Resultado: //')"; else f "hay puertos abiertos a la red, o Musa no está levantada: tools/verificacion/puertos.sh"; fi
  if tools/verificacion/puerta.sh > "$LOGS/puerta.log" 2>&1; then echo "  ✓ puerta exterior: $(tail -1 "$LOGS/puerta.log" | sed 's/Resultado: //')"; else f "la puerta exterior no está bien: tools/verificacion/puerta.sh"; fi
  [ $falta = 0 ] && echo "  ✓ listo para encender"; return $falta
}

encender() {
  comprobar || { echo "No se comparte nada."; exit 1; }
  "$TS" serve --bg --https=443 https+insecure://localhost:7283 >/dev/null || { echo "Tailscale no pudo compartir."; exit 1; }   # insecure: el certificado local de .NET
  local nombre; nombre=$(dato 'd["Self"]["DNSName"].rstrip(".")'); local mal=0 r estado
  for _ in $(seq 1 30); do curl -s -m 10 -o /dev/null "https://$nombre/" && break; sleep 2; done   # el primer certificado tarda
  # Lo que decide: por su dirección de Tailscale se ve la web, nunca lo interno, y no está abierta a internet.
  for ruta in / /orders /swagger /order-ms/health-ui; do
    r=$(curl -s -m 20 -w '\n%{http_code}' "https://$nombre$ruta"); estado=${r##*$'\n'}
    [ "$estado" = 200 ] && case "$r" in *'<app-root'*) true ;; *) false ;; esac || { echo "  ✗ $ruta → $estado: no es la web"; mal=1; }
  done
  for ruta in /swagger/index.html /order-ms/swagger/index.html /api/sales/copies /api/catalog/reservations; do
    estado=$(curl -s -m 20 -o /dev/null -w '%{http_code}' "https://$nombre$ruta"); [ "$estado" = 404 ] || { echo "  ✗ $ruta → $estado: tenía que ser 404"; mal=1; }
  done
  funnel && { echo "  ✗ está abierta a internet"; mal=1; }
  [ $mal = 0 ] || { echo "Se corta."; apagar; exit 1; }
  local pid; pid=$(lsof -t -iTCP:7283 -sTCP:LISTEN | head -1); echo "$pid" > "$LOGS/compartir.pid"
  caffeinate -is -w "$pid" >/dev/null 2>&1 &   # la Mac no duerme mientras el gateway viva (con la tapa cerrada, sí)
  echo "Compartida: https://$nombre · solo para quien invites en Tailscale. Para cortar: tools/operacion/compartir.sh apagar"
}
case "${1:-}" in comprobar|encender|apagar) "$1" ;; *) sed -n '2,7p' "$0"; exit 2 ;; esac
