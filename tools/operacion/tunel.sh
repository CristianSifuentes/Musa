#!/usr/bin/env bash
# Enseñar Musa por internet desde la Mac (D34, docs/musa-v2/17-tunel.md), con Cloudflare Tunnel y Access.
#   tools/operacion/tunel.sh comprobar    dice qué falta; no publica nada
#   tools/operacion/tunel.sh encender     publica, y se corta solo si alguien puede entrar sin identificarse
#   tools/operacion/tunel.sh apagar       corta (también Ctrl+C donde se encendió)
# Lee de .env, que git ignora: MUSA_TUNEL (nombre), MUSA_TUNEL_HOST (p. ej. musa.tudominio.com), MUSA_ACCESS_EQUIPO (el
# nombre del equipo de Zero Trust) y MUSA_ACCESS_AUD (la etiqueta AUD de la aplicación de Access).
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"; cd "$RAIZ"
set -a; [ -f .env ] && . ./.env; set +a
CONF="$LOGS/tunel.yml"; PIDF="$LOGS/tunel.pid"; LOG="$LOGS/tunel.log"; mkdir -p "$LOGS"

apagar() {
  local pid; pid=$(cat "$PIDF" 2>/dev/null)
  if [ -n "$pid" ] && ps -p "$pid" -o command= 2>/dev/null | grep -q cloudflared; then
    kill "$pid"; for _ in $(seq 1 35); do ps -p "$pid" >/dev/null || break; sleep 1; done
    ps -p "$pid" >/dev/null && kill -9 "$pid"; echo "Túnel apagado: la dirección ya no lleva a esta Mac."
  else echo "El túnel no estaba encendido."; fi
  rm -f "$PIDF"
}

comprobar() {
  local falta=0; f() { echo "  ✗ $1"; falta=1; }
  command -v cloudflared >/dev/null || f "cloudflared no está instalado (brew install cloudflared)"
  [ -f "$HOME/.cloudflared/cert.pem" ] || f "sin sesión de Cloudflare: cloudflared tunnel login"
  local v; for v in MUSA_TUNEL MUSA_TUNEL_HOST MUSA_ACCESS_EQUIPO MUSA_ACCESS_AUD; do [ -n "${!v:-}" ] || f "falta $v en .env"; done
  [[ "${MUSA_ACCESS_AUD:-}" =~ ^[0-9a-f]{64}$ ]] || f "MUSA_ACCESS_AUD no parece una etiqueta AUD (64 caracteres hexadecimales): sin ella no se publica"
  [[ "${MUSA_TUNEL_HOST:-x.y}" =~ ^[a-z0-9.-]+\.[a-z]+$ ]] || f "MUSA_TUNEL_HOST no es un nombre válido"
  if tools/verificacion/puerta.sh > "$LOGS/puerta.log" 2>&1; then echo "  ✓ puerta exterior: $(tail -1 "$LOGS/puerta.log")"
  else f "la puerta exterior no está bien, o Musa no está levantada: tools/verificacion/puerta.sh"; fi
  [ $falta = 0 ] && echo "  ✓ listo para encender"; return $falta
}

encender() {
  comprobar || { echo "No se publica nada."; exit 1; }
  apagar >/dev/null
  # «access.required»: cloudflared comprueba la firma de Access en cada petición. Si la aplicación de Access se borra o se
  # desactiva, el túnel deja de responder en vez de quedar abierto. noTLSVerify: solo para el certificado local de .NET.
  cat > "$CONF" <<YML
ingress:
  - hostname: $MUSA_TUNEL_HOST
    service: https://localhost:7283
    originRequest:
      noTLSVerify: true
      access:
        required: true
        teamName: $MUSA_ACCESS_EQUIPO
        audTag:
          - $MUSA_ACCESS_AUD
  - service: http_status:404
YML
  cloudflared tunnel --config "$CONF" ingress validate || exit 1
  caffeinate -is cloudflared tunnel --no-autoupdate --config "$CONF" --metrics 127.0.0.1:20241 run "$MUSA_TUNEL" > "$LOG" 2>&1 &
  local padre=$!; sleep 1; pgrep -P $padre cloudflared > "$PIDF" || echo $padre > "$PIDF"
  trap 'apagar; exit 0' INT TERM
  for _ in $(seq 1 30); do curl -sf -m 2 http://127.0.0.1:20241/ready >/dev/null && break; ps -p $padre >/dev/null || { tail -5 "$LOG"; rm -f "$PIDF"; exit 1; }; sleep 1; done
  # La prueba que decide (T1): sin identificarse no se recibe nada de Musa. Si se recibe, se corta.
  local ruta r estado; for ruta in / /api/organization/countries /swagger/index.html; do
    r=$(curl -s -m 20 -w '\n%{http_code}' "https://$MUSA_TUNEL_HOST$ruta"); estado=${r##*$'\n'}
    case "$estado" in 302|401|403) echo "  ✓ sin sesión, $ruta → $estado" ;;
      *) echo "  ✗ sin sesión, $ruta → $estado: se esperaba que Cloudflare pidiera identificarse. Se corta."; apagar; exit 1 ;; esac
  done
  echo "Publicado: https://$MUSA_TUNEL_HOST · Ctrl+C para cortar"
  wait $padre; echo "El túnel terminó: mira $LOG"; rm -f "$PIDF"
}
case "${1:-}" in comprobar|encender|apagar) "$1" ;; *) sed -n '2,8p' "$0"; exit 2 ;; esac
