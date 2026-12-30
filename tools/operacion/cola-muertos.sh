#!/usr/bin/env bash
# La cola de muertos, para el operador (AA3 de la estación 6, paso 3.5). Un mensaje llega a «<cola>.dead-letter» cuando
# su consumer no pudo leerlo (directo) o falló 5 veces. Reenviarlo es una escritura con APROBACIÓN HUMANA (spec, sección 5).
#   tools/operacion/cola-muertos.sh listar                     qué hay en cada cola de muertos, con su contexto
#   tools/operacion/cola-muertos.sh reenviar <MessageIdentifier>  devuelve ESE mensaje a su destino original
# Reenviar pide escribir REENVIAR, guarda antes un respaldo de la cola en tools/local-development/logs/ y deja los demás
# mensajes en la cola de muertos, en su orden. Si el mensaje ya se había procesado, el inbox del consumer lo ignora (3.3).
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"
cd "$RAIZ"
export RABBIT_USUARIO=$(sed -n 's/^default_user *= *//p' tools/rabbitmq/rabbitmq.conf)
export RABBIT_CLAVE=$(sed -n 's/^default_pass *= *//p' tools/rabbitmq/rabbitmq.conf)
export LOGS

exec python3 -I "$(dirname "$0")/cola_muertos.py" "${1:-listar}" "${2:-}"
