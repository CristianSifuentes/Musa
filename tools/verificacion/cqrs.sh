#!/usr/bin/env bash
# CQRS en el catálogo: escenarios Q1, Q2, Q4, Q5 y Q6 de docs/musa-v2/26-cqrs-catalogo.md, con el sistema levantado.
#   tools/verificacion/cqrs.sh
# Detiene y vuelve a arrancar Catalog.Api.Write y Catalog.Api.Read: no lo corras mientras alguien usa Musa.
# Q3 (velocidad bajo carga) es lecturas-catalogo.sh; Q7 y Q8, verificar.sh.
set -u
cd "$(dirname "$0")/../.."
G=https://localhost:7283; W=https://localhost:60330/api/catalog; R=https://localhost:60332/api/catalog; VISITAS=200
fallas=0; falla() { echo "  FALLA  $1"; fallas=$((fallas+1)); }
apagar() { pkill -f "net10.0/$1\$"; pkill -f "$1 --launch-profile"; sleep 2; }
volver() { tools/verificacion/levantar.sh > /dev/null 2>&1 || falla "el sistema no volvió"; }
mirar() { # imprime «correctas máximo_ms»: una visita correcta es un 200 con las 24 piezas
  python3 -I - "$G" "$VISITAS" <<'PY'
import json, ssl, sys, time, urllib.request
ctx = ssl.create_default_context(); ctx.check_hostname = False; ctx.verify_mode = ssl.CERT_NONE   # certificados de desarrollo
bien, peor = 0, 0
for _ in range(int(sys.argv[2])):
    t = time.perf_counter()
    try: bien += len(json.load(urllib.request.urlopen(sys.argv[1] + "/api/shop/products", context=ctx, timeout=15))) == 24
    except Exception: pass
    peor = max(peor, time.perf_counter() - t)
print(bien, round(peor * 1000))
PY
}

echo "== Q1 · Write apagado, se mira la tienda"
apagar Musa.Services.Catalog.Api.Write
[ "$(curl -sk -o /dev/null -w '%{http_code}' --max-time 5 $W/categories)" = 000 ] || falla "Write seguía encendido: la prueba no vale"
read -r q1 q1ms <<< "$(mirar)"; echo "  $q1 de $VISITAS visitas correctas · la más lenta, $q1ms ms"; [ "$q1" = $VISITAS ] || falla "Q1"
volver

echo "== Q2 · Read apagado, se mira la tienda"
apagar Musa.Services.Catalog.Api.Read
[ "$(curl -sk -o /dev/null -w '%{http_code}' --max-time 5 $R/products)" = 000 ] || falla "Read seguía encendido: la prueba no vale"
read -r q2 q2ms <<< "$(mirar)"; echo "  $q2 de $VISITAS visitas correctas · la más lenta, $q2ms ms"; [ "$q2" = $VISITAS ] || falla "Q2"
volver

echo "== Q4 · De guardar en Write a verlo en Read (100 cambios)"
q4=$(W=$W R=$R python3 -I - <<'PY'
import json, os, random, ssl, time, urllib.request
ctx = ssl.create_default_context(); ctx.check_hostname = False; ctx.verify_mode = ssl.CERT_NONE   # certificados de desarrollo
def http(m, u, c=None):
    r = urllib.request.Request(u, method=m, data=None if c is None else json.dumps(c).encode(), headers={"Content-Type": "application/json"})
    return json.load(urllib.request.urlopen(r, context=ctx, timeout=30))
W, R = os.environ["W"], os.environ["R"]
p = http("POST", W + "/products", {"productCode": f"Q4-{random.randint(10**6, 10**7)}", "name": "Retraso CQRS", "categoryId": 1, "price": 1, "stock": 1})["productId"]
time.sleep(4); v = []
for i in range(100):
    time.sleep(random.random())   # que no caiga siempre en el mismo momento del relevo
    http("PUT", f"{W}/products/{p}/price", {"price": i + 2}); t = time.perf_counter()
    while http("GET", f"{R}/products/{p}")["price"] != i + 2 and time.perf_counter() - t < 30: time.sleep(.02)
    v.append(time.perf_counter() - t)
http("POST", f"{W}/products/{p}/retire"); v.sort()
print(round(v[49] * 1000), round(v[94] * 1000), round(v[-1] * 1000))
PY
); read -r q4_p50 q4_p95 q4_max <<< "$q4"
echo "  p50 $q4_p50 ms · p95 $q4_p95 ms · máximo $q4_max ms (umbral del p95: 2000)"; [ "${q4_p95:-9999}" -le 2000 ] || falla "Q4"

