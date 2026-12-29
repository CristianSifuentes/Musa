#!/usr/bin/env bash
# Detiene los 10 servicios de este repositorio (los «dotnet run» y los ejecutables que arrancaron). No toca Docker.
source "$(dirname "$0")/servicios.sh"
pkill -f "dotnet run --no-build --project src/(Services|Api)/" 2>/dev/null
pkill -f "$RAIZ/src/.*/bin/Debug/net[0-9.]+/Scattered\." 2>/dev/null
for _ in $(seq 1 10); do pgrep -f "$RAIZ/src/.*/bin/Debug" >/dev/null || break; sleep 1; done   # un servicio tarda unos segundos en cerrar
pgrep -fl "$RAIZ/src/.*/bin/Debug" >/dev/null && echo "Quedan procesos: pgrep -fl Scattered" || echo "Servicios detenidos."
