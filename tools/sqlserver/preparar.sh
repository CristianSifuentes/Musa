#!/usr/bin/env bash
# Crea el .env de la raíz (ignorado por git) con una contraseña aleatoria para el usuario sa del SQL Server de desarrollo,
# solo si todavía no existe. Nunca la imprime. La usan docker-compose.yaml (SCATTERED_SQL_SA_PASSWORD), levantar.sh y up.sh.
#   Ver la contraseña (para conectarte desde VS Code):  grep SCATTERED_SQL_SA_PASSWORD .env
set -euo pipefail
cd "$(dirname "$0")/../.."
if [ -f .env ] && grep -q '^SCATTERED_SQL_SA_PASSWORD=' .env; then exit 0; fi
# SQL Server exige 8+ caracteres de al menos 3 tipos: mayúsculas, minúsculas, dígitos y un símbolo.
clave="Sc-$(openssl rand -hex 12)-$(openssl rand -base64 9 | tr -dc 'A-Z' | head -c 3)Z9"
umask 077
echo "SCATTERED_SQL_SA_PASSWORD=$clave" >> .env
echo "Creado .env con una contraseña nueva para sa (no se muestra)."
