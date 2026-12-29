#!/usr/bin/env bash
# Captura mensajes REALES de RabbitMQ para las pruebas de contrato (paso 3.2): crea una cola temporal enlazada con «#»
# a los exchanges topic, corre los flujos de la línea base, se lleva una copia de cada mensaje (cuerpo y cabecera Type) y
# borra la cola. Los consumers no se enteran: reciben sus mensajes como siempre.
#   tools/operacion/capturar-mensajes.sh [archivo.json]     por defecto: tools/local-development/logs/captura.json
# Después: elige el mensaje del contrato nuevo, revisa que no traiga datos personales reales ni de pago, y guárdalo en
# src/Tests/Contracts/Scattered.Tests.Contracts/Ejemplos/<Name>.<dominio|integracion>.v<Version>.json con el formato
# de los que ya están ({ contrato, origen, type, nota, cuerpo }).
set -uo pipefail
source "$(dirname "$0")/../verificacion/servicios.sh"
cd "$RAIZ"
SALIDA="${1:-$LOGS/captura.json}"
COLA=contrato-captura
# Credenciales de desarrollo: de su única fuente, tools/rabbitmq/rabbitmq.conf (no se repiten aquí).
USUARIO=$(sed -n 's/^default_user *= *//p' tools/rabbitmq/rabbitmq.conf); CLAVE=$(sed -n 's/^default_pass *= *//p' tools/rabbitmq/rabbitmq.conf)
api() { curl -s -u "$USUARIO:$CLAVE" -H 'content-type: application/json' "$@"; }

# RabbitMQ 4 no admite colas no durables y no exclusivas: se crea durable y se borra al final.
api -X PUT "http://localhost:15672/api/queues/%2F/$COLA" -d '{"durable":true,"auto_delete":false,"arguments":{"x-queue-type":"classic"}}' -o /dev/null
trap 'api -X DELETE "http://localhost:15672/api/queues/%2F/$COLA" -o /dev/null' EXIT
for ex in products.exchange order.exchange subscription.exchange; do
  api -X POST "http://localhost:15672/api/bindings/%2F/e/$ex/q/$COLA" -d '{"routing_key":"#"}' -o /dev/null
done

tools/verificacion/flujos.sh > /dev/null
api -X POST "http://localhost:15672/api/queues/%2F/$COLA/get" -d '{"count":500,"ackmode":"ack_requeue_false","encoding":"auto"}' > "$SALIDA"
python3 -I -c "
import json,sys,collections
m=json.load(open(sys.argv[1])); c=collections.Counter()
for x in m:
    p=json.loads(x['payload']); c[(p.get('Name','?'), 'dominio' if 'DomainMessage' in x['properties'].get('type','') else 'integracion', p.get('Version') or 1)]+=1
print(len(m), 'mensajes en', sys.argv[1]); [print(f'  {n:3}  {a}.{b}.v{v}') for (a,b,v),n in sorted(c.items())]" "$SALIDA"
