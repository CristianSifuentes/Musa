#!/usr/bin/env bash
# Carga de pedidos de punta a punta por el gateway público, con el sistema levantado (levantar.sh).
#
#   tools/verificacion/carga.sh [N] [HILOS]     N pedidos (1000 por omisión) con HILOS a la vez (25)
#
# Qué demuestra, con un producto propio cuyo stock es exactamente N:
#   1. N pedidos concurrentes se crean todos (201) y el stock llega a 0: ni uno vendido de más ni de menos.
#   2. N/10 reintentos con la misma Idempotency-Key devuelven el mismo pedido (200), sin vender dos veces.
#   3. 20 pedidos más, ya sin stock, se rechazan todos.
#   4. Ciclo de vida: 30 % se pagan, un tercio de esos se despachan y completan, y 20 % de los no pagados se cancelan.
#      Cada cancelación devuelve su unidad a Catalog por evento (OrderCancelled): el stock final debe ser igual a las cancelaciones.
#   5. Cada pedido quedó en el estado esperado, los outbox están vacíos y no hay nada en las colas de muertos.
#   6. Ninguna llamada, tampoco una lectura, recibe un error de servidor (5xx), y el p95 al crear es menor que P95_MS (2000).
#   7. Vault recibe como mucho VAULT_MAX (100) peticiones en toda la corrida (D25, D26): no está en el camino de cada petición.
# Es el escenario C1 de docs/musa-v2/15-carga-1000-pedidos.md: sus umbrales se fijaron antes de medir.
# Deja un archivo de evidencia en tools/verificacion/evidencia/.
set -u
cd "$(dirname "$0")/../.."
N=${1:-1000}; HILOS=${2:-25}; P95_MS=${P95_MS:-2000}; VAULT_MAX=${VAULT_MAX:-100}
GW=https://localhost:7283
sql_base() { docker exec musa-v2-sqlserver bash -c "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" -d $1 -h -1 -W -Q \"SET NOCOUNT ON; $2\"" 2>/dev/null | head -1 | tr -d ' \r'; }
pendientes_outbox() {
  local mysql mongo cat cli ven
  mysql=$(docker exec MySql mysql -umusaUser -pmusaPassword musa -N -e "SELECT COUNT(*) FROM Outbox WHERE PublishedUtc IS NULL" 2>/dev/null)
  mongo=$(docker exec MongoDb mongosh -u musaUser -p musaPassword --authenticationDatabase admin --quiet musa \
    --eval "print(db.EventsOrders.countDocuments({'Outbox':{\$exists:true},'Outbox.PublishedUtc':null}))" 2>/dev/null)
  cat=$(sql_base musa_catalog "SELECT COUNT(*) FROM dbo.Outbox WHERE PublishedUtc IS NULL")
  cli=$(sql_base musa_customers "SELECT COUNT(*) FROM dbo.Outbox WHERE PublishedUtc IS NULL")
  ven=$(docker exec MongoDb mongosh -u musaUser -p musaPassword --authenticationDatabase admin --quiet musa \
    --eval "print(db.EventsSales.countDocuments({'Outbox':{\$exists:true},'Outbox.PublishedUtc':null}))" 2>/dev/null)
  echo "$((${mysql:-99} + ${mongo:-99} + ${cat:-99} + ${cli:-99} + ${ven:-99}))"
}

for p in 7283 60330 60350; do
  [ "$(curl -sk -o /dev/null -w '%{http_code}' --max-time 5 https://localhost:$p/health)" = 200 ] || { echo "El puerto $p no responde: levanta el sistema con tools/verificacion/levantar.sh"; exit 2; }
done

