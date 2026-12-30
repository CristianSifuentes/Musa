#!/usr/bin/env bash
# LÍNEA BASE de no disrupción (paso 1.1 de Scattered v2): los flujos que hoy funcionan en integration-flow, comprobados
# de punta a punta contra los servicios en marcha (tools/verificacion/levantar.sh). Cada paso del plan debe dejarlos
# en verde hasta que un flujo se retire a propósito. Sale con código 1 si alguna comprobación falla.
#
# Crea datos de prueba en cada corrida (un producto, un pedido, dos suscripciones): son las bases de desarrollo.
set -uo pipefail
source "$(dirname "$0")/servicios.sh"

ok=0; falla=0; omitida=0; ultimo=""; codigo=""
marcar() {   # marcar <resultado> <nombre> [detalle]
  case "$1" in
    OK) ok=$((ok+1)); printf '  \033[32mOK\033[0m       %s\n' "$2" ;;
    OMITIDA) omitida=$((omitida+1)); printf '  \033[33mOMITIDA\033[0m  %s (%s)\n' "$2" "${3:-}" ;;
    *) falla=$((falla+1)); printf '  \033[31mFALLA\033[0m    %s → %s\n' "$2" "${3:-}" ;;
  esac
}
# pedir <método> <url> [cuerpo-json] [cabecera]: deja la respuesta en $ultimo y el estado HTTP en $codigo
pedir() {
  local args=(-sk -o /tmp/flujos.$$ -w '%{http_code}|%{errormsg}' -X "$1" "$2" --max-time 15)
  [ -n "${3:-}" ] && args+=(-H 'Content-Type: application/json' -d "$3")
  [ -n "${4:-}" ] && args+=(-H "$4")
  local salida; salida=$(curl "${args[@]}"); codigo="${salida%%|*}"; ultimo=$(cat /tmp/flujos.$$ 2>/dev/null); rm -f /tmp/flujos.$$
  [ "$codigo" = "000" ] && ultimo="sin respuesta HTTP: ${salida#*|}"   # timeout, conexión rechazada o cortada: que se vea cuál
}
# json <expresión python sobre d>: lee $ultimo
json() { python3 -I -c 'import json,sys; d=json.loads(sys.argv[2]); print(eval(sys.argv[1]))' "$1" "$ultimo" 2>/dev/null; }
esperado() { [ "$codigo" = "$1" ] && marcar OK "$2" || marcar FALLA "$2" "HTTP $codigo (se esperaba $1): ${ultimo:0:160}"; }
en_log() {   # en_log <servicio> <texto> <nombre>: espera hasta 15 s a que el texto aparezca en el log del servicio
  local f="$LOGS/$1.log"
  [ -f "$f" ] || { marcar OMITIDA "$3" "sin log: el servicio no lo arrancó levantar.sh"; return; }
  for _ in $(seq 1 15); do grep -qF -- "$2" "$f" && { marcar OK "$3"; return; }; sleep 1; done
  marcar FALLA "$3" "no apareció «$2» en $f"
}

marca=$(date +%s)

echo "Salud"
for s in "${SERVICIOS[@]}"; do pedir GET "${s##*|}/health"; esperado 200 "$(basename "${s%%|*}") /health"; done

