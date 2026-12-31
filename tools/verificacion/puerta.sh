#!/usr/bin/env bash
# La puerta exterior (D34, R-puerta-exterior) en vivo: pide al gateway como si viniera de fuera, cambiando solo el nombre
# pedido, y comprueba que lo interno no se ve y que en local todo sigue igual. Solo lee. No necesita Tailscale.
# Con el código de comprador (D37, R-puerta-de-la-tienda) solo existen la tienda y /api/shop.
#   tools/verificacion/puerta.sh        sale con 1 si algo no es como debe
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
G=https://localhost:7283; ok=0; mal=0
# El pase se consigue como lo haría un invitado: enviando el código (D35). El código no se imprime ni va en la línea de comandos.
TARRO=$(mktemp); trap 'rm -f "$TARRO"' EXIT
entrar() {   # $1 la variable de .env; deja el pase en PASE_NUEVO
  : > "$TARRO"; sed -n "s/^$1=/codigo=/p" "$RAIZ/.env" | tr -d '\n' | curl -sk -m 20 -o /dev/null -c "$TARRO" -H 'Host: musa.ejemplo.ts.net' --data-binary @- "$G/entrar"
  PASE_NUEVO=$(awk '$6=="musa_acceso"{print $7}' "$TARRO")
}
entrar MUSA_CODIGO_TIENDA; TIENDA=$PASE_NUEVO; entrar MUSA_CODIGO_ACCESO; PASE=$PASE_NUEVO
[ -n "$TIENDA" ] || { mal=1; echo "  FALLA  el código de comprador de .env no abre la tienda"; }
[ -n "$PASE" ] || { echo "Resultado: el código de .env no abre la puerta, FALLA"; exit 1; }
probar() {   # $1 desde (fuera|reenviado|local), $2 método, $3 ruta, $4 estado, $5 qué: web (la página), json o - (da igual)
  local base=$G cab=(); case "$1" in
    fuera) cab=(-H 'Host: musa.ejemplo.ts.net' -H "Cookie: musa_acceso=$PASE") ;;
    reenviado) cab=(-H 'X-Forwarded-For: 203.0.113.9' -H "Cookie: musa_acceso=$PASE") ;;
    comprador) cab=(-H 'X-Forwarded-For: 203.0.113.9' -H "Cookie: musa_acceso=$TIENDA") ;;
    sinpase) cab=(-H 'Host: musa.ejemplo.ts.net') ;;
    # Como reenvía Codespaces: por http, con el nombre de fuera y diciendo que el visitante venía por https.
    porhttp) base=http://localhost:5187; cab=(-H 'X-Forwarded-Host: musa.ejemplo.app.github.dev' -H 'X-Forwarded-Proto: https' -H "Cookie: musa_acceso=$PASE") ;;
    httpsinpase) base=http://localhost:5187; cab=(-H 'X-Forwarded-Host: musa.ejemplo.app.github.dev' -H 'X-Forwarded-Proto: https') ;;
    pasefalso) cab=(-H 'X-Forwarded-Host: musa.ejemplo.ts.net' -H 'Cookie: musa_acceso=AAAA') ;; esac
  local r estado cuerpo que=otro
  r=$(curl -sk --path-as-is -m 20 -X "$2" ${cab[@]+"${cab[@]}"} -w '\n%{http_code}' "$base$3"); estado=${r##*$'\n'}; cuerpo=${r%$'\n'*}
  case "$cuerpo" in *'<app-root'*) que=web;; '['*|'{'*) que=json;; esac
  if { [ "$4" = - ] || [ "$estado" = "$4" ]; } && { [ "$5" = - ] || [ "$5" = "$que" ] || { [ "$5" = nojson ] && [ "$que" != json ]; }; }; then ok=$((ok+1)); else mal=$((mal+1)); echo "  FALLA  $1 $2 $3: $estado $que (esperado $4 $5)"; fi
}
for d in fuera reenviado porhttp; do
  for ruta in / /orders /countries/new /swagger /Swagger /health-ui /healthchecks-api /order-ms/health-ui /order-ms/order/x \
              /product-ms/health //swagger /%73wagger /api/../swagger; do probar $d GET "$ruta" 200 web; done   # solo la página de la web
  for ruta in /swagger/index.html /swagger/v1/swagger.json /order-ms/swagger/index.html /no-existe.js /..%2f..%2fpackage.json; do probar $d GET "$ruta" 404 -; done
  for ruta in /api/catalog/reservations /api/sales/copies /api/nueva /api; do probar $d GET "$ruta" 404 -; done
  for ruta in /subscribe /order-ms/order/create /; do probar $d POST "$ruta" 404 -; done
  probar $d GET /api/catalog/categories 200 json; probar $d GET /api/organization/countries 200 json
  probar $d GET '/api/customers/customers?pageSize=1' 200 json; probar $d GET '/api/sales/orders?pageSize=1' 200 json; probar $d GET /health 200 json
