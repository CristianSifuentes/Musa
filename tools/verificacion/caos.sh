#!/usr/bin/env bash
# Función de aptitud «Entrega confiable» (ARCHITECTURE.md; criterio de éxito 2; meta del paso 3): apagar RabbitMQ o un
# servicio durante la operación no pierde ni duplica ningún mensaje.
#   Fase A · RabbitMQ caído: crea productos y pedidos, apaga RabbitMQ a la mitad, sigue creando y lo vuelve a prender.
#   Fase B · un consumer caído: detiene Orders.Consumer, crea pedidos y lo vuelve a arrancar.
#   Fase C · servicios caídos (criterio 2, «cualquier servicio»): con Sales detenido, Catalog y Customers escriben y sus
#   eventos deben llegar a las copias de Sales al volver; con Catalog detenido, Sales rechaza con 503 y el reintento con la
#   misma clave vende UNA vez: el stock del producto de las ventas debe quedar en 1000 menos los pedidos vendidos.
#   Al final: cada producto en la vista de lectura, cada pedido recibido por Orders.Consumer EXACTAMENTE una vez, 0
#   pendientes en los outbox (MySQL, Mongo y musa_catalog) y 0 mensajes en las colas de muertos.
#   Catalog (paso 4): sus productos se crean con RabbitMQ caído; cada uno debe existir y su evento salir del outbox.
#   tools/verificacion/caos.sh [N]                N operaciones por tipo y fase (por defecto 6)
#   tools/verificacion/caos.sh --autoprueba [N]   prueba la prueba: borra a propósito un mensaje pendiente del outbox mientras
#                                                 RabbitMQ está caído (la pérdida que el outbox evita) y exige detectarla
# Sale con 1 ante cualquier pérdida o duplicado. Apaga y prende RabbitMQ: no corre dentro de verificar.sh, sino en cada
# cambio de la mensajería. Necesita el sistema levantado (levantar.sh).
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"
AUTOPRUEBA=0; [ "${1:-}" = "--autoprueba" ] && { AUTOPRUEBA=1; shift; }
N="${1:-6}"
ESPERA_MAXIMA=180   # segundos para que todo llegue después de restablecer
[ "${AUTOPRUEBA:-0}" = 1 ] && ESPERA_MAXIMA=45   # lo saboteado no llegará nunca: no hace falta esperar 3 min
LOG_ORDERS="$LOGS/Scattered.Services.Orders.Consumer.log"
marca="caos-$(date +%s)"
productos=(); pedidos=(); catalogo=(); clientes=(); ventas=(); copias_prod=(); copias_cli=()
fallas=0

