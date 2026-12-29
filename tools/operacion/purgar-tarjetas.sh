#!/usr/bin/env bash
# Purga de datos de tarjeta del event store de Orders (D13; riesgo K.7 «eventos viejos con tarjeta en claro»).
#
# Hasta el 29/12/2026, cada OrderCreated (v1) guardaba en Mongo PaymentInformation { CardNumber, ExpireDate, Security }
# en claro. Desde ese día ya no se guarda (commit 6a7c948), pero los eventos viejos la conservan. Este script la borra:
# deja Content.PaymentInformation = null en esos eventos. El resto del evento no cambia.
#
# Es la única excepción a «los eventos no se modifican»: un dato que no se debió guardar nunca (guardar el CVV está
# prohibido por PCI DSS) se redacta. No cambia ningún comportamiento: desde 6a7c948 el agregado ya no lee ese campo.
#
# Operación con APROBACIÓN HUMANA (spec, sección 5): un script del operador, nunca una ruta de un servicio.
#   tools/operacion/purgar-tarjetas.sh             solo muestra qué encontraría (no cambia nada)
#   tools/operacion/purgar-tarjetas.sh --aplicar   pide escribir PURGAR y la aplica
# Idempotente: correrlo otra vez no encuentra nada que purgar.
set -uo pipefail
cd "$(dirname "$0")/../.."

mongo() { docker exec MongoDb mongosh -u scatteredUser -p scatteredPassword --authenticationDatabase admin --quiet scattered "$@"; }   # sin -i: no debe leer la entrada (se comería la confirmación)
FILTRO='{ "Content._t": "OrderCreated", "Content.PaymentInformation": { $ne: null } }'

estado() {   # cuántos eventos tienen tarjeta, y entre qué fechas
  mongo --eval "
    const e = db.EventsOrders.find($FILTRO, { _id: 1 }).toArray().map(d => d._id.getTimestamp().getTime());
    const total = db.EventsOrders.countDocuments({ 'Content._t': 'OrderCreated' });
    print(e.length + '|' + total + '|' + (e.length ? new Date(Math.min(...e)).toISOString() + ' → ' + new Date(Math.max(...e)).toISOString() : '-'))"
}

IFS='|' read -r con_tarjeta total rango <<< "$(estado)"
echo "== Event store de Orders (EventsOrders)"
echo "  OrderCreated en total:        $total"
echo "  con datos de tarjeta:         $con_tarjeta  ($rango)"
if [ "$con_tarjeta" = "0" ]; then echo "Resultado: nada que purgar"; exit 0; fi

if [ "${1:-}" != "--aplicar" ]; then
  echo "Solo lectura: no se cambió nada. Para purgar: $0 --aplicar"
  exit 0
fi

echo
echo "Se borrará PaymentInformation de $con_tarjeta eventos. No se puede deshacer (y no se guarda copia: el punto es que"
echo "esos datos dejen de existir)."
read -r -p "Escribe PURGAR para confirmar: " respuesta
[ "$respuesta" = "PURGAR" ] || { echo "Cancelado: no se cambió nada."; exit 1; }

modificados=$(mongo --eval "print(db.EventsOrders.updateMany($FILTRO, { \$set: { 'Content.PaymentInformation': null } }).modifiedCount)")
IFS='|' read -r quedan _ _ <<< "$(estado)"
echo "  modificados: $modificados · quedan con tarjeta: $quedan"
if [ "$quedan" != "0" ]; then echo "Resultado: FALLA, todavía hay eventos con tarjeta"; exit 1; fi
echo "Resultado: OK, ningún evento conserva datos de tarjeta"
