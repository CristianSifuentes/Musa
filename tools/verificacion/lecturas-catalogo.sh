#!/usr/bin/env bash
# Lecturas de la tienda MIENTRAS entran pedidos: el escenario Q3 de docs/musa-v2/26-cqrs-catalogo.md.
#
#   tools/verificacion/lecturas-catalogo.sh [ETIQUETA]     ETIQUETA: qué se mide («antes», «despues»…)
#
# Una vuelta de calentamiento que no cuenta y VUELTAS (3) que sí. En cada una, a la vez y por el gateway público:
#   · LECTURAS (3000) de /api/shop/products con HILOS_L (25) hilos
#   · PEDIDOS (1000) de un producto propio con stock de sobra, con HILOS_P (25) hilos
# El resultado es la mediana de los p95 de las vueltas. Solo cuentan las lecturas hechas con pedidos en curso: si los
# pedidos acaban antes, las demás se descartan y se dice cuántas quedaron.
# No compara con nada: escribe la evidencia, y el umbral (30 % menos que «antes») se aplica entre dos corridas.
# Falla (1) si hay algún 5xx o algún pedido no se crea. El producto de prueba se retira al terminar.
set -u
cd "$(dirname "$0")/../.."
ETIQUETA=${1:-sin-etiqueta}
RESUMEN=$(mktemp)
for p in 7283 60330 60350; do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' --max-time 5 https://localhost:$p/health)" = 200 ] || { echo "El puerto $p no responde: levanta el sistema con tools/verificacion/levantar.sh"; exit 2; }
done
ETIQUETA="$ETIQUETA" LECTURAS=${LECTURAS:-3000} PEDIDOS=${PEDIDOS:-1000} HILOS_L=${HILOS_L:-25} HILOS_P=${HILOS_P:-25} VUELTAS=${VUELTAS:-3} RESUMEN=$RESUMEN python3 -I - <<'PY'
import http.client as http_client, json, os, random, ssl, statistics, sys, threading, time
from urllib.parse import urlsplit
from concurrent.futures import ThreadPoolExecutor
E = os.environ; GW = "https://localhost:7283"
L, P, HL, HP, V = (int(E[k]) for k in ("LECTURAS", "PEDIDOS", "HILOS_L", "HILOS_P", "VUELTAS"))
ctx = ssl.create_default_context(); ctx.check_hostname = False; ctx.verify_mode = ssl.CERT_NONE   # certificados de desarrollo
# Cada hilo reutiliza su conexión, como un navegador. La primera versión abría una por petición: eran unos 20 ms de cifrado que
# tapaban lo que se quería medir (hasta /health tardaba 22 ms). Sus dos corridas del 01/01/2027 no sirven para comparar.
local = threading.local()
def http(metodo, url, cuerpo=None, cab=None):
    s = urlsplit(url); abiertas = local.__dict__.setdefault("conexiones", {})
    datos = None if cuerpo is None else json.dumps(cuerpo).encode(); t = time.perf_counter()
    for intento in range(2):   # una conexión que el servidor cerró por inactiva se abre otra vez
        con = abiertas.get(s.netloc) or abiertas.setdefault(s.netloc, http_client.HTTPSConnection(s.netloc, context=ctx, timeout=60))
        try:
            con.request(metodo, s.path, datos, {"Content-Type": "application/json", **(cab or {})}); r = con.getresponse()
            return r.status, r.read(), t, time.perf_counter()
        except Exception as e: con.close(); abiertas.pop(s.netloc, None); error = e
    return 0, str(error).encode(), t, time.perf_counter()
def p(v, q): return round(sorted(v)[max(0, int(len(v) * q) - 1)] * 1000, 1)

marca = time.strftime("%H%M%S") + str(random.randint(100, 999))
c, d, *_ = http("POST", f"{GW}/api/catalog/products", {"productCode": f"LC-{marca}", "name": f"Lecturas {marca}", "categoryId": 1, "price": 10, "stock": P * (V + 1)})
if c != 201: print("No se pudo crear el producto:", c, d[:200]); sys.exit(1)
pid = json.loads(d)["productId"]
for _ in range(90):
    if http("GET", f"https://localhost:60350/api/sales/copies/products/{pid}")[0] == 200: break
    time.sleep(1)
else: print("El producto no llegó a Sales en 90 s"); sys.exit(1)

cuerpo = {"customerId": 2, "branchId": 1, "employeeId": 1, "lines": [{"productId": pid, "quantity": 1}]}
vueltas = []; malos = 0
for v in range(V + 1):
    with ThreadPoolExecutor(HL) as exl, ThreadPoolExecutor(HP) as exp:
        fp = [exp.submit(http, "POST", f"{GW}/api/sales/orders", cuerpo, {"Idempotency-Key": f"lec-{marca}-{v}-{i}"}) for i in range(P)]
        fl = [exl.submit(http, "GET", f"{GW}/api/shop/products") for _ in range(L)]
        ped = [f.result() for f in fp]; lec = [f.result() for f in fl]
    fin = max(r[3] for r in ped)
    dentro = [r[3] - r[2] for r in lec if r[3] <= fin]
    mal_l = [r[0] for r in lec if r[0] != 200]; mal_p = [r[0] for r in ped if r[0] != 201]
    fila = {"lecturas_con_pedidos": len(dentro), "p50_ms": p(dentro, .5), "p95_ms": p(dentro, .95), "p99_ms": p(dentro, .99),
            "pedidos_p95_ms": p([r[3] - r[2] for r in ped], .95), "segundos_pedidos": round(fin - min(r[2] for r in ped), 1),
            "lecturas_mal": len(mal_l), "pedidos_mal": len(mal_p), "codigos_mal": sorted(set(mal_l + mal_p))}
    print(("  calentamiento " if v == 0 else f"  vuelta {v}      "), json.dumps(fila), flush=True)
    malos += len(mal_l) + len(mal_p)
    if v: vueltas.append(fila)
http("POST", f"{GW}/api/catalog/products/{pid}/retire")
res = {"etiqueta": E["ETIQUETA"], "conexiones": "reutilizadas", "lecturas": L, "pedidos": P, "hilos": [HL, HP], "vueltas": vueltas,
       "p95_mediana_ms": statistics.median(f["p95_ms"] for f in vueltas), "p50_mediana_ms": statistics.median(f["p50_ms"] for f in vueltas), "respuestas_mal": malos}
print(f"  p50 {res['p50_mediana_ms']} ms · p95 {res['p95_mediana_ms']} ms (mediana de {V}) · respuestas mal: {malos}")
json.dump(res, open(E["RESUMEN"], "w")); sys.exit(1 if malos else 0)
PY
ok=$?
[ -s "$RESUMEN" ] || { echo "La medición no terminó"; exit 1; }
source tools/verificacion/evidencia.sh
guardar_evidencia lecturas-catalogo "$ok" "$(cat "$RESUMEN")"; rm -f "$RESUMEN"
exit $ok