producto() {   # crea un producto y deja su id en $id
  local r; r=$(curl -sk --max-time 30 -X POST https://localhost:60320/product -H 'Content-Type: application/json' \
    -d "{\"details\":{\"name\":\"$marca $1\",\"description\":\"caos\"},\"stock\":1,\"price\":1.00}")
  id=$(echo "$r" | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["value"]["url"].rsplit("/",1)[1])' 2>/dev/null)
  [ -n "$id" ] && productos+=("$id") || { echo "  FALLA  no se pudo crear el producto $1: ${r:0:120}"; fallas=$((fallas+1)); }
}
pedido() {     # crea un pedido y deja su id en $id
  local r; r=$(curl -sk --max-time 30 -X POST https://localhost:60220/order/create -H 'Content-Type: application/json' \
    -d '{"deliveryDetails":{"street":"Calle Caos","city":"Lima","country":"Perú"},"paymentInformation":{"cardNumber":"4111111111111111","expireDate":"12/30","security":"123"},"products":[{"productId":1,"quantity":1}]}')
  id=$(echo "$r" | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["value"]["orderId"])' 2>/dev/null)
  [ -n "$id" ] && pedidos+=("$id") || { echo "  FALLA  no se pudo crear el pedido $1: ${r:0:120}"; fallas=$((fallas+1)); }
}
producto_catalogo() {   # crea un producto en Catalog (su evento queda en el outbox de musa_catalog)
  local r; r=$(curl -sk --max-time 30 -X POST https://localhost:60330/api/catalog/products -H 'Content-Type: application/json' \
    -d "{\"productCode\":\"CZ-$(date +%s)-$1\",\"name\":\"$marca $1\",\"categoryId\":1,\"price\":1,\"stock\":1}")
  id=$(echo "$r" | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["productId"])' 2>/dev/null)
  [ -n "$id" ] && catalogo+=("$id") || { echo "  FALLA  no se pudo crear el producto de Catalog $1: ${r:0:120}"; fallas=$((fallas+1)); }
}
cliente() {   # registra un cliente en Customers (su evento queda en el outbox de musa_customers)
  local r; r=$(curl -sk --max-time 30 -X POST https://localhost:60340/api/customers/customers -H 'Content-Type: application/json' \
    -d "{\"firstName\":\"Caos\",\"lastName\":\"$1\",\"email\":\"$marca.$1@musa.test\",\"countryId\":1,\"city\":\"Lima\",\"customerTypeId\":1}")
  id=$(echo "$r" | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["customerId"])' 2>/dev/null)
  [ -n "$id" ] && clientes+=("$id") || { echo "  FALLA  no se pudo registrar el cliente $1: ${r:0:120}"; fallas=$((fallas+1)); }
}
venta() {   # crea un pedido de Sales: la reserva es HTTP (Catalog vivo); su OrderCreated sale por el outbox de EventsSales
  local r; r=$(curl -sk --max-time 30 -X POST https://localhost:60350/api/sales/orders -H 'Content-Type: application/json' \
    -H "Idempotency-Key: $marca-$1" -d "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$producto_venta,\"quantity\":1}]}")
  id=$(echo "$r" | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["orderId"])' 2>/dev/null)
  [ -n "$id" ] && ventas+=("$id") || { echo "  FALLA  no se pudo crear el pedido de Sales $1: ${r:0:120}"; fallas=$((fallas+1)); }
}
sql_base() { docker exec scattered-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d $1 -h -1 -W -Q \"SET NOCOUNT ON; $2\"" 2>/dev/null | head -1 | tr -d ' \r'; }
sql_catalogo() { docker exec scattered-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d musa_catalog -h -1 -W -Q \"SET NOCOUNT ON; $1\"" 2>/dev/null | head -1 | tr -d ' \r'; }
sano() { [ "$(curl -sk -o /dev/null -w '%{http_code}' --max-time 5 "$1/health")" = "200" ]; }

# Un producto propio con stock para los pedidos de Sales (el stock de SQLDeep es historia), ya en la copia de Sales.
producto_venta=$(curl -sk -X POST https://localhost:60330/api/catalog/products -H 'Content-Type: application/json' \
  -d "{\"productCode\":\"CZV-$marca\",\"name\":\"Caos ventas\",\"categoryId\":1,\"price\":1,\"stock\":1000}" | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["productId"])')
copia=0; for _ in $(seq 1 90); do [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60350/api/sales/copies/products/$producto_venta)" = 200 ] && { copia=1; break; }; sleep 1; done
# Si la copia no llega en 90 s, la cola sales-copies no tiene quien la consuma: es una falla, y se dice cuál (antes se
# seguía en silencio y los pedidos de Sales fallaban todos, sin explicar por qué).
[ "$copia" = 1 ] || { echo "  FALLA  el producto $producto_venta no llegó a la copia de Sales en 90 s (¿sales-copies sin consumer?)"; fallas=$((fallas+1)); }
echo "== Fase A · RabbitMQ caído a mitad de $((2*N)) operaciones"
for i in $(seq 1 "$N"); do
  [ "$i" -eq $((N/2+1)) ] && { docker stop rabbitmq >/dev/null; echo "  RabbitMQ apagado tras $((i-1)) productos y pedidos"; }
  producto "A$i"; pedido "A$i"; producto_catalogo "A$i"; cliente "A$i"; venta "A$i"
done
if [ "$AUTOPRUEBA" = 1 ]; then   # sabotaje: la pérdida que el outbox evita
  docker exec MySql mysql -uscatteredUser -pscatteredPassword scattered -e \
    "DELETE FROM Outbox WHERE PublishedUtc IS NULL ORDER BY CreatedUtc DESC LIMIT 1" 2>/dev/null
  echo "  AUTOPRUEBA: borrado a propósito el mensaje pendiente del último producto"
fi
sleep 5
docker start rabbitmq >/dev/null && echo "  RabbitMQ prendido"