echo "Productos (CQRS: MySQL → RabbitMQ → vista en Mongo)"
nombre="Base $marca"
pedir POST https://localhost:60320/product "{\"details\":{\"name\":\"$nombre\",\"description\":\"línea base\"},\"stock\":7,\"price\":19.95}"
esperado 201 "crear producto"
producto=$(json 'd["value"]["url"].rsplit("/",1)[1]')
leer_producto() { for _ in $(seq 1 15); do pedir GET "https://localhost:60321/product/$producto"; [ "$codigo" = 200 ] && [ "$(json "d[\"details\"][\"name\"]==\"$1\" and d[\"stock\"]==7 and d[\"price\"]!=0")" = "True" ] && return; sleep 1; done; }
leer_producto "$nombre"
[ "$(json 'd["details"]["name"]')" = "$nombre" ] && marcar OK "la vista de lectura tiene el producto" || marcar FALLA "la vista de lectura tiene el producto" "${ultimo:0:160}"
[ "$(json 'str(d["price"])')" = "19.95" ] && marcar OK "precio exacto 19.95 (Decimal128)" || marcar FALLA "precio exacto 19.95 (Decimal128)" "$(json 'd["price"]')"
[ "$(json 'd["stock"]')" = "7" ] && marcar OK "stock 7" || marcar FALLA "stock 7" "$(json 'd["stock"]')"
pedir PUT "https://localhost:60320/product/updateproductdetails/$producto" "{\"name\":\"$nombre (editado)\",\"description\":\"línea base\"}"
esperado 200 "editar detalles"
leer_producto "$nombre (editado)"
[ "$(json 'd["details"]["name"].endswith("(editado)") and d["stock"]==7 and str(d["price"])=="19.95"')" = "True" ] \
  && marcar OK "editar conserva stock y precio" || marcar FALLA "editar conserva stock y precio" "${ultimo:0:160}"

echo "Pedidos (event sourcing en Mongo)"
pedir POST https://localhost:60220/order/create "{\"deliveryDetails\":{\"street\":\"Calle 1\",\"city\":\"Lima\",\"country\":\"Perú\"},\"paymentInformation\":{\"cardNumber\":\"4111111111111111\",\"expireDate\":\"12/28\",\"security\":\"123\"},\"products\":[{\"productId\":$producto,\"quantity\":1}]}"
esperado 201 "crear pedido"
pedido=$(json 'd["value"]["orderId"]')
pedir GET "https://localhost:60220/order/$pedido"
[ "$codigo" = 200 ] && [ "$(json 'd["value"]["products"][0]["name"]')" = "$nombre (editado)" ] \
  && marcar OK "el pedido muestra el nombre del producto" || marcar FALLA "el pedido muestra el nombre del producto" "${ultimo:0:160}"
# R-sin-datos-de-pago (D13): la petición trae una tarjeta, pero no vuelve en la respuesta ni queda en el event store.
case "$ultimo" in *4111111111111111*) marcar FALLA "el pedido no devuelve la tarjeta" "la respuesta trae el número";;
                  *) marcar OK "el pedido no devuelve la tarjeta";; esac
# Solo los eventos escritos en esta corrida: los 223 viejos (v1) todavía la tienen y se purgan antes de la nube.
tarjetas=$(docker exec MongoDb mongosh -u scatteredUser -p scatteredPassword --authenticationDatabase admin --quiet scattered --eval "
  const nuevos = db.EventsOrders.find({ _id: { \$gte: ObjectId.createFromTime($marca) } }).toArray();
  print(nuevos.length + ' ' + nuevos.filter(e => JSON.stringify(e).includes('4111111111111111')).length)" 2>&1 | tail -1)
case "$tarjetas" in
  "0 "*) marcar FALLA "el event store no guarda la tarjeta" "no se encontró ningún evento de esta corrida: ${tarjetas:0:100}";;
  *" 0") marcar OK "el event store no guarda la tarjeta";;
  *) marcar FALLA "el event store no guarda la tarjeta" "eventos de esta corrida / con tarjeta: $tarjetas";;
