#!/usr/bin/env bash
# Deja un Linux recién creado listo para levantar.sh: las herramientas que usan los scripts y el certificado de desarrollo de
# .NET, en el que los servicios tienen que confiar para hablarse por https. Lo usan Codespaces y el ensayo de GitHub Actions.
set -euo pipefail
falta=(); for c in lsof jq curl openssl; do command -v $c >/dev/null || falta+=($c); done
command -v pgrep >/dev/null || falta+=(procps)
[ ${#falta[@]} -eq 0 ] || { sudo apt-get update -qq; sudo apt-get install -y -qq "${falta[@]}"; }
dotnet dev-certs https >/dev/null 2>&1 || true
dotnet dev-certs https --trust >/dev/null 2>&1 || true   # en Linux avisa de lo que no pudo tocar y sale con error; basta la carpeta
[ -n "$(ls -A "$HOME/.aspnet/dev-certs/trust" 2>/dev/null)" ] || { echo "✗ .NET no dejó su certificado de confianza"; exit 1; }
echo "Linux listo para levantar Musa."