echo "== Fase B · Orders.Consumer caído"
until sano https://localhost:60220; do sleep 2; done   # Orders vuelve a responder (health incluye RabbitMQ)
pkill -f 'net10.0/Scattered.Services.Orders.Consumer$'; pkill -f 'Scattered.Services.Orders.Consumer --launch-profile'
echo "  Orders.Consumer detenido"
for i in $(seq 1 "$N"); do pedido "B$i"; done
cp "$LOG_ORDERS" "$LOG_ORDERS.antes-caos" 2>/dev/null   # levantar.sh reescribe el log al arrancarlo
tools/verificacion/levantar.sh > /dev/null 2>&1
cat "$LOG_ORDERS.antes-caos" "$LOG_ORDERS" > "$LOG_ORDERS.caos" 2>/dev/null
echo "  Orders.Consumer arrancado de nuevo"

# Fase C (criterio 2: «aunque se apague RabbitMQ o CUALQUIER servicio»). Hasta aquí solo caían RabbitMQ y Orders.Consumer.
echo "== Fase C · Sales y Catalog caídos"
# C.1 Sales caído: Catalog y Customers siguen escribiendo; sus eventos esperan en sales-copies hasta que Sales vuelva.
pkill -f 'net10.0/Scattered.Services.Sales$'; pkill -f 'Scattered.Services.Sales --launch-profile'
echo "  Sales detenido"
for i in $(seq 1 "$N"); do
  producto_catalogo "C$i"; [ -n "$id" ] && copias_prod+=("$id")
  cliente "C$i"; [ -n "$id" ] && copias_cli+=("$id")
done
tools/verificacion/levantar.sh > /dev/null 2>&1
sano https://localhost:60350 && echo "  Sales arrancado de nuevo" || { echo "  FALLA  Sales no volvió"; fallas=$((fallas+1)); }
# C.2 Catalog caído al vender: Sales no puede reservar y responde 503, sin pedido ni reserva. Con Catalog de vuelta, el
# MISMO pedido con la MISMA clave de idempotencia se vende una sola vez (la comprobación de stock lo exige al final).
pkill -f 'net10.0/Scattered.Services.Catalog$'; pkill -f 'Scattered.Services.Catalog --launch-profile'
echo "  Catalog detenido"
rechazados=0
for i in $(seq 1 "$N"); do
  c=$(curl -sk -o /dev/null -w '%{http_code}' --max-time 60 -X POST https://localhost:60350/api/sales/orders -H 'Content-Type: application/json' \
    -H "Idempotency-Key: $marca-C$i" -d "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$producto_venta,\"quantity\":1}]}")
  [ "$c" = 503 ] && rechazados=$((rechazados+1)) || { echo "  FALLA  con Catalog caído, el pedido C$i respondió $c (se esperaba 503)"; fallas=$((fallas+1)); }
done
echo "  $rechazados de $N pedidos rechazados con 503 mientras Catalog estaba caído"
tools/verificacion/levantar.sh > /dev/null 2>&1
sano https://localhost:60330 && echo "  Catalog arrancado de nuevo" || { echo "  FALLA  Catalog no volvió"; fallas=$((fallas+1)); }
for i in $(seq 1 "$N"); do venta "C$i"; done   # el reintento del cliente, con la misma clave

echo "== Esperando a que todo llegue (hasta $ESPERA_MAXIMA s)"
pendientes_outbox() {
  local mysql mongo catalogo_pendientes clientes_pendientes ventas_pendientes
  mysql=$(docker exec MySql mysql -uscatteredUser -pscatteredPassword scattered -N -e "SELECT COUNT(*) FROM Outbox WHERE PublishedUtc IS NULL" 2>/dev/null)
  mongo=$(docker exec MongoDb mongosh -u scatteredUser -p scatteredPassword --authenticationDatabase admin --quiet scattered \
    --eval "print(db.EventsOrders.countDocuments({'Outbox':{\$exists:true},'Outbox.PublishedUtc':null}))" 2>/dev/null)
  catalogo_pendientes=$(sql_catalogo "SELECT COUNT(*) FROM dbo.Outbox WHERE PublishedUtc IS NULL")
  clientes_pendientes=$(sql_base musa_customers "SELECT COUNT(*) FROM dbo.Outbox WHERE PublishedUtc IS NULL")
  ventas_pendientes=$(docker exec MongoDb mongosh -u scatteredUser -p scatteredPassword --authenticationDatabase admin --quiet scattered \
    --eval "print(db.EventsSales.countDocuments({'Outbox':{\$exists:true},'Outbox.PublishedUtc':null}))" 2>/dev/null)
  echo "$((${mysql:-99} + ${mongo:-99} + ${catalogo_pendientes:-99} + ${clientes_pendientes:-99} + ${ventas_pendientes:-99}))"
}
inicio=$(date +%s)
while :; do
  faltan=0
  for p in ${productos[@]+"${productos[@]}"}; do [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60321/product/$p)" = 200 ] || faltan=$((faltan+1)); done
  cat "$LOG_ORDERS.antes-caos" "$LOG_ORDERS" > "$LOG_ORDERS.caos" 2>/dev/null
  for o in ${pedidos[@]+"${pedidos[@]}"}; do grep -q "Order $o created" "$LOG_ORDERS.caos" || faltan=$((faltan+1)); done
  for v in ${ventas[@]+"${ventas[@]}"}; do [ "$(sql_catalogo "SELECT Status FROM dbo.Reservations WHERE OrderId = $v")" = Confirmed ] || faltan=$((faltan+1)); done
  for c in ${copias_prod[@]+"${copias_prod[@]}"}; do [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60350/api/sales/copies/products/$c)" = 200 ] || faltan=$((faltan+1)); done
  for c in ${copias_cli[@]+"${copias_cli[@]}"}; do [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60350/api/sales/copies/customers/$c)" = 200 ] || faltan=$((faltan+1)); done
  [ "$faltan" -eq 0 ] && [ "$(pendientes_outbox)" = "0" ] && break
  [ $(( $(date +%s) - inicio )) -ge $ESPERA_MAXIMA ] && break
  sleep 3
