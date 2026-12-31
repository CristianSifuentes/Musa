#!/usr/bin/env bash
# La demostración en la nube, desde la Mac (D35): GitHub Codespaces, dentro de su cuota gratuita (60 horas al mes en esta
# máquina de 2 núcleos). Se enciende para enseñar y se apaga al terminar: encendida gasta horas; apagada, solo espacio.
#   tools/nube/demo.sh crear       crea la máquina y levanta Musa; todavía privada
#   tools/nube/demo.sh publicar    enciende, comprueba la puerta y abre el enlace; dice dónde está el código
#   tools/nube/demo.sh apagar      cierra el enlace y para la máquina
#   tools/nube/demo.sh borrar      la elimina, con sus datos
#   tools/nube/demo.sh estado      máquinas y su estado
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"; cd "$RAIZ"
REPO=CristianSifuentes/Musa; NOMBRE=musa-demo; EN=/workspaces/Musa
PUERTO=5187   # el http del gateway: GitHub reenvía por http y pone él el https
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
levantar() {   # la web se compila en la Mac y se copia: su repositorio es privado
  [ -f "$WEB/index.html" ] || { echo "✗ Compila antes la web: npm run build en musa-web"; exit 1; }
  lista
  # Por tar y no con «gh codespace cp», que entrecomilla mal la ruta de destino.
  dentro "rm -rf web && mkdir -p web" && COPYFILE_DISABLE=1 tar --no-xattrs -cz -C "$(dirname "$WEB")" "$(basename "$WEB")" | gh codespace ssh -c "$CS" -- "tar -xz -C $EN/web" \
    && dentro "test -f web/browser/index.html" || { echo "✗ No se pudo copiar la web"; exit 1; }
  dentro "git pull -q --ff-only; tools/verificacion/detener.sh; MUSA_WEB_DIST=$EN/web/browser tools/verificacion/levantar.sh | tail -16 && tools/verificacion/puertos.sh && tools/verificacion/puerta.sh" || { echo "✗ Musa no quedó bien: no se publica"; exit 1; }
}
case "${1:-}" in
  crear) [ -z "$CS" ] || { echo "Ya existe: $CS"; exit 1; }
    CS=$(gh codespace create -R "$REPO" -b "${2:-main}" -m basicLinux32gb -d "$NOMBRE" --idle-timeout 60m --retention-period 168h --default-permissions) || exit 1
    levantar; echo "Creada y levantada, privada. Para enseñarla: tools/nube/demo.sh publicar" ;;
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
    echo "Enlace: $URL"; echo "El código está en la máquina: gh codespace ssh -c $CS -- grep MUSA_CODIGO_ACCESO $EN/.env"; echo "Al terminar: tools/nube/demo.sh apagar" ;;
  apagar) hay; gh codespace ports visibility $PUERTO:private -c "$CS" 2>/dev/null; gh codespace stop -c "$CS" && echo "Apagada: ya no gasta horas." ;;
  borrar) hay; gh codespace delete -c "$CS" ;;
  estado) gh codespace list ;;
  *) sed -n '2,9p' "$0"; exit 2 ;;
esac