esac
pedir GET "https://localhost:60220/order/getorderstatus/$pedido"
[ "$(json 'd["value"]["orderStatus"]')" = "Created" ] && marcar OK "estado Created (location)" || marcar FALLA "estado Created (location)" "${ultimo:0:160}"
pedir PUT "https://localhost:60220/order/markaspaid?orderId=$pedido"; esperado 202 "marcar pagado"
pedir PUT "https://localhost:60220/order/markasdispatched?orderId=$pedido"; esperado 202 "marcar enviado"
pedir PUT "https://localhost:60220/order/markasdelivered?orderId=$pedido"; esperado 202 "marcar entregado"
pedir GET "https://localhost:60220/order/getorderstatus/$pedido"
[ "$(json 'd["value"]["orderStatus"]')" = "Completed" ] && marcar OK "estado Completed" || marcar FALLA "estado Completed" "${ultimo:0:160}"
pedir PUT "https://localhost:60220/order/markaspaid?orderId=00000000-0000-0000-0000-000000000001"; esperado 404 "pedido inexistente → 404"
en_log Scattered.Services.Orders.Consumer "Order $pedido created" "Orders.Consumer recibió el pedido"
# Inbox (paso 3.3, D6): el mismo mensaje entregado dos veces produce un solo efecto. Se publica dos veces un OrderResponse
# capturado (Ejemplos/ de las pruebas de contrato) con un MessageIdentifier y un pedido nuevos.
inbox_pedido=$(python3 -I - "$RAIZ" <<'PY'
import json,uuid,subprocess,sys
raiz=sys.argv[1]
ej=json.load(open(f'{raiz}/src/Tests/Contracts/Scattered.Tests.Contracts/Ejemplos/OrderResponse.dominio.v1.json'))
c=ej['cuerpo']; c['MessageIdentifier']=str(uuid.uuid4()); c['Content']['OrderId']=str(uuid.uuid4())
conf=dict(l.strip().split(' = ',1) for l in open(f'{raiz}/tools/rabbitmq/rabbitmq.conf') if ' = ' in l and not l.startswith('#'))
cuerpo=json.dumps({"properties":{"type":ej['type'],"delivery_mode":2},"routing_key":"order","payload":json.dumps(c),"payload_encoding":"string"})
for _ in (1,2):
    subprocess.run(['curl','-s','-o','/dev/null','-u',f"{conf['default_user']}:{conf['default_pass']}",'-H','content-type: application/json',
        '-X','POST','http://localhost:15672/api/exchanges/%2F/order.exchange/publish','-d',cuerpo])
print(c['Content']['OrderId'])
PY
)
en_log Scattered.Services.Orders.Consumer "Order $inbox_pedido created" "inbox: el mensaje llegó al consumer"
sleep 3   # da tiempo a la segunda entrega
n=$(grep -c "Order $inbox_pedido created" "$LOGS/Scattered.Services.Orders.Consumer.log" 2>/dev/null)
[ "$n" = "1" ] && marcar OK "inbox: dos entregas, un solo efecto" || marcar FALLA "inbox: dos entregas, un solo efecto" "el efecto ocurrió $n veces"
pedir GET "https://localhost:7283/order-ms/order/$pedido"; esperado 200 "gateway público order-ms/ → Orders"

echo "Suscripciones"
directo="base-$marca@example.com"; publico="base-publico-$marca@example.com"
pedir POST https://localhost:7283/subscribe "{\"email\":\"$publico\"}"; esperado 200 "suscribir por la API pública"
pedir POST https://localhost:60420/subscription "{\"email\":\"$directo\"}"; esperado 202 "suscribir directo"
pedir DELETE https://localhost:60420/subscription "{\"email\":\"$directo\"}"; esperado 202 "dar de baja"
en_log Scattered.Services.Subscriptions.Consumer "Email $publico successfully subscribed" "el consumer recibió el alta pública"
en_log Scattered.Services.Subscriptions.Consumer "the email $directo has unsubscribed" "el consumer recibió la baja"

echo "Emails"
pedir POST https://localhost:60120/email '{"from":"a@x.com","to":"b@x.com","subject":"Hola","body":"Prueba"}'
[ "$codigo" = 200 ] && [ "$ultimo" = "true" ] && marcar OK "enviar email → true" || marcar FALLA "enviar email → true" "HTTP $codigo ${ultimo:0:80}"

echo "Catalog (paso 4: musa_catalog en SQL Server)"
C=https://localhost:60330/api/catalog
pedir GET $C/products; [ "$codigo" = 200 ] && [ "$(json 'len(d)>=39')" = True ] && marcar OK "leer productos → los de SQLDeep" || marcar FALLA "leer productos → los de SQLDeep" "HTTP $codigo ${ultimo:0:80}"
pedir GET $C/categories; [ "$codigo" = 200 ] && [ "$(json 'len(d)>=8')" = True ] && marcar OK "leer categorías" || marcar FALLA "leer categorías" "HTTP $codigo ${ultimo:0:80}"
codigo_cat="FL-$(date +%s)"
pedir POST $C/products "{\"productCode\":\"$codigo_cat\",\"name\":\"Flujo $codigo_cat\",\"categoryId\":1,\"price\":10,\"stock\":2}"; esperado 201 "crear producto → 201"
cat_id=$(json 'd["productId"]')
pedir POST $C/products "{\"productCode\":\"$codigo_cat\",\"name\":\"Repetido\",\"categoryId\":1,\"price\":10,\"stock\":2}"; esperado 409 "código repetido → 409"
pedir PUT $C/products/$cat_id/price '{"price":-1}'; esperado 400 "precio negativo → 400"
cat_pedido=$(( $(date +%s) % 100000000 + 700000000 ))
pedir POST $C/reservations "{\"orderId\":$cat_pedido,\"lines\":[{\"productId\":$cat_id,\"quantity\":2}]}"; esperado 201 "reservar → 201"
pedir POST $C/reservations "{\"orderId\":$cat_pedido,\"lines\":[{\"productId\":$cat_id,\"quantity\":2}]}"; esperado 200 "reservar otra vez el mismo pedido → 200 (idempotente)"
pedir POST $C/reservations "{\"orderId\":$((cat_pedido+1)),\"lines\":[{\"productId\":$cat_id,\"quantity\":1}]}"; esperado 409 "sin stock → 409"
pedir DELETE $C/reservations/$cat_pedido; esperado 204 "liberar → 204"
pedir GET $C/products/$cat_id; [ "$(json 'd["stock"]')" = 2 ] && marcar OK "liberar devuelve el stock" || marcar FALLA "liberar devuelve el stock" "${ultimo:0:120}"
pedir POST https://localhost:7022/api/catalog/reservations '{}' "apiKey: b92b0bdf-da95-42a8-a2b1-780ca461aaf3"; esperado 404 "la reserva NO está en el gateway → 404"

