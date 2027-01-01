#!/usr/bin/env bash
# Levanta lo justo para los flujos de Musa: la infraestructura NÚCLEO (sin Graylog ni Elasticsearch, que agotan
# los 4 GB de Docker) y los 10 servicios, cada uno con su log en tools/local-development/logs/<servicio>.log.
# Se puede correr varias veces: lo que ya responde /health no se vuelve a arrancar.
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ" && mkdir -p "$LOGS"
# Los servicios apuntan a net10.0 y corren en el runtime 10, el mismo que en la nube. Sin él, dotnet run fallaría con un
# mensaje confuso; se avisa antes. (Hasta el 29/12/2026 se usaba DOTNET_ROLL_FORWARD=Major y corrían en el 11.)
if ! dotnet --list-runtimes | grep -q '^Microsoft.AspNetCore.App 10\.'; then
  echo "✗ Falta el runtime ASP.NET Core 10. Instálalo (por ejemplo: dotnetup runtime install 10.0 aspnetcore@10.0) y vuelve a correr."; exit 1
fi

sano() { [ "$(curl -sk -o /dev/null -w '%{http_code}' --max-time 10 "$1/health")" = "200" ]; }

# Memoria: con el Mac de 8 GB casi sin swap libre, los consumers mueren (OutOfMemory, «Stack overflow» sin pila) y la línea
# base falla en cascada aunque el código esté bien. Se avisa ANTES de arrancar, con lo que hay corriendo de más en Docker.
libre_mb=$(sysctl -n vm.swapusage 2>/dev/null | sed -E 's/.*free = ([0-9.]+)M.*/\1/' | cut -d. -f1)
if [ -n "${libre_mb:-}" ] && [ "$libre_mb" -lt 1500 ]; then
  echo "⚠ Memoria justa: quedan ${libre_mb} MB de swap libre. Contenedores fuera del núcleo en marcha:"
  docker ps --format '{{.Names}}' | grep -v -x -E 'rabbitmq|consul|vault|MySql|MongoDb|musa-v2-sqlserver' | sed 's/^/    /'
  echo "  Si la línea base falla con timeouts o «Out of memory», detén esos contenedores (docker stop <nombre>)."
fi

echo "== Infraestructura núcleo"
bash tools/sqlserver/preparar.sh
docker compose up -d 2>&1 | grep -v 'attribute `version` is obsolete'   # sin perfil = el núcleo, SQL Server incluido
until curl -s -o /dev/null http://localhost:8500/v1/status/leader; do sleep 2; done
until curl -s -o /dev/null http://localhost:8200/v1/sys/health; do sleep 2; done
until curl -s -o /dev/null -u MusaAdmin:MusaPass http://localhost:15672/api/overview; do sleep 2; done

# Un contenedor que ya existía no relee definitions.json: se importa siempre, solo agrega lo que falte (colas nuevas, D55).
docker exec rabbitmq rabbitmqctl import_definitions /etc/rabbitmq/definitions.json >/dev/null 2>&1 || echo "  ✗ RabbitMQ no cargó sus colas"

echo "== MySQL: espera y caché de autenticación"
# Tras reiniciar el contenedor, MySQL 8 (caching_sha2_password) rechaza la primera conexión sin SSL de cada usuario con
# «Retrieval of the RSA public key is not enabled» hasta que ese usuario entra una vez por una vía segura. Products.Api.Write
# se conecta con SslMode=Disabled y se caía tras 10 intentos. Entrar una vez por el socket del contenedor llena la caché;
# el bucle también espera a que MySQL acepte conexiones. Las credenciales son las del propio contenedor, no viajan por aquí.
for i in $(seq 1 60); do
  docker exec MySql sh -c 'mysql -u"$MYSQL_USER" -p"$MYSQL_PASSWORD" -N -e "select 1"' >/dev/null 2>&1 && { echo "  lista: el usuario de la app ya entró una vez"; break; }
  [ "$i" = 60 ] && echo "  ✗ MySQL no aceptó al usuario de la app en 3 min: docker logs MySql"; sleep 3
done 2>/dev/null

