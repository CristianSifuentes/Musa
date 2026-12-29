#!/usr/bin/env bash
# Crea o completa el .env de la raíz (ignorado por git, permisos 600) con contraseñas aleatorias para el SQL Server de
# desarrollo: la de sa y la de cada usuario de contexto (paso 2.7). Solo agrega las que falten; nunca cambia ni imprime
# una que ya exista. La usan docker-compose.yaml, levantar.sh y up.sh.
#   Ver una contraseña (para conectarte desde VS Code):  grep SCATTERED_SQL_ .env
set -euo pipefail
cd "$(dirname "$0")/../.."
umask 077; touch .env
# SQL Server exige 8+ caracteres de al menos 3 tipos: mayúsculas, minúsculas, dígitos y un símbolo.
clave() { echo "Sc-$(openssl rand -hex 12)-$(openssl rand -base64 9 | tr -dc 'A-Z' | head -c 3)Z9"; }
nuevas=0
for var in SCATTERED_SQL_SA_PASSWORD SCATTERED_SQL_CATALOGO_PASSWORD SCATTERED_SQL_VENTAS_PASSWORD \
           SCATTERED_SQL_CLIENTES_PASSWORD SCATTERED_SQL_ORGANIZACION_PASSWORD SCATTERED_SQL_REPORTES_PASSWORD; do
  grep -q "^$var=" .env || { echo "$var=$(clave)" >> .env; nuevas=$((nuevas+1)); }
done
[ $nuevas -gt 0 ] && echo "Agregadas $nuevas contraseña(s) nuevas al .env (no se muestran)." || true