echo "Customers + Organization (paso 5: un proceso, dos bases)"
P=https://localhost:60340/api
pedir GET $P/customers/customers/1; esperado 200 "leer un cliente de SQLDeep"
pedir GET $P/organization/branches; [ "$codigo" = 200 ] && [ "$(json 'len(d)>=20')" = True ] && marcar OK "leer las sucursales" || marcar FALLA "leer las sucursales" "HTTP $codigo ${ultimo:0:80}"
correo="flujo.$(date +%s)@musa.test"
pedir POST $P/customers/customers "{\"firstName\":\"Flujo\",\"lastName\":\"Prueba\",\"email\":\"$correo\",\"countryId\":1,\"city\":\"Lima\",\"customerTypeId\":1}"; esperado 201 "registrar cliente → 201"
pedir POST $P/customers/customers "{\"firstName\":\"Otro\",\"lastName\":\"Prueba\",\"email\":\"$correo\",\"countryId\":1,\"city\":\"Lima\",\"customerTypeId\":1}"; esperado 409 "email repetido → 409"
pedir POST $P/organization/employees "{\"firstName\":\"Flujo\",\"lastName\":\"Prueba\",\"email\":\"$correo\",\"branchId\":1,\"hireDate\":\"2026-12-01\",\"jobTitle\":\"Vendedor\"}"; esperado 201 "contratar empleado → 201 (otra base: el email de cliente no choca)"
pedir POST $P/organization/branches '{"name":"S","city":"C","countryId":99999,"address":"A"}'; esperado 400 "sucursal en un país inexistente → 400"

pedir POST $P/customers/customers "{\"firstName\":\"A\",\"lastName\":\"B\",\"email\":\"pd.$correo\",\"countryId\":99999,\"city\":\"X\",\"customerTypeId\":1}"; esperado 400 "cliente en un país que Organization no conoce → 400 (copia local)"

echo "Sales: copias locales (paso 6.1)"
V=https://localhost:60350/api/sales/copies
pedir GET $V; [ "$codigo" = 200 ] && [ "$(json 'd["customers"]>=100 and d["branches"]>=20 and d["employees"]>=40 and d["products"]>=39')" = True ] && marcar OK "las copias tienen lo de SQLDeep" || marcar FALLA "las copias tienen lo de SQLDeep" "HTTP $codigo ${ultimo:0:120}"
copia_precio() { for _ in $(seq 1 15); do pedir GET $V/products/$cat_id; [ "$codigo" = 200 ] && [ "$(json "f'{d[\"price\"]:.2f}'")" = "$1" ] && return 0; sleep 1; done; return 1; }
copia_precio 10.00 && marcar OK "un producto nuevo de Catalog llega a la copia de Sales" || marcar FALLA "un producto nuevo de Catalog llega a la copia de Sales" "${ultimo:0:120}"
# Inbox en SQL Server (D6): el MISMO MessageIdentifier dos veces, con precios distintos: la copia se queda con el primero.
python3 -I - "$RAIZ" "$cat_id" <<'PY'
import json,uuid,subprocess,sys
raiz,producto=sys.argv[1],int(sys.argv[2])
ej=json.load(open(f'{raiz}/src/Tests/Contracts/Scattered.Tests.Contracts/Ejemplos/PriceChanged.integracion.v1.json'))
conf=dict(l.strip().split(' = ',1) for l in open(f'{raiz}/tools/rabbitmq/rabbitmq.conf') if ' = ' in l and not l.startswith('#'))
identificador=str(uuid.uuid4())
for precio in (11.11, 22.22):
    c=ej['cuerpo']; c['MessageIdentifier']=identificador; c['Content']={'ProductId':producto,'OldPrice':10.0,'NewPrice':precio}
    cuerpo=json.dumps({"properties":{"type":ej['type'],"delivery_mode":2},"routing_key":"PriceChanged.v1","payload":json.dumps(c),"payload_encoding":"string"})
    subprocess.run(['curl','-s','-o','/dev/null','-u',f"{conf['default_user']}:{conf['default_pass']}",'-H','content-type: application/json',
        '-X','POST','http://localhost:15672/api/exchanges/%2F/musa.catalog/publish','-d',cuerpo])