echo "== SQL Server: las 5 bases de Musa (idempotente)"
for i in $(seq 1 60); do [ "$(docker inspect -f '{{.State.Health.Status}}' musa-v2-sqlserver 2>/dev/null)" = healthy ] && break; sleep 3; done
docker exec musa-v2-sqlserver bash -c '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -b -h -1 -i /scripts/crear-bases.sql' \
  | tr -d ' \r' | grep . | tr '\n' ' ' | sed 's/^/  /'; echo
docker exec musa-v2-sqlserver bash /scripts/referencia/cargar.sh | sed 's/^/  /'   # el Musa original, vara de los ejercicios
docker exec musa-v2-sqlserver bash /scripts/contextos/cargar.sh | sed 's/^/  /' \
  || { echo "✗ No se cargaron las tablas: los servicios no funcionarían bien"; exit 1; }    # tablas y datos iniciales por contexto
( set -a; . ./.env; set +a   # un usuario por contexto (paso 2.7); las contraseñas viajan por entorno, no en la línea de comandos
  docker exec -e MUSA_SQL_CATALOG_PASSWORD -e MUSA_SQL_SALES_PASSWORD -e MUSA_SQL_CUSTOMERS_PASSWORD \
    -e MUSA_SQL_ORGANIZATION_PASSWORD -e MUSA_SQL_REPORTES_PASSWORD musa-v2-sqlserver \
    bash -c '/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -b -I -i /scripts/usuarios.sql' | sed 's/^/  /' )

echo "== Vault y Consul (idempotente)"
sed 's/docker exec -it/docker exec/' tools/vault/config.sh | bash > "$LOGS/vault.log" 2>&1   # «secrets enable» falla si ya existe: es inofensivo
# Credenciales de los contextos de Musa en SQL Server (paso 4): de .env a Vault, para que el servicio las lea de Vault como
# las demás. La contraseña viaja por entorno (docker exec -e), no en la línea de comandos del Mac.
( set -a; . ./.env; set +a
  docker exec -e MUSA_SQL_CATALOG_PASSWORD vault sh -c \
    'vault kv put secret/sqlserver-catalog username=musa_catalog_app password="$MUSA_SQL_CATALOG_PASSWORD"' >> "$LOGS/vault.log" 2>&1
  docker exec -e MUSA_SQL_CUSTOMERS_PASSWORD -e MUSA_SQL_ORGANIZATION_PASSWORD vault sh -c \
    'vault kv put secret/sqlserver-customers username=musa_customers_app password="$MUSA_SQL_CUSTOMERS_PASSWORD" &&
     vault kv put secret/sqlserver-organization username=musa_organization_app password="$MUSA_SQL_ORGANIZATION_PASSWORD"' >> "$LOGS/vault.log" 2>&1
  docker exec -e MUSA_SQL_SALES_PASSWORD vault sh -c \
    'vault kv put secret/sqlserver-sales username=musa_sales_app password="$MUSA_SQL_SALES_PASSWORD"' >> "$LOGS/vault.log" 2>&1 )
bash tools/consul/config.sh > "$LOGS/consul.log" 2>&1

echo "== Compilación"
# Nunca se recompila con servicios en marcha: sobrescribir los binarios de un proceso vivo lo deja colgado o a medias.
en_marcha=0; for s in "${SERVICIOS[@]}"; do sano "${s##*|}" && en_marcha=$((en_marcha+1)); done
if [ "$en_marcha" -gt 0 ]; then
  echo "  $en_marcha servicio(s) ya en marcha: se usan los binarios actuales. Para recompilar: detener.sh y levantar.sh"
else
  dotnet build Musa.sln -v q -nologo 2>&1 | grep -E ' error |Errores|errores' | grep -v ' 0 Errores' && exit 1
fi