vault_peticiones() { docker exec vault sh -c 'wget -qO- --header "X-Vault-Token: $VAULT_TOKEN" "http://127.0.0.1:8200/v1/sys/metrics?format=prometheus"' 2>/dev/null | sed -n 's/^vault_core_handle_request_count //p'; }
vault_antes=$(vault_peticiones)
RESUMEN=$(mktemp)
N=$N HILOS=$HILOS GW=$GW P95_MS=$P95_MS RESUMEN=$RESUMEN python3 -I - <<'PY'
import json, os, random, ssl, statistics, sys, threading, time, urllib.request, urllib.error
from concurrent.futures import ThreadPoolExecutor
N, HILOS, GW, P95_MS = int(os.environ["N"]), int(os.environ["HILOS"]), os.environ["GW"], int(os.environ["P95_MS"])
errores_servidor = []; _cerrojo = threading.Lock()   # cada 5xx, de cualquier llamada (umbral del escenario: 0)
primer_error = {}   # la traza completa del primer 5xx: para diagnosticar con evidencia, no con suposiciones
ctx = ssl.create_default_context(); ctx.check_hostname = False; ctx.verify_mode = ssl.CERT_NONE   # certificados de desarrollo
def http(metodo, url, cuerpo=None, cabeceras=None, intentos=4):
    for i in range(intentos):
        req = urllib.request.Request(url, method=metodo, data=None if cuerpo is None else json.dumps(cuerpo).encode(),
                                     headers={"Content-Type": "application/json", **(cabeceras or {})})
        t = time.perf_counter()
        try:
            with urllib.request.urlopen(req, context=ctx, timeout=60) as r:
                return r.status, json.loads(r.read() or b"null"), time.perf_counter() - t
        except urllib.error.HTTPError as e:
            cuerpo_err = e.read()
            if e.code == 409 and b"en curso" in cuerpo_err and i < intentos - 1: time.sleep(0.5 * (i + 1)); continue   # la misma clave aún en vuelo
            try: d = json.loads(cuerpo_err or b"null")
            except ValueError: d = cuerpo_err.decode(errors="replace")[:200]
            if e.code >= 500:
                with _cerrojo:
                    errores_servidor.append(f"{metodo} {url.replace(GW, '')} → {e.code}: {str(d)[:160]}")
                    primer_error.setdefault("traza", cuerpo_err.decode(errors="replace")[:6000])
            return e.code, d, time.perf_counter() - t
        except Exception as e:   # red: se cuenta como falla, no se oculta
            if i == intentos - 1: return 0, str(e)[:200], time.perf_counter() - t
            time.sleep(0.5)
marca = time.strftime("%H%M%S") + str(random.randint(100, 999))
fallas = []
def falla(t): fallas.append(t); print("  FALLA ", t, flush=True)

# 1 · producto propio con stock exacto, y esperar a que llegue a la copia de Sales
c, p, _ = http("POST", f"{GW}/api/catalog/products", {"productCode": f"CG-{marca}", "name": f"Carga {marca}", "categoryId": 1, "price": 10, "stock": N})
if c != 201: print("No se pudo crear el producto:", c, p); sys.exit(1)
pid = p["productId"]; print(f"== Producto {pid} con stock {N}; esperando su copia en Sales", flush=True)
for _ in range(90):
    if http("GET", f"https://localhost:60350/api/sales/copies/products/{pid}")[0] == 200: break
    time.sleep(1)
else: print("El producto no llegó a la copia de Sales en 90 s"); sys.exit(1)

cuerpo = {"customerId": 2, "branchId": 1, "employeeId": 1, "lines": [{"productId": pid, "quantity": 1}]}
def pedido(i): return i, *http("POST", f"{GW}/api/sales/orders", cuerpo, {"Idempotency-Key": f"carga-{marca}-{i}"})

# 2 · N pedidos a la vez
print(f"== {N} pedidos con {HILOS} hilos", flush=True); t0 = time.perf_counter()
with ThreadPoolExecutor(HILOS) as ex: res = list(ex.map(pedido, range(N)))
dur = time.perf_counter() - t0
ids = {}; lat = []
for i, c, d, s in res:
    lat.append(s)
    if c == 201: ids[i] = d["orderId"]
    else: falla(f"pedido {i}: {c} {str(d)[:150]}")
print(f"  creados {len(ids)} de {N} en {dur:.1f} s · {N/dur:.0f} pedidos/s · p50 {statistics.median(lat)*1000:.0f} ms · p95 {sorted(lat)[int(len(lat)*.95)-1]*1000:.0f} ms", flush=True)
if len(set(ids.values())) != len(ids): falla("hay orderId repetidos entre pedidos distintos")

