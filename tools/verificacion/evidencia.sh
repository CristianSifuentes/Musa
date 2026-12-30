#!/usr/bin/env bash
# Archivo de evidencia de cada corrida (estación 8, anexo P del plan FDE v4): un resultado sin archivo no se presenta como
# resultado. verificar.sh y caos.sh llaman a guardar_evidencia al terminar; cada corrida deja
#   tools/verificacion/evidencia/<AAAAMMDD-HHMMSS>-<herramienta>.json
# con fecha UTC, commit, si el árbol de trabajo estaba limpio, el resultado y el detalle. Se versiona: es el historial.
#   tools/verificacion/evidencia.sh resumen      la última de cada herramienta y el límite de fallo acumulado de caos
set -uo pipefail
_EV_RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
_EV_DIR="$_EV_RAIZ/tools/verificacion/evidencia"

# guardar_evidencia <herramienta> <codigo de salida> <detalle JSON>
guardar_evidencia() {
  mkdir -p "$_EV_DIR"
  local cuando; cuando=$(date -u +%Y%m%d-%H%M%S)
  local limpio=true; [ -n "$(git -C "$_EV_RAIZ" status --porcelain --untracked-files=no 2>/dev/null)" ] && limpio=false
  EV_HERRAMIENTA="$1" EV_CODIGO="$2" EV_DETALLE="$3" EV_LIMPIO="$limpio" \
  EV_COMMIT="$(git -C "$_EV_RAIZ" rev-parse --short HEAD 2>/dev/null)" EV_RAMA="$(git -C "$_EV_RAIZ" branch --show-current 2>/dev/null)" \
  EV_DOTNET="$(dotnet --version 2>/dev/null)" EV_ARCHIVO="$_EV_DIR/$cuando-$1.json" python3 -I - <<'PY'
import json, os, datetime
e = os.environ
d = {"herramienta": e["EV_HERRAMIENTA"], "fecha_utc": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
     "commit": e["EV_COMMIT"], "rama": e["EV_RAMA"], "arbol_limpio": e["EV_LIMPIO"] == "true", "dotnet_sdk": e["EV_DOTNET"],
     "resultado": "OK" if e["EV_CODIGO"] == "0" else "FALLA", **json.loads(e["EV_DETALLE"])}
json.dump(d, open(e["EV_ARCHIVO"], "w"), ensure_ascii=False, indent=1)
print("  evidencia:", os.path.relpath(e["EV_ARCHIVO"]))
PY
}

if [ "${BASH_SOURCE[0]}" = "$0" ] && [ "${1:-}" = "resumen" ]; then
  EV_DIR="$_EV_DIR" python3 -I - <<'PY'
import json, os, glob
d = os.environ["EV_DIR"]; archivos = sorted(glob.glob(d + "/*.json"))
if not archivos: raise SystemExit("Sin evidencia todavía: corre verificar.sh o caos.sh.")
todas = [json.load(open(a)) for a in archivos]
for h in sorted({x["herramienta"] for x in todas}):
    u = [x for x in todas if x["herramienta"] == h][-1]
    print(f'{h}: {u["resultado"]} · {u["fecha_utc"]} · commit {u["commit"]}{"" if u["arbol_limpio"] else " (con cambios sin commit)"} · {sum(x["herramienta"] == h for x in todas)} corrida(s)')
    for f in u.get("funciones", []): print(f'  {"OK   " if f["ok"] else "FALLA"} {f["nombre"]}: {f["resultado"]}')
caos = [x for x in todas if x["herramienta"] == "caos" and x["resultado"] == "OK" and x["arbol_limpio"]]
n = sum(x["mensajes_verificados"] for x in caos)
if n:
    print(f'caos acumulado: {len(caos)} corrida(s) en verde, {n} mensajes verificados sin pérdida ni duplicado.')
    print(f'  Límite de fallo al 95 %: hasta {1 - 0.05 ** (1 / n):.1%} por mensaje sigue siendo compatible con lo observado.')
    print('  Supone mensajes independientes; dentro de una corrida comparten la misma caída, así que es optimista.')
PY
fi