echo "== Q6 · La vista dice que hay, y ya no queda"
mongo() { docker exec MongoDb mongosh -u musaUser -p musaPassword --authenticationDatabase admin --quiet musa_catalog_read --eval "$1"; }
agotada=$(curl -sk $G/api/shop/products | python3 -I -c 'import json,sys; print(*next(((p["code"], p["price"]) for p in json.load(sys.stdin) if p["stock"]==0), ()))')
read -r codigo precio <<< "$agotada"
if [ -z "${codigo:-}" ]; then falla "no hay ninguna pieza agotada con qué probar"; q6=sin-probar; else
  mongo "db.Products.updateOne({ProductCode:'$codigo'},{\$set:{Stock:5,Version:Long.fromNumber(0)}})" > /dev/null   # Version 0: reconstruir la corrige
  visto=$(curl -sk $G/api/shop/products/$codigo | grep -oE '"stock":[0-9]+')
  pais=$(curl -sk $G/api/shop/countries | sed -n 's/^\[{"id":\([0-9]*\).*/\1/p')
  q6=$(curl -sk -X POST $G/api/shop/orders -H 'Content-Type: application/json' -H "Idempotency-Key: q6-$(date +%s)-$RANDOM" \
    -d "{\"email\":\"q6@ejemplo.com\",\"firstName\":\"Prueba\",\"lastName\":\"CQRS\",\"street\":\"Calle 1\",\"city\":\"Puebla\",\"countryId\":$pais,\"lines\":[{\"code\":\"$codigo\",\"quantity\":1}],\"expectedTotal\":$precio}" -w ' %{http_code}')
  echo "  $codigo: la tienda enseña $visto; al comprar: $(echo "$q6" | tail -c 4) $(echo "$q6" | grep -oE '"code":"[a-z_]+"')"
  echo "$visto" | grep -q ':5$' || falla "la vista no enseñaba el dato falso: la prueba no vale"
  { echo "$q6" | grep -q '409$' && echo "$q6" | grep -q sold_out; } || falla "Q6"
  q6=$(echo "$q6" | tail -c 4)
fi
tools/operacion/vista-catalogo.sh reconstruir | sed 's/^/  /'

echo "== Q5 · Read y Write, producto por producto"
q5=$(tools/operacion/vista-catalogo.sh comparar) || falla "Q5"; echo "$q5" | sed 's/^/  /'
negativos=$(docker exec musa-v2-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d musa_catalog -h -1 -W -Q \"SET NOCOUNT ON; SELECT COUNT(*) FROM Products WHERE Stock<0\"" | tr -d '\r ')
[ "$negativos" = 0 ] || falla "hay stock negativo"

source tools/verificacion/evidencia.sh
guardar_evidencia cqrs "$([ $fallas = 0 ] && echo 0 || echo 1)" "{\"q1_correctas\":${q1:-0},\"q1_peor_ms\":${q1ms:-0},\"q2_correctas\":${q2:-0},\"q2_peor_ms\":${q2ms:-0},\"visitas\":$VISITAS,\"q4_p50_ms\":${q4_p50:-0},\"q4_p95_ms\":${q4_p95:-0},\"q4_max_ms\":${q4_max:-0},\"q5\":\"$(echo "$q5" | tail -1)\",\"q6_respuesta\":\"$q6\"}"
[ $fallas = 0 ] && echo "Resultado: CQRS OK" || { echo "Resultado: $fallas FALLA"; exit 1; }