PY
copia_precio 11.11 && sleep 3 && copia_precio 11.11 && marcar OK "inbox de SQL Server: dos entregas, un solo efecto" || marcar FALLA "inbox de SQL Server: dos entregas, un solo efecto" "${ultimo:0:120}"
pedir PUT $C/products/$cat_id/price '{"price":12.5}'
copia_precio 12.50 && marcar OK "un cambio de precio en Catalog llega a la copia" || marcar FALLA "un cambio de precio en Catalog llega a la copia" "${ultimo:0:120}"

echo "Sales: crear pedido (paso 6.2, saga con reserva en Catalog)"
O=https://localhost:60350/api/sales/orders
# Solo productos propios: un pedido reserva stock, y el stock de los productos de SQLDeep es historia (datos.sh).
pedir POST $C/products "{\"productCode\":\"SV-$(date +%s)\",\"name\":\"Venta $marca\",\"categoryId\":1,\"price\":100,\"stock\":3}"; venta_id=$(json 'd["productId"]')
pedir POST $C/products "{\"productCode\":\"SW-$(date +%s)\",\"name\":\"Venta 2 $marca\",\"categoryId\":1,\"price\":2299.99,\"stock\":5}"; venta2_id=$(json 'd["productId"]')
for _ in $(seq 1 15); do [ "$(curl -sk -o /dev/null -w '%{http_code}' $V/products/$venta2_id)" = 200 ] && break; sleep 1; done
clave="flujo-$(date +%s)-$$"
en_linea="{\"customerId\":1,\"delivery\":{\"street\":\"Av. Arte 1\",\"city\":\"Lima\",\"country\":\"Perú\"},\"lines\":[{\"productId\":$venta_id,\"quantity\":1},{\"productId\":$venta2_id,\"quantity\":2}],\"notes\":\"Pago con 4111 1111 1111 1111\"}"
pedir POST $O "$en_linea" "Idempotency-Key: $clave"; esperado 201 "pedido en línea → 201"
venta_pedido=$(json 'd["orderId"]')
[ "$(json 'd["total"]==d["lines"][0]["unitPrice"]*d["lines"][0]["quantity"]+d["lines"][1]["unitPrice"]*d["lines"][1]["quantity"] and d["lines"][0]["unitPrice"]==100')" = True ] && marcar OK "el total es la suma de las líneas, con el precio de Catalog" || marcar FALLA "el total es la suma de las líneas, con el precio de Catalog" "${ultimo:0:160}"
[ "$(json '"4111" not in (d["notes"] or "") and "[tarjeta eliminada]" in d["notes"]')" = True ] && marcar OK "una tarjeta en Notes no se guarda" || marcar FALLA "una tarjeta en Notes no se guarda" "${ultimo:0:160}"
pedir POST $O "$en_linea" "Idempotency-Key: $clave"; [ "$codigo" = 200 ] && [ "$(json 'd["orderId"]')" = "$venta_pedido" ] && marcar OK "la misma Idempotency-Key → el mismo pedido (200)" || marcar FALLA "la misma Idempotency-Key → el mismo pedido (200)" "HTTP $codigo ${ultimo:0:120}"
pedir POST $O "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$venta_id,\"quantity\":2}]}" "Idempotency-Key: m-$clave"; esperado 201 "pedido de mostrador → 201"
pedir POST $O "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$venta_id,\"quantity\":1}]}" "Idempotency-Key: s-$clave"; esperado 409 "sin stock → 409 (la reserva no deja vender de más)"
pedir POST $O '{"customerId":2,"branchId":1,"lines":[{"productId":1,"quantity":1}]}' "Idempotency-Key: h-$clave"; esperado 400 "mostrador a medias → 400"
pedir POST $O '{"customerId":2,"lines":[{"productId":1,"quantity":1}]}' "Idempotency-Key: n-$clave"; esperado 400 "en línea sin dirección → 400"
pedir POST $O '{"customerId":2,"branchId":1,"employeeId":1,"lines":[{"productId":999999,"quantity":1}]}' "Idempotency-Key: d-$clave"; esperado 404 "producto que la copia no conoce → 404"
pedir POST $O '{"customerId":2,"branchId":1,"employeeId":1,"lines":[{"productId":1,"quantity":1}]}'; esperado 400 "sin Idempotency-Key → 400"
pedir GET $O/$venta_pedido; esperado 200 "leer el pedido del event store"
proyectado() { for _ in $(seq 1 15); do n=$(docker exec scattered-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d musa_sales -h -1 -W -Q \"SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.OrderLines l JOIN dbo.Orders o ON o.OrderId = l.OrderId WHERE o.OrderId = $1 AND o.Notes NOT LIKE '%4111%'\"" 2>/dev/null | head -1 | tr -d ' \r'); [ "$n" = "$2" ] && return 0; sleep 1; done; return 1; }
proyectado "$venta_pedido" 2 && marcar OK "el pedido llega a la proyección relacional (Orders + OrderLines)" || marcar FALLA "el pedido llega a la proyección relacional (Orders + OrderLines)" "líneas proyectadas: $n"