done
for d in sinpase pasefalso httpsinpase; do   # sin código: ni la web, ni la API, ni lo interno
  for ruta in / /orders /main.js /health /api/catalog/categories /api/sales/orders /swagger/index.html /order-ms/health; do probar $d GET "$ruta" 401 otro; done
  probar $d POST /api/sales/orders 401 otro; probar $d POST /entrar 401 otro
done
# Comprador (D37). Lo del panel, en vacío: una respuesta JSON, aunque sea un error, querría decir que llegó al servicio.
for ruta in products products/PINT-101 countries; do probar comprador GET "/api/shop/$ruta" 200 json; done
for ruta in products/PINT-001 products/NO-EXISTE; do probar comprador GET "/api/shop/$ruta" 404 json; done   # fuera de la colección
for ruta in /api/catalog/products /api/catalog/products/1 /api/catalog/categories /api/customers/customers /api/customers/customer-types \
            /api/organization/countries /api/organization/employees /api/sales/orders /api/sales/orders/201 /api/sales/copies /api/shopx /api/shop/../sales/orders; do
  probar comprador GET "$ruta" 404 otro; done
for ruta in /api/catalog/products/999999999/price /api/catalog/products/999999999/stock /api/customers/customers/999999999; do probar comprador PUT "$ruta" 404 otro; done
for ruta in /api/sales/orders /api/customers/customers /api/catalog/products/999999999/retire /api/sales/orders/999999999/pay /subscribe; do probar comprador POST "$ruta" 404 otro; done
for ruta in /health /swagger/index.html /order-ms/health /health-ui; do probar comprador GET "$ruta" - nojson; done
n=$(curl -sk -m 20 -H 'X-Forwarded-For: 203.0.113.9' -H "Cookie: musa_acceso=$TIENDA" "$G/api/shop/products" | jq 'length' 2>/dev/null)
if [ "$n" = "$(jq '.products|length' "$RAIZ/tools/tienda/coleccion.json")" ]; then ok=$((ok+1)); else mal=$((mal+1)); echo "  FALLA  la tienda enseña ${n:-0} piezas"; fi
n=$(curl -sk -m 20 "$G/api/shop/countries" | jq 'length' 2>/dev/null)
if [ "$n" = 12 ]; then ok=$((ok+1)); else mal=$((mal+1)); echo "  FALLA  la tienda envía a ${n:-0} países (son los 12 originales)"; fi
probar reenviado GET /api/shop/products 404 otro; probar sinpase GET /api/shop/products 401 otro; probar local GET /api/shop/products 200 json
probar local GET / 200 web; probar local GET /orders 200 web; probar local GET /swagger/index.html 200 -; probar local GET /health-ui 200 -
probar local GET /order-ms/health 200 json; probar local GET /api/sales/copies 404 -; probar local GET /api/catalog/categories 200 json
echo "Resultado: $ok/$((ok+mal)) como se esperaba$( [ $mal -gt 0 ] && echo ", $mal FALLA")"; [ $mal -eq 0 ]
