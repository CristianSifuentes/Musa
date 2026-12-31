#!/usr/bin/env python3
"""La compra de la tienda en vivo (18-tienda.md, fase 3; escenarios O2, O3 y O4), con el sistema levantado.

Compra desde fuera, con el código de comprador, como lo haría la web. Al terminar cancela sus pedidos, retira sus clientes y
comprueba que las unidades volvieron. Sale con 1 si algo no es como debe. Deja evidencia en tools/verificacion/evidencia/.

  tools/tienda/compras.py            20 compras nuevas y 20 duelos por la pieza única
  tools/tienda/compras.py 5          lo mismo, con 5
"""
import concurrent.futures as cf, datetime, json, pathlib, re, ssl, subprocess, sys, time, urllib.error, urllib.parse, urllib.request, uuid

RAIZ = pathlib.Path(__file__).resolve().parents[2]
N = int(sys.argv[1]) if len(sys.argv) > 1 else 20
GW, UNICA, VARIAS, P95_MS = "https://localhost:7283", "PINT-101", "ILUS-101", 4000
TLS = ssl._create_unverified_context()   # el certificado de desarrollo de .NET
CORRIDA = f"{int(time.time())}"
ok, fallas, pedidos, correos = 0, [], set(), set()


class SinRedirigir(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a): return None


ABRIR = urllib.request.build_opener(urllib.request.HTTPSHandler(context=TLS), SinRedirigir()).open


def pedir(metodo, ruta, cuerpo=None, fuera=True, clave=None):
    h = {"Content-Type": "application/json"}
    if fuera: h |= {"X-Forwarded-For": "203.0.113.9", "Cookie": f"musa_acceso={PASE}"}
    if clave: h["Idempotency-Key"] = clave
    r = urllib.request.Request(GW + ruta, None if cuerpo is None else json.dumps(cuerpo).encode(), h, method=metodo)
    try:
        with ABRIR(r, timeout=40) as x: estado, texto = x.status, x.read()
    except urllib.error.HTTPError as x: estado, texto = x.code, x.read()
    return estado, (json.loads(texto) if texto[:1] in (b"{", b"[") else None)


def entrar():
    codigo = re.search(r"^MUSA_CODIGO_TIENDA=(.+)$", (RAIZ / ".env").read_text(), re.M)[1].strip()
    r = urllib.request.Request(GW + "/entrar", urllib.parse.urlencode({"codigo": codigo}).encode(), {"X-Forwarded-For": "203.0.113.9"})
    try: ABRIR(r, timeout=20)
    except urllib.error.HTTPError as x: return re.search(r"musa_acceso=([^;]+)", x.headers.get("Set-Cookie", ""))[1]
    sys.exit("El código de comprador no abre la tienda")


def comprobar(que, bien, detalle=""):
    global ok
    if bien: ok += 1
    else: fallas.append(que); print(f"  FALLA  {que} {detalle}")


def pieza(codigo): return pedir("GET", f"/api/shop/products/{codigo}")[1]


def comprar(correo, codigo, total, cantidad=1, clave=None):
    correos.add(correo)
    e, c = pedir("POST", "/api/shop/orders", {"firstName": "E2E", "lastName": "Tienda", "email": correo, "street": "Av. Arte 1", "city": "Puebla",
        "countryId": MEXICO, "lines": [{"code": codigo, "quantity": cantidad}], "expectedTotal": total}, clave=clave or str(uuid.uuid4()))
    if e == 200: pedidos.add(c["orderId"])
    return e, c


def hasta(condicion, segundos=30):
    limite = time.time() + segundos
    while time.time() < limite:
        if condicion(): return True
        time.sleep(.3)
    return False


def cancelar(numero):
    e, _ = pedir("POST", f"/api/sales/orders/{numero}/cancel", {"reason": "Prueba de la tienda"}, fuera=False)
    pedidos.discard(numero)
    return e


def correo(i): return f"e2e-tienda-{CORRIDA}-{i}@ejemplo.com"