done
echo "  tardó $(( $(date +%s) - inicio )) s"

echo "== Resultado"
DETALLE=$(mktemp)   # cada pérdida o duplicado, con su id, para la evidencia
perdido()   { echo "  PERDIDO  $1";  echo "PERDIDO $1"  >> "$DETALLE"; }
duplicado() { echo "  DUPLICADO $1"; echo "DUPLICADO $1" >> "$DETALLE"; }
perdidos=0; duplicados=0
for p in ${productos[@]+"${productos[@]}"}; do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60321/product/$p)" = 200 ] || { perdidos=$((perdidos+1)); perdido "producto $p"; }
done
for c in ${catalogo[@]+"${catalogo[@]}"}; do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60330/api/catalog/products/$c)" = 200 ] || { perdidos=$((perdidos+1)); perdido "producto de Catalog $c"; }
  n=$(sql_catalogo "SELECT COUNT(*) FROM dbo.Outbox WHERE RoutingKey = 'ProductCreated.v1' AND PublishedUtc IS NOT NULL AND JSON_VALUE(Payload, '\$.Content.ProductId') = $c")
  [ "$n" = 1 ] || { perdidos=$((perdidos+1)); perdido "evento ProductCreated de $c (publicados: $n)"; }
done
for v in ${ventas[@]+"${ventas[@]}"}; do   # el OrderCreated llegó a Catalog exactamente una vez: su reserva quedó confirmada
  e=$(sql_catalogo "SELECT Status FROM dbo.Reservations WHERE OrderId = $v")
  [ "$e" = Confirmed ] || { perdidos=$((perdidos+1)); perdido "OrderCreated del pedido de Sales $v (reserva: $e)"; }
done
for c in ${clientes[@]+"${clientes[@]}"}; do
  n=$(sql_base musa_customers "SELECT COUNT(*) FROM dbo.Outbox WHERE RoutingKey = 'CustomerRegistered.v1' AND PublishedUtc IS NOT NULL AND JSON_VALUE(Payload, '\$.Content.CustomerId') = $c")
  [ "$n" = 1 ] || { perdidos=$((perdidos+1)); perdido "evento CustomerRegistered de $c (publicados: $n)"; }
done
for o in ${pedidos[@]+"${pedidos[@]}"}; do
  n=$(grep -c "Order $o created" "$LOG_ORDERS.caos")
  [ "$n" -eq 0 ] && { perdidos=$((perdidos+1)); perdido "pedido $o"; }
  [ "$n" -gt 1 ] && { duplicados=$((duplicados+1)); duplicado "pedido $o ($n veces)"; }
