#!/usr/bin/env bash
# «Cada regla tiene su prueba» (estación 6, sección 6; paso 3.8): compara el registro tools/verificacion/reglas.md con las
# pruebas de src/Tests. Una regla «activa» sin ninguna prueba que la cite en su nombre es FALLA; una «pendiente» se lista.
#   tools/verificacion/reglas.sh        sale con 1 si una regla activa no tiene prueba
set -uo pipefail
source "$(dirname "$0")/servicios.sh"
cd "$RAIZ"
python3 -I - <<'PY'
import re, pathlib, sys
filas = [l for l in pathlib.Path("tools/verificacion/reglas.md").read_text(encoding="utf-8").splitlines()
         if re.match(r"^\| [RA]-", l)]
pruebas = []
for f in pathlib.Path("src/Tests").rglob("*.cs"):
    if "/obj/" in str(f) or "/bin/" in str(f): continue
    pruebas += re.findall(r"public\s+(?:async\s+)?(?:Task|void)\s+([RA]_[A-Za-z0-9_]+)\s*\(", f.read_text(encoding="utf-8"))
faltan, activas, pendientes = [], 0, []
for fila in filas:
    celdas = [c.strip() for c in fila.strip("|").split("|")]
    ident, regla, paso, estado = celdas[0], celdas[1], celdas[3], celdas[4]
    prefijo = ident.replace("-", "_")
    n = sum(1 for p in pruebas if p == prefijo or p.startswith(prefijo + "_"))
    if estado == "activa":
        activas += 1
        print(f"  {'OK   ' if n else 'FALLA'}  {ident:30} {n} prueba(s)")
        if not n: faltan.append(ident)
    else:
        pendientes.append(f"{ident} (paso {paso})")
huerfanas = sorted({p for p in pruebas if not any(p == f.split('|')[1].strip().replace('-', '_') or
                     p.startswith(f.split('|')[1].strip().replace('-', '_') + '_') for f in filas)})
if pendientes: print(f"  pendientes de su paso: {', '.join(pendientes)}")
if huerfanas: print(f"  AVISO: pruebas que citan una regla que no está en el registro: {', '.join(huerfanas)}")
print(f"Resultado: {activas - len(faltan)}/{activas} reglas activas con prueba" + (f", {len(faltan)} FALLA" if faltan else ""))
sys.exit(1 if faltan or huerfanas else 0)
PY