PASE = entrar()
MEXICO = next(p["id"] for p in pedir("GET", "/api/shop/countries")[1] if p["name"] == "México")
antes = {c: pieza(c) for c in (UNICA, VARIAS)}
precio = antes[VARIAS]["price"]
if antes[UNICA]["stock"] != 1: sys.exit(f"{UNICA} tiene {antes[UNICA]['stock']} unidades y tiene que tener 1: cancela su pedido en Musa Web")
tiempos, duelos = [], 0
try:
    print("== Una compra, y su seguimiento")
    e, c = comprar(correo("a"), VARIAS, precio * 2, 2)
    comprobar("comprar 2 láminas", e == 200, f"{e} {c}")
    if e != 200: raise SystemExit
    uno, firma = c["orderId"], c["signature"]
    comprobar("bajan 2 unidades", pieza(VARIAS)["stock"] == antes[VARIAS]["stock"] - 2)
    e, s = pedir("GET", f"/api/shop/orders/{uno}/{firma}")
    comprobar("el seguimiento muestra lo comprado", e == 200 and s["lines"] == [{"code": VARIAS, "name": antes[VARIAS]["name"], "quantity": 2, "unitPrice": precio}], f"{e} {s}")
    comprobar("no enseña correo, calle ni cliente", not re.search(r"@|Av\. Arte|customer", json.dumps(s)))
    comprobar("el operador lo ve en la lista", hasta(lambda: any(o["orderId"] == uno for o in pedir("GET", "/api/sales/orders?pageSize=20", fuera=False)[1]["items"])))
    ajeno = [pedir("GET", f"/api/shop/orders/{n}/{f}") for n, f in ((uno, "0" * 32), (uno - 1, firma), (999999999, firma))]
    comprobar("sin la firma, un pedido ajeno es como uno inexistente", all(a[0] == 404 and a[1]["title"] == ajeno[0][1]["title"] for a in ajeno), ajeno)

    print("== Repetir")
    clave = str(uuid.uuid4())
    with cf.ThreadPoolExecutor(4) as h: r = [f.result() for f in [h.submit(comprar, correo("b"), VARIAS, precio, 1, clave) for _ in range(4)]]
    comprobar("4 clics a la vez de alguien nuevo: un solo pedido", {x[0] for x in r} == {200} and len({x[1]["orderId"] for x in r}) == 1, r)
    comprobar("y baja una sola unidad", pieza(VARIAS)["stock"] == antes[VARIAS]["stock"] - 3)
    e, c = comprar(correo("a").upper(), VARIAS, precio)
    comprobar("el mismo correo compra otra vez", e == 200 and c["orderId"] != uno, f"{e} {c}")
    if e == 200:
        cliente = lambda n: pedir("GET", f"/api/sales/orders/{n}", fuera=False)[1]["customerId"]
        comprobar("y es el mismo cliente", cliente(uno) == cliente(c["orderId"]))

    print("== Lo que no se vende")
    for que, codigo, total, cantidad in (("un original de SQLDeep", "PINT-001", 2299.99, 1), ("más de 10", VARIAS, precio * 11, 11)):
        e, c = comprar(correo("a"), codigo, total, cantidad)
        comprobar(f"no se vende {que}", e == 400 and "Lines" in c["errors"], f"{e} {c}")
    e, c = comprar(correo("a"), VARIAS, precio - 1)
    comprobar("con otro precio no se compra, y se dice el bueno", e == 409 and c["code"] == "price_changed" and c["total"] == precio, f"{e} {c}")
    e, c = comprar(correo("a"), UNICA, antes[UNICA]["price"] * 2, 2)
    comprobar("no hay 2 de una pieza única, y se dice cuál", e == 409 and c["code"] == "sold_out" and c["codes"] == [UNICA], f"{e} {c}")

    print(f"== O3: {N} duelos por la pieza única")
    for i in range(N):
        with cf.ThreadPoolExecutor(2) as h: r = [f.result() for f in [h.submit(comprar, correo(f"duelo-{q}"), UNICA, antes[UNICA]["price"]) for q in "xy"]]
        gana = [x for x in r if x[0] == 200]; pierde = [x for x in r if x[0] == 409 and x[1]["code"] == "sold_out"]
        if len(gana) == 1 and len(pierde) == 1 and pieza(UNICA)["stock"] == 0: duelos += 1
        else: print("   ", r)
        for g in gana: cancelar(g[1]["orderId"])
        if not hasta(lambda: pieza(UNICA)["stock"] == 1): print("    la unidad no volvió"); break
    comprobar("uno gana y el otro sabe que se agotó", duelos == N, f"{duelos} de {N}")

    print(f"== O2: {N} compradores nuevos")
    malas = []
    for i in range(N):
        t = time.time(); e, c = comprar(correo(f"nuevo-{i}"), VARIAS, precio); tiempos.append((time.time() - t) * 1000)
        if e != 200: malas.append((e, c))
    tiempos.sort(); p95 = tiempos[max(0, -(-len(tiempos) * 95 // 100) - 1)]
    print(f"  mediana {tiempos[len(tiempos) // 2]:.0f} ms · p95 {p95:.0f} ms · la más lenta {tiempos[-1]:.0f} ms")
    comprobar("todas se compran", not malas, malas[:3]); comprobar(f"p95 < {P95_MS} ms", p95 < P95_MS)
finally:
    print("== Dejarlo como estaba")
    for n in list(pedidos): cancelar(n)
    for i in sorted({c.lower() for c in correos}):
        for x in pedir("GET", f"/api/customers/customers?search={i}", fuera=False)[1]["items"]:
            pedir("PUT", f"/api/customers/customers/{x['customerId']}", {**x, "isActive": False}, fuera=False)
    comprobar("las unidades volvieron", hasta(lambda: all(pieza(c)["stock"] == antes[c]["stock"] for c in antes)), {c: pieza(c)["stock"] for c in antes})

print(f"Resultado: {ok}/{ok + len(fallas)} como se esperaba" + (f", {len(fallas)} FALLA" if fallas else ""))
ahora = datetime.datetime.now(datetime.timezone.utc)
git = lambda *a: subprocess.run(["git", *a], cwd=RAIZ, capture_output=True, text=True).stdout.strip()
(RAIZ / "tools/verificacion/evidencia" / f"{ahora:%Y%m%d-%H%M%S}-tienda-compras.json").write_text(json.dumps({
    "herramienta": "tienda/compras", "fecha_utc": f"{ahora:%Y-%m-%dT%H:%M:%SZ}", "commit": git("rev-parse", "--short", "HEAD"), "rama": git("branch", "--show-current"),
    "arbol_limpio": not git("status", "--porcelain", "--", "src", "tools"), "resultado": "FALLA" if fallas else "OK", "comprobaciones": ok + len(fallas), "fallas": fallas,
    "O2": {"compras": len(tiempos), "p95_ms": round(p95) if tiempos else None, "max_ms": round(tiempos[-1]) if tiempos else None, "umbral_ms": P95_MS},
    "O3": {"duelos": N, "correctos": duelos}}, ensure_ascii=False, indent=1) + "\n")
sys.exit(1 if fallas else 0)