# 3 · reintentos con la misma clave: mismo pedido, sin vender otra vez
muestra = random.sample(sorted(ids), min(len(ids), N // 10))
with ThreadPoolExecutor(HILOS) as ex: rep = list(ex.map(pedido, muestra))
malos = [(i, c) for i, c, d, _ in rep if c != 200 or d.get("orderId") != ids[i]]
print(f"  reintentos con la misma Idempotency-Key: {len(rep) - len(malos)} de {len(rep)} devolvieron el mismo pedido", flush=True)
for i, c in malos[:5]: falla(f"reintento {i}: {c}")
if malos: falla(f"{len(malos)} reintentos no devolvieron el mismo pedido")

# 4 · sin stock: 20 pedidos más deben rechazarse
with ThreadPoolExecutor(10) as ex: extra = list(ex.map(pedido, range(N, N + 20)))
aceptados = [c for _, c, _, _ in extra if 200 <= c < 300]
# Si algún pedido inicial falló, su unidad sigue libre y un «extra» puede comprarla con todo derecho. La sobreventa es
# vender más de N en total, no que se acepte un extra (defecto corregido tras la corrida 20261230-095328, verificado en las bases).
vendidos = len(ids) + len(aceptados)
print(f"  pedidos extra: {20 - len(aceptados)} rechazados y {len(aceptados)} aceptados (quedaban {N - len(ids)} unidades) · códigos {sorted({c for _, c, _, _ in extra})}", flush=True)
if vendidos > N: falla(f"se vendieron {vendidos} con stock {N}: sobreventa")
if len(aceptados) != min(20, N - len(ids)): falla(f"{len(aceptados)} extras aceptados, quedaban {N - len(ids)} unidades")
c, d, _ = http("GET", f"{GW}/api/catalog/products/{pid}")
stock_tras_venta = d.get("stock") if c == 200 else None
print(f"  stock tras vender: {stock_tras_venta} (esperado {N - vendidos})", flush=True)
if stock_tras_venta != N - vendidos: falla(f"stock tras vender {stock_tras_venta}, esperado {N - vendidos}")

# 5 · ciclo de vida
orden = sorted(ids); random.shuffle(orden)
pagar = orden[: int(len(orden) * .30)]; completar = pagar[: len(pagar) // 3]
cancelar = orden[len(pagar): len(pagar) + int(len(orden) * .20)]
esperado = {i: "Created" for i in ids}
def paso(args):
    i, accion, cuerpo = args
    c, d, _ = http("POST", f"{GW}/api/sales/orders/{ids[i]}/{accion}", cuerpo)
    return i, accion, c, d
def fase(nombre, lista, accion, cuerpo, estado):
    with ThreadPoolExecutor(HILOS) as ex: r = list(ex.map(paso, [(i, accion, cuerpo(i)) for i in lista]))
    ok = 0
    for i, a, c, d in r:
        if c == 200: ok += 1; esperado[i] = estado
        else: falla(f"{a} del pedido {ids[i]}: {c} {str(d)[:120]}")
    print(f"  {nombre}: {ok} de {len(lista)}", flush=True)
print("== Ciclo de vida", flush=True)
fase("pagados", pagar, "pay", lambda i: None, "Paid")
fase("despachados", completar, "dispatch", lambda i: {"trackingNumber": f"GUIA-{marca}-{i}"}, "Dispatched")
fase("completados", completar, "complete", lambda i: None, "Completed")
fase("cancelados", cancelar, "cancel", lambda i: {"reason": "Prueba de carga"}, "Cancelled")

# 6 · cada cancelación devuelve su unidad por evento: el stock debe llegar a las cancelaciones
canceladas = sum(1 for e in esperado.values() if e == "Cancelled"); objetivo = N - vendidos + canceladas
lecturas_fallidas = 0
for _ in range(120):
    c, d, _ = http("GET", f"{GW}/api/catalog/products/{pid}")
    if c == 200 and isinstance(d, dict): stock = d.get("stock")
    else: stock = None; lecturas_fallidas += 1; print(f"  lectura del stock: {c} {str(d)[:100]}", flush=True)
    if stock == objetivo: break
    time.sleep(1)
if lecturas_fallidas: falla(f"{lecturas_fallidas} lecturas del producto por el gateway fallaron")
print(f"  stock final: {stock} (esperado {objetivo}: lo no vendido más las {canceladas} cancelaciones)", flush=True)
if stock != objetivo: falla(f"stock final {stock}, esperado {objetivo}")

# 7 · leer los N pedidos y comparar su estado
def leer(i): c, d, _ = http("GET", f"{GW}/api/sales/orders/{ids[i]}"); return i, c, d
with ThreadPoolExecutor(HILOS) as ex: leidos = list(ex.map(leer, ids))
distintos = [(i, c, (d or {}).get("status") if isinstance(d, dict) else d) for i, c, d in leidos if c != 200 or d.get("status") != esperado[i]]
cuenta = {}
for _, _, d in leidos:
    if isinstance(d, dict): cuenta[d.get("status")] = cuenta.get(d.get("status"), 0) + 1
print(f"  estados leídos: {cuenta} · coinciden {len(leidos) - len(distintos)} de {len(leidos)}", flush=True)
for i, c, s in distintos[:5]: falla(f"pedido {ids[i]}: {c} estado {s}, esperado {esperado[i]}")
if distintos: falla(f"{len(distintos)} pedidos con un estado distinto del esperado")

# 8 · umbrales de servicio del escenario C1
p95 = round(sorted(lat)[int(len(lat) * .95) - 1] * 1000)
print(f"  p95 al crear: {p95} ms (umbral {P95_MS}) · errores de servidor (5xx): {len(errores_servidor)} (umbral 0)", flush=True)
if p95 >= P95_MS: falla(f"p95 al crear {p95} ms, umbral {P95_MS}")
for e in errores_servidor[:5]: print("   ", e, flush=True)
if errores_servidor: falla(f"{len(errores_servidor)} respuestas 5xx")

json.dump({"pedidos": N, "hilos": HILOS, "producto": pid, "creados": len(ids), "segundos": round(dur, 1),
           "pedidos_por_segundo": round(N / dur, 1), "p50_ms": round(statistics.median(lat) * 1000),
           "p95_ms": p95, "umbral_p95_ms": P95_MS, "errores_servidor": len(errores_servidor), "muestra_errores_servidor": errores_servidor[:5], "primer_error_completo": primer_error.get("traza"), "fallas": fallas[:20], "reintentos_misma_clave": len(rep),
           "rechazados_sin_stock": 20 - len(aceptados), "extras_aceptados": len(aceptados), "vendidos": vendidos, "estados": cuenta, "stock_final": stock, "stock_esperado": objetivo,
           "fallas_http": len(fallas)}, open(os.environ["RESUMEN"], "w"))
sys.exit(1 if fallas else 0)
PY
py=$?
[ -s "$RESUMEN" ] || { echo "La carga no terminó (código $py)"; exit 1; }

echo "== Mensajería"
for _ in $(seq 1 60); do [ "$(pendientes_outbox)" = 0 ] && break; sleep 1; done
outbox=$(pendientes_outbox)
muertos=$(tools/operacion/cola-muertos.sh listar | sed -n 's/^Total en colas de muertos: //p')
echo "  pendientes en outbox: $outbox · en colas de muertos: ${muertos:-?}"
vault_despues=$(vault_peticiones); vault=$(( ${vault_despues:-0} - ${vault_antes:-0} ))
[ -n "$vault_antes" ] && [ -n "$vault_despues" ] || vault=-1
echo "== Vault: $vault peticiones durante la corrida (umbral $VAULT_MAX)"

ok=1; [ "$py" = 0 ] && [ "$outbox" = 0 ] && [ "${muertos:-1}" = 0 ] && [ "$vault" -ge 0 ] && [ "$vault" -le "$VAULT_MAX" ] && ok=0
[ "$vault" -gt "$VAULT_MAX" ] && echo "  FALLA  Vault recibió $vault peticiones, umbral $VAULT_MAX"
source tools/verificacion/evidencia.sh
guardar_evidencia carga "$ok" "$(python3 -I -c 'import json,sys;d=json.load(open(sys.argv[1]));d.update(outbox_pendientes=int(sys.argv[2]),colas_de_muertos=int(sys.argv[3]),vault_peticiones=int(sys.argv[4]),umbral_vault=int(sys.argv[5]));print(json.dumps(d))' "$RESUMEN" "$outbox" "${muertos:-99}" "$vault" "$VAULT_MAX")"
rm -f "$RESUMEN"
[ "$ok" = 0 ] && echo "Resultado: carga OK" || echo "Resultado: FALLA"
exit $ok