echo "== Servicios"
# Musa Web (D34): si está compilada, el gateway público la sirve en https://localhost:7283. Su carpeta se puede cambiar.
# El código de los invitados (D35): sale de .env y viaja por entorno. Sin él, desde fuera no se ve nada.
export Puerta__Codigo="$(sed -n 's/^MUSA_CODIGO_ACCESO=//p' .env)"
export Puerta__CodigoTienda="$(sed -n 's/^MUSA_CODIGO_TIENDA=//p' .env)"   # el de los compradores (D37)
export Shop__TrackingKey="$(sed -n 's/^MUSA_CLAVE_SEGUIMIENTO=//p' .env)"   # sin ella, la tienda no vende (D39)
export Web__Root="${MUSA_WEB_DIST:-$RAIZ/../../angular/musa-web/dist/musa-web/browser}"
[ -f "$Web__Root/index.html" ] && echo "  Musa Web → https://localhost:7283" || echo "  Musa Web sin compilar: el gateway no la sirve (npm run build en su repositorio)"
# La tienda (D36): la ve quien entra desde fuera con el código de comprador. En la Mac se abre con ng serve.
export Shop__Root="${MUSA_ONLINE_DIST:-$RAIZ/../../angular/musa-online/dist/musa-online/browser}"
# Telemetría: desde el capítulo 16 los servicios usan los ServiceDefaults de Aspire, que solo exportan por OTLP si existe
# OTEL_EXPORTER_OTLP_ENDPOINT (Aspire la define; un dotnet run suelto, no). Si el perfil «observabilidad» está encendido,
# se apunta al collector; si no, no se define y los servicios no intentan exportar.
if [ -n "$(docker compose ps -q opentelemetry-collector 2>/dev/null)" ]; then
  export OTEL_EXPORTER_OTLP_ENDPOINT="http://localhost:4317"
  echo "  telemetría → collector en $OTEL_EXPORTER_OTLP_ENDPOINT (perfil observabilidad)"
else
  unset OTEL_EXPORTER_OTLP_ENDPOINT
fi
# En Linux, la confianza en el certificado de desarrollo se da por entorno (tools/nube/preparar-linux.sh).
[ "$(uname)" = Linux ] && [ -d "$HOME/.aspnet/dev-certs/trust" ] && export SSL_CERT_DIR="$HOME/.aspnet/dev-certs/trust:/usr/lib/ssl/certs:/etc/ssl/certs"
for s in "${SERVICIOS[@]}"; do
  proyecto="${s%%|*}"; url="${s##*|}"; nombre="$(basename "$proyecto")"
  if sano "$url"; then echo "  $nombre: ya responde"; continue; fi
  # Un intento anterior que no llegó a sano (arrancó antes de que la infraestructura estuviera lista) se queda colgado: sin
  # puerto y gastando memoria. Se detiene antes de arrancar otro (encontrado al restaurar el núcleo, 30/12/2026).
  pkill -f "/$nombre/bin/.*/$nombre\$" 2>/dev/null; pkill -f "dotnet run --no-build --project src/$proyecto " 2>/dev/null
  # Memoria (estación 6, tope medido de 2560 MiB para los procesos .NET): en el Mac de 8 GB, GC de estación de trabajo y
  # «conservar memoria» en vez del GC de servidor de ASP.NET, que reserva montones por núcleo. Solo en desarrollo: en la
  # nube se decide con su propia medición.
  DOTNET_gcServer=0 DOTNET_GCConserveMemory=5 \
  OTEL_SERVICE_NAME="${nombre#Musa.}" nohup dotnet run --no-build --project "src/$proyecto" --launch-profile "$nombre" > "$LOGS/$nombre.log" 2>&1 &
  echo "  $nombre: arrancando (pid $!)"
done

echo "== Esperando /health"
for s in "${SERVICIOS[@]}"; do
  url="${s##*|}"; nombre="$(basename "${s%%|*}")"
  for _ in $(seq 1 90); do sano "$url" && break; sleep 2; done   # hasta 3 min: un consumer puede tardar
  sano "$url" && echo "  ✓ $nombre" || { echo "  ✗ $nombre no respondió: mira $LOGS/$nombre.log"; fallo=1; }
done

echo "== La vista del catálogo (D56): se llena si está vacía"
[ -n "${fallo:-}" ] && echo "  se omite: hay servicios sin responder" || bash tools/operacion/vista-catalogo.sh llenar | sed 's/^/  /' || fallo=1

echo "== La colección de la tienda (D38): crea solo lo que falte"
[ -n "${fallo:-}" ] && echo "  se omite: hay servicios sin responder" || bash tools/tienda/coleccion.sh crear | sed 's/^/  /' || fallo=1
exit "${fallo:-0}"
