#!/usr/bin/env bash
# La vista de Catalog.Api.Read (D56): se llena y se reconstruye desde Catalog.Api.Write, que sigue teniendo todos los datos.
#   tools/operacion/vista-catalogo.sh llenar        solo si no está completa (lo corre levantar.sh)
#   tools/operacion/vista-catalogo.sh reconstruir   pide todas las fichas otra vez; no borra ni deja de responder
#   tools/operacion/vista-catalogo.sh comparar      producto por producto contra Write; sale con 1 si algo difiere
set -u
W=https://localhost:60330/api/catalog; R=https://localhost:60332/api/catalog
llenar() {
  total=$(curl -sk -m 60 -X POST "$W/read-model/rebuild" | sed -n 's/.*"total":\([0-9]*\).*/\1/p')
  [ -n "$total" ] || { echo "✗ Write no publicó las fichas"; exit 1; }
  for _ in $(seq 1 120); do
    [ "$(curl -sk -m 10 -o /dev/null -w '%{http_code}' -X POST "$R/read-model/complete?total=$total")" = 200 ] && { echo "Vista completa: $total productos"; return; }
    sleep 1
  done
  echo "✗ la vista no llegó a $total productos en 2 min"; exit 1
}
case "${1:-}" in
  llenar) [ "$(curl -sk -m 10 -o /dev/null -w '%{http_code}' "$R/products")" = 200 ] && echo "Vista completa: nada que hacer" || llenar ;;
  reconstruir) llenar ;;
  comparar)
    W=$W R=$R python3 -I - <<'PY'
import json, os, ssl, sys, time, urllib.request
ctx = ssl.create_default_context(); ctx.check_hostname = False; ctx.verify_mode = ssl.CERT_NONE   # certificados de desarrollo
leer = lambda u: json.load(urllib.request.urlopen(u, context=ctx, timeout=30))
inicio = time.monotonic()
for intento in range(30):   # un cambio reciente puede estar en camino
    w = {p["productId"]: p for p in leer(os.environ["W"] + "/products?includeInactive=true")}
    nombres = {c["categoryId"]: c["name"] for c in leer(os.environ["W"] + "/categories")}
    r = {p["productId"]: p for p in leer(os.environ["R"] + "/products?includeInactive=true")}
    esperado = {i: {**p, "categoryName": nombres[p["categoryId"]]} for i, p in w.items()}
    visto = {i: {k: v for k, v in p.items() if k != "version"} for i, p in r.items()}
    mal = [i for i in esperado.keys() | visto.keys() if esperado.get(i) != visto.get(i)]
    if not mal: break
    time.sleep(1)
for i in mal[:5]: print("  FALLA  producto", i, "\n    Write:", esperado.get(i), "\n    Read: ", visto.get(i))
print(f"Resultado: {len(esperado) - len(mal)}/{len(esperado)} productos iguales en Read y Write" + (" · FALLA" if mal else f" (tras {time.monotonic() - inicio:.1f} s)"))
sys.exit(1 if mal else 0)
PY
    ;;
  *) sed -n 2,6p "$0"; exit 2 ;;
esac
