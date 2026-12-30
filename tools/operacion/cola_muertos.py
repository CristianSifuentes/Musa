# Lógica de tools/operacion/cola-muertos.sh (paso 3.5). Ver el encabezado de ese script.
import os, sys, json, base64, urllib.request, datetime

accion, objetivo = sys.argv[1], sys.argv[2]
API = "http://localhost:15672/api"
AUTH = "Basic " + base64.b64encode(f"{os.environ['RABBIT_USUARIO']}:{os.environ['RABBIT_CLAVE']}".encode()).decode()

def api(metodo, ruta, cuerpo=None):
    req = urllib.request.Request(API + ruta, method=metodo, data=None if cuerpo is None else json.dumps(cuerpo).encode(),
                                 headers={"Authorization": AUTH, "content-type": "application/json"})
    with urllib.request.urlopen(req, timeout=30) as r:
        datos = r.read()
        return json.loads(datos) if datos else None

def colas_de_muertos():
    return [q for q in api("GET", "/queues/%2F") if q["name"].endswith(".dead-letter")]

MAXIMO = 1000   # la API de gestión de RabbitMQ entrega como mucho 1 000 mensajes por llamada

def leer(cola, quitar):
    """Sin quitar: los primeros 1 000 (para mirar). Quitando: TODOS, en vueltas de 1 000, hasta vaciar la cola."""
    if not quitar:
        return api("POST", f"/queues/%2F/{cola}/get", {"count": MAXIMO, "ackmode": "ack_requeue_true", "encoding": "auto"})
    todos = []
    while True:
        lote = api("POST", f"/queues/%2F/{cola}/get", {"count": MAXIMO, "ackmode": "ack_requeue_false", "encoding": "auto"})
        todos += lote
        if len(lote) < MAXIMO: return todos

def resumen(m):
    p = json.loads(m["payload"]); c = p.get("Content") or {}
    clave = next((f"{k}={c[k]}" for k in ("OrderId", "ProductId", "Id", "Email") if k in c), "-")
    muerte = ((m.get("properties") or {}).get("headers") or {}).get("x-death") or [{}]
    d = muerte[0]
    cuando = d.get("time")
    edad = "-" if not cuando else str(datetime.timedelta(seconds=int(datetime.datetime.now().timestamp() - cuando)))
    return {"id": p.get("MessageIdentifier", "?"), "nombre": p.get("Name", "?"), "version": p.get("Version") or 1,
            "clave": clave, "origen": f"{d.get('exchange', '?')} · {','.join(d.get('routing-keys', ['?']))} → {d.get('queue', '?')}",
            "motivo": d.get("reason", "?"), "veces": d.get("count", 1), "edad": edad,
            "reenvios": int(((m.get("properties") or {}).get("headers") or {}).get("x-reenvios", 0))}

if accion == "listar":
    total = 0
    for q in colas_de_muertos():
        n = q.get("messages", 0); total += n
        if not n: continue
        print(f"== {q['name']}: {n} mensaje(s)")
        if n > MAXIMO: print(f"   (se muestran los primeros {MAXIMO})")
        for m in leer(q["name"], quitar=False):
            r = resumen(m)
            print(f"  {r['id']}  {r['nombre']} v{r['version']}  {r['clave']}")
            print(f"      desde {r['origen']} · motivo {r['motivo']} · hace {r['edad']} · reenviado {r['reenvios']} vez/veces por el operador")
    print(f"Total en colas de muertos: {total}")
    sys.exit(0)

if accion != "reenviar":
    print("Acciones: listar | reenviar <MessageIdentifier>"); sys.exit(2)

# 1. Encontrar el mensaje (sin quitar nada)
donde = None
for q in colas_de_muertos():
    if q.get("messages", 0) and any(json.loads(m["payload"]).get("MessageIdentifier") == objetivo for m in leer(q["name"], quitar=False)):
        donde = q["name"]; break
if not donde:
    print(f"No está en ninguna cola de muertos: {objetivo}"); sys.exit(1)

mensajes = leer(donde, quitar=False)
elegido = next(m for m in mensajes if json.loads(m["payload"]).get("MessageIdentifier") == objetivo)
r = resumen(elegido)
print(f"{r['nombre']} v{r['version']} {r['clave']}\n  en {donde} · {r['origen']} · motivo {r['motivo']} · {r['veces']} vez/veces")
print("Se devolverá a su destino original. Si el consumer vuelve a fallar 5 veces, regresará a la cola de muertos.")
print("Escribe REENVIAR para confirmar: ", end="", flush=True)
if sys.stdin.readline().strip() != "REENVIAR":
    print("Cancelado: no se cambió nada."); sys.exit(1)

# 2. Respaldo y vaciado de esa cola (la API de gestión solo quita desde el principio)
respaldo = os.path.join(os.environ["LOGS"], f"cola-muertos-{donde}-{datetime.datetime.now():%Y%m%d-%H%M%S}.json")
todos = leer(donde, quitar=True)
json.dump(todos, open(respaldo, "w"), indent=1)

def publicar(exchange, clave, m, quitar_muerte):
    props = dict(m.get("properties") or {})
    cab = dict(props.get("headers") or {})
    # RabbitMQ 4 no acepta un historial x-death enviado por un cliente (lo administra solo el broker), así que el número
    # de reenvíos va en una cabecera propia, que listar muestra.
    if quitar_muerte: cab["x-reenvios"] = int(cab.get("x-reenvios", 0)) + 1
    props["headers"] = cab
    res = api("POST", f"/exchanges/%2F/{exchange or 'amq.default'}/publish",
              {"properties": props, "routing_key": clave, "payload": m["payload"], "payload_encoding": "string"})
    if not res or not res.get("routed"): raise SystemExit(f"No se pudo publicar en {exchange}/{clave}: {res}. Respaldo: {respaldo}")

# 3. El elegido, a su destino original; los demás, de vuelta a la cola de muertos en su orden
d = (((elegido.get("properties") or {}).get("headers") or {}).get("x-death") or [{}])[0]
publicar(d.get("exchange"), (d.get("routing-keys") or [""])[0], elegido, quitar_muerte=True)
for m in todos:
    if json.loads(m["payload"]).get("MessageIdentifier") != objetivo:
        publicar("", donde, m, quitar_muerte=False)

quedan = next(q for q in colas_de_muertos() if q["name"] == donde).get("messages", 0)
print(f"Reenviado {objetivo} a {d.get('exchange')} · {(d.get('routing-keys') or [''])[0]}. Quedan {len(todos) - 1} en {donde}.")
print(f"Respaldo de la cola antes del cambio: {respaldo}")
