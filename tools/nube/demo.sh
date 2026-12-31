#!/usr/bin/env bash
# La demostración en la nube, desde la Mac (D35): GitHub Codespaces, dentro de su cuota gratuita (60 horas al mes en esta
# máquina de 2 núcleos). Se enciende para enseñar y se apaga al terminar: encendida gasta horas; apagada, solo espacio.
#   tools/nube/demo.sh crear       crea la máquina y levanta Musa; todavía privada
#   tools/nube/demo.sh probar      enciende y mide en privado: la puerta, 20 compras y la memoria
#   tools/nube/demo.sh publicar    enciende, comprueba la puerta y abre el enlace; dice dónde están los dos códigos
#   tools/nube/demo.sh apagar      cierra el enlace y para la máquina
#   tools/nube/demo.sh borrar      la elimina, con sus datos
#   tools/nube/demo.sh estado      máquinas y su estado
# Usa la rama en la que está esta carpeta, tal como está en GitHub. Con otra: MUSA_RAMA=main tools/nube/demo.sh probar
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"; cd "$RAIZ"
REPO=CristianSifuentes/Musa; NOMBRE=musa-demo; EN=/workspaces/Musa
PUERTO=5187   # el http del gateway: GitHub reenvía por http y pone él el https
RAMA="${MUSA_RAMA:-$(git branch --show-current)}"
TIENDA="${MUSA_ONLINE_DIST:-$RAIZ/../../angular/musa-online/dist/musa-online/browser}"
WEB="${MUSA_WEB_DIST:-$RAIZ/../../angular/musa-web/dist/musa-web/browser}"
gh codespace list --json name >/dev/null 2>&1 || { echo "✗ Falta el permiso de Codespaces: gh auth refresh -h github.com -s codespace"; exit 1; }
CS=$(gh codespace list --json name,displayName -q ".[]|select(.displayName==\"$NOMBRE\")|.name" | head -1)
dentro() {   # por ssh no se cargan las rutas de la imagen (dotnet): se pide un intérprete de sesión y se le pasa la orden
  printf 'export PATH="$PATH:/usr/share/dotnet:/usr/local/bin"; set -o pipefail; cd %s && %s\n' "$EN" "$1" | gh codespace ssh -c "$CS" -- bash -l -s
}
hay() { [ -n "$CS" ] || { echo "✗ No hay máquina: tools/nube/demo.sh crear"; exit 1; }; }
lista() {   # GitHub da la máquina por creada antes de terminar de prepararla
  for _ in $(seq 1 30); do dentro 'docker info >/dev/null 2>&1 && dotnet --version >/dev/null' >/dev/null 2>&1 && break; sleep 10; done
  dentro 'command -v docker dotnet >/dev/null' 2>/dev/null || { echo "✗ GitHub creó una máquina de recuperación: falló .devcontainer. Mira el ensayo en Actions y bórrala: tools/nube/demo.sh borrar"; exit 1; }
  dentro 'bash tools/nube/preparar-linux.sh' || { echo "✗ La máquina no quedó preparada"; exit 1; }
}
copiar() {   # $1 carpeta compilada en la Mac, $2 nombre en la máquina. Por tar: «gh codespace cp» entrecomilla mal el destino
  dentro "rm -rf web/$2 && mkdir -p web/$2" && COPYFILE_DISABLE=1 tar --no-xattrs -cz -C "$1" . | gh codespace ssh -c "$CS" -- "tar -xz -C $EN/web/$2" \
    && dentro "test -f web/$2/index.html" || { echo "✗ No se pudo copiar $2"; exit 1; }
}
levantar() {   # las dos webs se compilan en la Mac y se copian: sus repositorios son privados
  [ -f "$WEB/index.html" ] || { echo "✗ Compila antes la web: npm run build en musa-web"; exit 1; }
  [ -f "$TIENDA/index.html" ] || { echo "✗ Compila antes la tienda: npm run build en musa-online"; exit 1; }
  git fetch -q origin "$RAMA" && [ "$(git rev-parse HEAD)" = "$(git rev-parse FETCH_HEAD)" ] || echo "⚠ Esta carpeta y origin/$RAMA no son iguales: la máquina usa lo que hay en GitHub."
  lista
  # Los registros que dejaron allí otras pruebas se apartan: si ya están en el repositorio, git no podría actualizarse.
  dentro 'mkdir -p ~/evidencia && git ls-files -o --exclude-standard tools/verificacion/evidencia | xargs -r mv -t ~/evidencia' || { echo "✗ No se pudieron apartar los registros"; exit 1; }
  dentro "git fetch -q origin $RAMA && git switch -q $RAMA && git merge -q --ff-only FETCH_HEAD && git log --oneline -1" || { echo "✗ La máquina no pudo pasar a $RAMA"; exit 1; }
  copiar "$WEB" panel; copiar "$TIENDA" tienda
  dentro "tools/verificacion/detener.sh; MUSA_WEB_DIST=$EN/web/panel MUSA_ONLINE_DIST=$EN/web/tienda tools/verificacion/levantar.sh | tail -22 && tools/verificacion/puertos.sh && tools/verificacion/puerta.sh" || { echo "✗ Musa no quedó bien: no se publica"; exit 1; }
}
codigo() { dentro "sed -n 's/^$1=//p' .env"; }   # solo para usarlo en una comprobación: nunca se imprime
con_codigo() {   # $1 código, $2 ruta: el estado que recibe quien entró con ese código
  local pase; pase=$(mktemp); curl -s -m 30 -o /dev/null -c "$pase" --data-urlencode "codigo=$1" "${URL%/}/entrar"
  curl -s -m 30 -o /dev/null -w '%{http_code}' -b "$pase" "${URL%/}$2"; rm -f "$pase"
}
case "${1:-}" in
  crear) [ -z "$CS" ] || { echo "Ya existe: $CS"; exit 1; }
    CS=$(gh codespace create -R "$REPO" -b "${2:-$RAMA}" -m basicLinux32gb -d "$NOMBRE" --idle-timeout 60m --retention-period 168h --default-permissions) || exit 1
    levantar; echo "Creada y levantada, privada. Para enseñarla: tools/nube/demo.sh publicar" ;;
  probar) hay; levantar
    dentro "python3 tools/tienda/compras.py && free -m | head -2 && tools/verificacion/datos.sh | tail -1" || { echo "✗ La tienda no pasó en esta máquina"; exit 1; }
    echo "Sigue privada y encendida. Para abrirla: tools/nube/demo.sh publicar. Para parar: tools/nube/demo.sh apagar" ;;
  publicar) hay; levantar
    # GitHub solo deja abrir un puerto que ya conoce; reenviarlo un momento a esta Mac lo registra, todavía privado.
    if ! gh codespace ports -c "$CS" --json sourcePort -q '.[].sourcePort' | grep -qx $PUERTO; then
      gh codespace ports forward $PUERTO:25187 -c "$CS" >/dev/null 2>&1 & R=$!
      for _ in $(seq 1 20); do curl -s -m 3 -o /dev/null http://localhost:25187/ && break; sleep 1; done; kill $R 2>/dev/null; wait $R 2>/dev/null
    fi
    gh codespace ports visibility $PUERTO:public -c "$CS" || exit 1
    URL=$(gh codespace ports -c "$CS" --json sourcePort,browseUrl -q '.[]|select(.sourcePort=='$PUERTO')|.browseUrl')
    for ruta in / /api/catalog/categories /swagger/index.html; do   # la prueba que decide: sin código no se ve nada
      e=$(curl -s -m 30 -o /dev/null -w '%{http_code}' "${URL%/}$ruta"); echo "  sin código, $ruta → $e"
      [ "$e" = 401 ] || { echo "✗ Se esperaba 401: se cierra."; gh codespace ports visibility $PUERTO:private -c "$CS"; exit 1; }
    done
    # Y la segunda: cada código abre solo lo suyo.
    C=$(codigo MUSA_CODIGO_TIENDA); O=$(codigo MUSA_CODIGO_ACCESO)
    for caso in "comprador|$C|/api/shop/products|200" "comprador|$C|/api/customers/customers|404" "comprador|$C|/api/sales/orders|404" "operador|$O|/api/sales/orders?pageSize=1|200"; do
      IFS='|' read -r quien clave ruta espera <<< "$caso"; e=$(con_codigo "$clave" "$ruta"); echo "  $quien, $ruta → $e"
      [ "$e" = "$espera" ] || { echo "✗ Se esperaba $espera: se cierra."; gh codespace ports visibility $PUERTO:private -c "$CS"; exit 1; }
    done
    echo "Enlace: $URL"; echo "Los códigos (ACCESO, el tuyo; TIENDA, el de los compradores): gh codespace ssh -c $CS -- grep MUSA_CODIGO $EN/.env"; echo "Al terminar: tools/nube/demo.sh apagar" ;;
  apagar) hay; gh codespace ports visibility $PUERTO:private -c "$CS" 2>/dev/null; gh codespace stop -c "$CS" && echo "Apagada: ya no gasta horas." ;;
  borrar) hay; gh codespace delete -c "$CS" ;;
  estado) gh codespace list ;;
  *) sed -n '2,11p' "$0"; exit 2 ;;
esac