echo "Sales: estados del pedido (paso 6.3)"
pedir POST $O/$venta_pedido/dispatch '{"trackingNumber":"G-1"}'; esperado 409 "despachar sin pagar → 409"
pedir POST $O/$venta_pedido/pay; esperado 200 "pagar → 200"
pedir POST $O/$venta_pedido/pay; esperado 409 "pagar dos veces → 409"
pedir POST $O/$venta_pedido/dispatch '{}'; esperado 400 "despachar sin número de guía → 400"
pedir POST $O/$venta_pedido/dispatch "{\"trackingNumber\":\"GUIA-$marca\"}"; esperado 200 "despachar con guía → 200"
pedir POST $O/$venta_pedido/cancel; esperado 409 "cancelar un despachado → 409"
pedir POST $O/$venta_pedido/complete; esperado 200 "completar → 200"
pedir POST $O "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$venta2_id,\"quantity\":1}]}" "Idempotency-Key: c-$clave"; cancelado=$(json 'd["orderId"]')
pedir POST $O/$cancelado/cancel '{"reason":"El cliente cambió de idea"}'; esperado 200 "cancelar un pedido creado → 200"
pedir POST $O/999999/pay; esperado 404 "pagar un pedido que no existe → 404"
estado_proyectado() { for _ in $(seq 1 15); do n=$(docker exec scattered-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d musa_sales -h -1 -W -Q \"SET NOCOUNT ON; SELECT CONCAT(Status, '|', TrackingNumber) FROM dbo.Orders WHERE OrderId = $1\"" 2>/dev/null | head -1 | tr -d ' \r'); [ "$n" = "$2" ] && return 0; sleep 1; done; return 1; }
estado_proyectado "$venta_pedido" "Completed|GUIA-$marca" && estado_proyectado "$cancelado" "Cancelled|" && marcar OK "los estados y la guía llegan a la proyección" || marcar FALLA "los estados y la guía llegan a la proyección" "$n"