done
for c in ${copias_prod[@]+"${copias_prod[@]}"}; do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60350/api/sales/copies/products/$c)" = 200 ] || { perdidos=$((perdidos+1)); perdido "producto $c no llegó a la copia de Sales (Sales caído)"; }
done
for c in ${copias_cli[@]+"${copias_cli[@]}"}; do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' https://localhost:60350/api/sales/copies/customers/$c)" = 200 ] || { perdidos=$((perdidos+1)); perdido "cliente $c no llegó a la copia de Sales (Sales caído)"; }
done
# Nunca se vende dos veces: el producto de las ventas empezó con 1000 y cada pedido de Sales lleva 1 unidad.
stock=$(curl -sk https://localhost:60330/api/catalog/products/$producto_venta | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["stock"])' 2>/dev/null)
esperado=$((1000 - ${#ventas[@]}))
if [ "${stock:-x}" != "$esperado" ]; then
  [ "${stock:-0}" -lt "$esperado" ] 2>/dev/null && { duplicados=$((duplicados+1)); duplicado "stock del producto $producto_venta: $stock, se esperaba $esperado (vendido de más)"; } \
    || { perdidos=$((perdidos+1)); perdido "stock del producto $producto_venta: ${stock:-?}, se esperaba $esperado (reserva sin descontar)"; }
fi
outbox=$(pendientes_outbox)
muertos=$(tools/operacion/cola-muertos.sh listar | sed -n 's/^Total en colas de muertos: //p')
echo "  productos: ${#productos[@]} · pedidos: ${#pedidos[@]} · productos de Catalog: ${#catalogo[@]} · clientes: ${#clientes[@]} · pedidos de Sales: ${#ventas[@]} · copias con Sales caído: $(( ${#copias_prod[@]} + ${#copias_cli[@]} )) · stock final: ${stock:-?} (esperado $esperado)"
echo "  perdidos: $perdidos · duplicados: $duplicados · pendientes en outbox: $outbox · en colas de muertos: $muertos"
rm -f "$LOG_ORDERS.antes-caos"
source "$(dirname "$0")/evidencia.sh"
ok_caos=1; [ "$fallas" -eq 0 ] && [ "$perdidos" -eq 0 ] && [ "$duplicados" -eq 0 ] && [ "$outbox" = "0" ] && [ "${muertos:-1}" = "0" ] && ok_caos=0
[ "$AUTOPRUEBA" = 1 ] && { [ "$perdidos" -ge 1 ] && ok_caos=0 || ok_caos=1; }   # en la autoprueba, lo correcto es detectar la pérdida
total=$(( ${#productos[@]} + ${#pedidos[@]} + ${#catalogo[@]} + ${#clientes[@]} + ${#ventas[@]} + ${#copias_prod[@]} + ${#copias_cli[@]} ))
guardar_evidencia "$([ "$AUTOPRUEBA" = 1 ] && echo caos-autoprueba || echo caos)" "$ok_caos" "{\"autoprueba\": $([ "$AUTOPRUEBA" = 1 ] && echo true || echo false), \"operaciones_por_fase\": $N, \"mensajes_verificados\": $total, \"productos\": ${#productos[@]}, \"pedidos\": ${#pedidos[@]}, \"productos_catalog\": ${#catalogo[@]}, \"clientes\": ${#clientes[@]}, \"pedidos_sales\": ${#ventas[@]}, \"copias_con_sales_caido\": $(( ${#copias_prod[@]} + ${#copias_cli[@]} )), \"rechazados_con_catalog_caido\": ${rechazados:-0}, \"stock_final\": \"${stock:-?}\", \"stock_esperado\": $esperado, \"perdidos\": $perdidos, \"duplicados\": $duplicados, \"pendientes_outbox\": \"$outbox\", \"en_colas_de_muertos\": \"${muertos:-?}\", \"fallas_al_crear\": $fallas, \"detalle\": $(python3 -I -c 'import json,sys;print(json.dumps([l.strip() for l in open(sys.argv[1]) if l.strip()][:200],ensure_ascii=False))' "$DETALLE")}"
rm -f "$DETALLE"
if [ "$AUTOPRUEBA" = 1 ]; then
  [ "$perdidos" -ge 1 ] && { echo "Resultado: OK (autoprueba), la pérdida provocada se detectó"; exit 0; }
  echo "Resultado: FALLA (autoprueba), la pérdida provocada NO se detectó: la prueba no sirve"; exit 1
fi
if [ "$fallas" -eq 0 ] && [ "$perdidos" -eq 0 ] && [ "$duplicados" -eq 0 ] && [ "$outbox" = "0" ] && [ "${muertos:-1}" = "0" ]; then
  echo "Resultado: OK, 0 perdidos y 0 duplicados con RabbitMQ, un consumer, Sales y Catalog caídos"; exit 0
fi
echo "Resultado: FALLA"; exit 1
