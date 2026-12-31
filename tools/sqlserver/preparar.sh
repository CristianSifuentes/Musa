#!/usr/bin/env bash
# Crea o completa el .env de la raíz (ignorado por git, permisos 600) con contraseñas aleatorias para el SQL Server de
# desarrollo: la de sa y la de cada usuario de contexto (paso 2.7). Solo agrega las que falten; nunca cambia ni imprime
# una que ya exista. La usan docker-compose.yaml, levantar.sh y up.sh.
# También el código de acceso de los invitados (D35).
#   Ver una contraseña (para conectarte desde VS Code):  grep MUSA_SQL_ .env
set -euo pipefail
cd "$(dirname "$0")/../.."
umask 077; touch .env
# SQL Server exige 8+ caracteres de al menos 3 tipos: mayúsculas, minúsculas, dígitos y un símbolo.
clave() { echo "Sc-$(openssl rand -hex 12)-$(openssl rand -base64 9 | tr -dc 'A-Z' | head -c 3)Z9"; }
nuevas=0
for var in MUSA_SQL_SA_PASSWORD MUSA_SQL_CATALOG_PASSWORD MUSA_SQL_SALES_PASSWORD \
           MUSA_SQL_CUSTOMERS_PASSWORD MUSA_SQL_ORGANIZATION_PASSWORD MUSA_SQL_REPORTES_PASSWORD; do
  grep -q "^$var=" .env || { echo "$var=$(clave)" >> .env; nuevas=$((nuevas+1)); }
done
grep -q "^MUSA_CODIGO_ACCESO=" .env || { echo "MUSA_CODIGO_ACCESO=$(openssl rand -hex 12)" >> .env; nuevas=$((nuevas+1)); }   # D35: para los invitados
grep -q "^MUSA_CODIGO_TIENDA=" .env || { echo "MUSA_CODIGO_TIENDA=$(openssl rand -hex 12)" >> .env; nuevas=$((nuevas+1)); }   # D37: para los compradores
grep -q "^MUSA_CLAVE_SEGUIMIENTO=" .env || { echo "MUSA_CLAVE_SEGUIMIENTO=$(openssl rand -hex 32)" >> .env; nuevas=$((nuevas+1)); }   # D39: firma los enlaces de seguimiento
[ $nuevas -gt 0 ] && echo "Agregadas $nuevas contraseña(s) nuevas al .env (no se muestran)." || true
