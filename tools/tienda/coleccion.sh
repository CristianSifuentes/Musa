#!/usr/bin/env bash
# La colección de la tienda en Musa (18-tienda.md, fase 1): la categoría Hogar y Diseño y las 24 piezas de coleccion.json.
# Usa las rutas de Catalog de siempre, así que los eventos avisan a los demás. Se puede repetir: solo crea lo que falta, y
# nunca cambia el stock ni el precio de una pieza que ya existe, porque pueden haber cambiado al vender.
#   tools/tienda/coleccion.sh crear        crea lo que falte y comprueba
#   tools/tienda/coleccion.sh comprobar    solo lee; sale con 1 si algo no es como debe
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"
G=https://localhost:7283/api/catalog; DATOS="$RAIZ/tools/tienda/coleccion.json"
leer() { curl -skf -m 30 "$1" || { echo "✗ Musa no responde en $1: ¿está levantada? (tools/verificacion/levantar.sh)" >&2; return 1; }; }
crear_en() {   # $1 ruta, $2 cuerpo; imprime la respuesta y falla si no es 201
  local r; r=$(curl -sk -m 30 -H 'Content-Type: application/json' -d "$2" -w '\n%{http_code}' "$G/$1")
  [ "${r##*$'\n'}" = 201 ] || { echo "✗ $1: HTTP ${r##*$'\n'} ${r%$'\n'*}" >&2; return 1; }
  printf '%s' "${r%$'\n'*}"
}

crear() {
  local categorias productos nuevas=0 nombre codigo id pieza
  categorias=$(leer "$G/categories") || return 1; productos=$(leer "$G/products?includeInactive=true") || return 1
  nombre=$(jq -r .newCategory.name "$DATOS")
  if ! jq -e --arg n "$nombre" 'any(.[]; .name==$n)' <<<"$categorias" >/dev/null; then
    crear_en categories "$(jq -c .newCategory "$DATOS")" >/dev/null || return 1
    echo "  + categoría $nombre"; categorias=$(leer "$G/categories") || return 1
  fi
  while IFS= read -r pieza; do
    codigo=$(jq -r .code <<<"$pieza")
    jq -e --arg c "$codigo" 'any(.[]; .productCode==$c)' <<<"$productos" >/dev/null && continue
    # La categoría se busca por su nombre: su número puede ser otro en cada máquina.
    id=$(jq -r --arg n "$(jq -r .category <<<"$pieza")" '[.[]|select(.name==$n and .isActive)][0].categoryId // empty' <<<"$categorias")
    [ -n "$id" ] || { echo "✗ $codigo: no hay una categoría activa «$(jq -r .category <<<"$pieza")»"; return 1; }
    crear_en products "$(jq -c --argjson id "$id" '{productCode:.code,name,categoryId:$id,price,stock,description}' <<<"$pieza")" >/dev/null || return 1
    echo "  + $codigo $(jq -r .name <<<"$pieza")"; nuevas=$((nuevas+1))
  done < <(jq -c '.products[]' "$DATOS")
  echo "Creadas: $nuevas"
}

comprobar() {
  local categorias productos informe fallas
  categorias=$(leer "$G/categories") || return 1; productos=$(leer "$G/products?includeInactive=true") || return 1
  # Precio y unidades distintos no son un fallo, se avisan: el operador puede cambiarlos y las ventas bajan el stock.
  informe=$(jq -rn --slurpfile d "$DATOS" --argjson c "$categorias" --argjson p "$productos" '
    ($c|map({key:(.categoryId|tostring),value:.name})|from_entries) as $nombres |
    (if ([$c[]|select(.name==$d[0].newCategory.name)]|length)==1 then empty else "FALLA la categoría \($d[0].newCategory.name) no está una sola vez" end),
    ($d[0].products[] | . as $e | [$p[]|select(.productCode==$e.code)] as $x |
      if ($x|length)!=1 then "FALLA \($e.code): está \($x|length) veces"
      elif $x[0].isActive|not then "FALLA \($e.code): está retirada"
      elif $x[0].name!=$e.name then "FALLA \($e.code): se llama \($x[0].name)"
      elif $nombres[$x[0].categoryId|tostring]!=$e.category then "FALLA \($e.code): su categoría es \($nombres[$x[0].categoryId|tostring])"
      elif $x[0].price!=$e.price or $x[0].stock!=$e.stock then "aviso \($e.code): precio \($x[0].price) y \($x[0].stock) unidades (al crearla, \($e.price) y \($e.stock))"
      else empty end)') || { echo "✗ No se pudo comparar"; return 1; }
  [ -z "$informe" ] || sed 's/^/  /' <<<"$informe"
  fallas=$(grep -c '^FALLA' <<<"$informe")
  echo "Resultado: $(jq '.products|length' "$DATOS") piezas en la lista, $fallas FALLA"
  [ "$fallas" -eq 0 ]
}

case "${1:-}" in
  crear) crear && comprobar ;;
  comprobar) comprobar ;;
  *) sed -n '2,7p' "$0"; exit 2 ;;
esac
