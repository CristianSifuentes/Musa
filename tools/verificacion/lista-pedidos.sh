#!/usr/bin/env bash
# Escenario W2 (docs/musa-v2/16-musa-web.md): la lista de pedidos por el gateway público, con al menos 16 000 pedidos.
# 100 peticiones seguidas que alternan primera página, última página y filtros; p95 < 500 ms y ninguna distinta de 200.
#   tools/verificacion/lista-pedidos.sh        solo lee; sale con 1 si no se cumple. Deja su archivo en evidencia/
set -uo pipefail
source "$(dirname "$0")/servicios.sh"; cd "$RAIZ"
python3 -I - "$(git rev-parse --short HEAD)" <<'PY'
import datetime, json, ssl, sys, time, urllib.request
c = ssl.create_default_context(); c.check_hostname = False; c.verify_mode = ssl.CERT_NONE   # certificado de desarrollo local
def pedir(q):
    t = time.perf_counter()
    try:
        with urllib.request.urlopen("https://localhost:7283/api/sales/orders?" + q, context=c, timeout=30) as r: cuerpo, estado = json.load(r), r.status
    except urllib.error.HTTPError as e: cuerpo, estado = {}, e.code
    return (time.perf_counter() - t) * 1000, estado, cuerpo
total = pedir("pageSize=1")[2].get("total", 0)
consultas = ["pageSize=20", "pageSize=100", f"pageSize=100&page={max(1, total // 100)}", "status=Cancelled&pageSize=100", "customerId=1&status=Created"]
medidas = [(q, *pedir(q)[:2]) for _ in range(20) for q in consultas]
ms = sorted(m[1] for m in medidas); p95 = ms[94]; malas = [m for m in medidas if m[2] != 200]
ok = total >= 16000 and p95 < 500 and not malas
ahora = datetime.datetime.now(datetime.timezone.utc)
e = {"escenario": "W2", "fecha": ahora.isoformat(timespec="seconds"), "commit": sys.argv[1], "pedidos": total, "peticiones": len(medidas),
     "p50_ms": round(ms[49]), "p95_ms": round(p95), "max_ms": round(ms[-1]), "distintas_de_200": len(malas), "umbral_p95_ms": 500,
     "peor_por_consulta_ms": {q: round(max(m[1] for m in medidas if m[0] == q)) for q in consultas}, "resultado": "OK" if ok else "FALLA"}
ruta = f"tools/verificacion/evidencia/{ahora:%Y%m%d-%H%M%S}-lista-pedidos.json"
open(ruta, "w", encoding="utf-8").write(json.dumps(e, ensure_ascii=False, indent=1) + "\n")
print(json.dumps(e, ensure_ascii=False, indent=1)); print("evidencia:", ruta); sys.exit(0 if ok else 1)
PY