echo "Sales + Catalog: confirmar, liberar y la reserva que vence al confirmar (paso 6.4)"
sqlc() { docker exec scattered-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d musa_catalog -h -1 -W -Q \"SET NOCOUNT ON; $1\"" 2>/dev/null | head -1 | tr -d ' \r'; }
reserva_en() { for _ in $(seq 1 ${3:-15}); do r=$(sqlc "SELECT Status FROM dbo.Reservations WHERE OrderId = $1"); [ "$r" = "$2" ] && return 0; sleep 1; done; return 1; }
stock_de() { curl -sk $C/products/$1 | python3 -I -c 'import json,sys;print(json.load(sys.stdin)["stock"])'; }
reserva_en "$venta_pedido" Confirmed && marcar OK "OrderCreated confirma la reserva en Catalog" || marcar FALLA "OrderCreated confirma la reserva en Catalog" "reserva $r"
reserva_en "$cancelado" Released && [ "$(stock_de $venta2_id)" = 3 ] && marcar OK "cancelar devuelve el stock (OrderCancelled → Catalog)" || marcar FALLA "cancelar devuelve el stock (OrderCancelled → Catalog)" "reserva $r, stock $(stock_de $venta2_id)"
# La carrera: la reserva vence justo antes de que llegue su OrderCreated. Para provocarla se desenlaza un momento
# OrderCreated de la cola de Catalog (el trap lo vuelve a enlazar pase lo que pase), se vence la reserva y se reentrega.
RU=$(sed -n 's/^default_user *= *//p' tools/rabbitmq/rabbitmq.conf); RP=$(sed -n 's/^default_pass *= *//p' tools/rabbitmq/rabbitmq.conf)
enlace() { curl -s -o /dev/null -u "$RU:$RP" -H 'content-type: application/json' "$@"; }
enlazar() { enlace -X POST http://localhost:15672/api/bindings/%2F/e/musa.sales/q/catalog-sales -d '{"routing_key":"OrderCreated.v1"}'; }
trap enlazar EXIT
nuevo_producto() { pedir POST $C/products "{\"productCode\":\"RV-$1-$(date +%s)\",\"name\":\"Carrera $1\",\"categoryId\":1,\"price\":10,\"stock\":1}"; json 'd["productId"]'; }
perdido=$(nuevo_producto P); rehecho=$(nuevo_producto R)
for _ in $(seq 1 15); do [ "$(curl -sk -o /dev/null -w '%{http_code}' $V/products/$rehecho)" = 200 ] && break; sleep 1; done
enlace -X DELETE "http://localhost:15672/api/bindings/%2F/e/musa.sales/q/catalog-sales/OrderCreated.v1"
pedido_de() { pedir POST $O "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$1,\"quantity\":1}]}" "Idempotency-Key: rv-$2-$clave"; json 'd["orderId"]'; }
y=$(pedido_de $perdido y); w=$(pedido_de $rehecho w)
sqlc "UPDATE dbo.Reservations SET ExpiresUtc = DATEADD(MINUTE, -1, SYSUTCDATETIME()) WHERE OrderId IN ($y, $w)" >/dev/null
reserva_en "$y" Expired 45 && reserva_en "$w" Expired 5 || marcar FALLA "las reservas vencen" "y=$y w=$w: $r"
z=$(pedido_de $perdido z)   # otro comprador se lleva la única unidad liberada
enlazar
python3 -I - "$RAIZ" "$O" "$y" "$w" "$z" <<'PY'
import json,uuid,subprocess,sys,ssl,urllib.request
raiz,base,ids=sys.argv[1],sys.argv[2],sys.argv[3:]
ej=json.load(open(f'{raiz}/src/Tests/Contracts/Scattered.Tests.Contracts/Ejemplos/OrderCreated.integracion.v1.json'))
conf=dict(l.strip().split(' = ',1) for l in open(f'{raiz}/tools/rabbitmq/rabbitmq.conf') if ' = ' in l and not l.startswith('#'))
pascal=lambda x: {k[0].upper()+k[1:]: pascal(v) for k,v in x.items()} if isinstance(x,dict) else [pascal(i) for i in x] if isinstance(x,list) else x
ctx=ssl.create_default_context(); ctx.check_hostname=False; ctx.verify_mode=ssl.CERT_NONE
for i in ids:   # reentrega el OrderCreated de cada pedido, con sus datos reales
    o=pascal(json.load(urllib.request.urlopen(f'{base}/{i}', context=ctx)))
    c=ej['cuerpo']; c['MessageIdentifier']=str(uuid.uuid4()); c['Content']={k:o[k] for k in c['Content']}
    c['Content']['Status']='Created'
    cuerpo=json.dumps({"properties":{"type":ej['type'],"delivery_mode":2},"routing_key":"OrderCreated.v1","payload":json.dumps(c),"payload_encoding":"string"})
    subprocess.run(['curl','-s','-o','/dev/null','-u',f"{conf['default_user']}:{conf['default_pass']}",'-H','content-type: application/json',
        '-X','POST','http://localhost:15672/api/exchanges/%2F/musa.sales/publish','-d',cuerpo])
PY
reserva_en "$w" Confirmed && [ "$(stock_de $rehecho)" = 0 ] && marcar OK "vencida al confirmar y con stock: Catalog reserva de nuevo" || marcar FALLA "vencida al confirmar y con stock: Catalog reserva de nuevo" "reserva $r, stock $(stock_de $rehecho)"
for _ in $(seq 1 20); do pedir GET $O/$y; [ "$(json 'd["status"]')" = Failed ] && break; sleep 1; done
[ "$(json 'd["status"]')" = Failed ] && reserva_en "$z" Confirmed && [ "$(stock_de $perdido)" = 0 ] && marcar OK "vencida al confirmar y sin stock: ReservationLost y el pedido queda Failed" || marcar FALLA "vencida al confirmar y sin stock: ReservationLost y el pedido queda Failed" "pedido $y $(json 'd["status"]'), reserva de $z $r, stock $(stock_de $perdido)"
trap - EXIT

echo "Gateway público por contexto (estación 9, escalón 1; criterio de éxito 1 de punta a punta)"
G=https://localhost:7283
pedir POST $G/api/sales/orders "{\"customerId\":2,\"branchId\":1,\"employeeId\":1,\"lines\":[{\"productId\":$venta2_id,\"quantity\":1}]}" "Idempotency-Key: g-$clave"; esperado 201 "crear un pedido por el gateway público → Sales"
gw_pedido=$(json 'd["orderId"]')
pedir GET $G/api/sales/orders/$gw_pedido; esperado 200 "leer ese pedido por el gateway público"
reserva_en "$gw_pedido" Confirmed && marcar OK "criterio 1: gateway → Sales → Catalog, con el cliente de Customers, confirmado de punta a punta" || marcar FALLA "criterio 1: gateway → Sales → Catalog, con el cliente de Customers, confirmado de punta a punta" "reserva $r"
pedir GET $G/api/catalog/categories; esperado 200 "catálogo por el gateway público"
pedir GET $G/api/customers/customer-types; esperado 200 "clientes por el gateway público"
pedir GET $G/api/organization/countries; esperado 200 "organización por el gateway público"
pedir POST $G/api/catalog/reservations '{}'; esperado 404 "la reserva NO está en el gateway público → 404"
pedir GET $G/api/sales/copies; esperado 404 "las copias locales de Sales NO están en el gateway público → 404"
cab=$(curl -sk -D - -o /dev/null --max-time 15 "$G/order-ms/order/$pedido" | tr -d '\r')
echo "$cab" | grep -qi '^deprecation: @' && echo "$cab" | grep -qi '^link: </api/sales/orders>; rel="successor-version"' && marcar OK "order-ms/ avisa su obsolescencia y apunta a /api/sales/orders" || marcar FALLA "order-ms/ avisa su obsolescencia y apunta a /api/sales/orders" "$(echo "$cab" | head -1)"
cab=$(curl -sk -D - -o /dev/null --max-time 15 "$G/product-ms/product/$producto" | tr -d '\r')
echo "$cab" | grep -qi '^deprecation: @' && echo "$cab" | grep -qi '^link: </api/catalog/products>; rel="successor-version"' && marcar OK "product-ms/ avisa su obsolescencia y apunta a /api/catalog/products" || marcar FALLA "product-ms/ avisa su obsolescencia y apunta a /api/catalog/products" "$(echo "$cab" | head -1)"

echo "Gateway privado (API key)"
pedir GET https://localhost:7022/; esperado 401 "sin API key → 401"
pedir GET https://localhost:7022/ "" "apiKey: una-clave-falsa"; esperado 401 "API key falsa → 401"
pedir GET https://localhost:7022/ "" "apiKey: b92b0bdf-da95-42a8-a2b1-780ca461aaf3"; esperado 200 "API key válida → 200"

total=$((ok+falla+omitida))
echo; printf 'Resultado: %d/%d OK' "$ok" "$total"; [ "$falla" -gt 0 ] && printf ', %d FALLA' "$falla"; [ "$omitida" -gt 0 ] && printf ', %d OMITIDA' "$omitida"; echo
[ "$falla" -eq 0 ]
